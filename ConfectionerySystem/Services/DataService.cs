using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ConfectionerySystem.Models;

namespace ConfectionerySystem.Services;

/// <summary>
/// Локальное хранилище данных в JSON и операции предметной области:
/// оформление заказов, списание/возврат ингредиентов, смена статусов, проверки удаления.
/// </summary>
public sealed class DataService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public AppData Data { get; private set; } = new();
    public string DataFilePath { get; }

    /// <summary>Возникает после каждого успешного сохранения данных.</summary>
    public event EventHandler? DataChanged;

    public DataService(string? dataFilePath = null)
    {
        DataFilePath = dataFilePath ?? ResolveDefaultPath();
        Load();
    }

    private static string ResolveDefaultPath()
    {
        var overridePath = Environment.GetEnvironmentVariable("CONFECTIONERY_DATA_PATH");
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            return overridePath;
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ConfectionerySystem",
            "data.json");
    }

    public void Load()
    {
        try
        {
            if (File.Exists(DataFilePath))
            {
                var json = File.ReadAllText(DataFilePath);
                var loaded = JsonSerializer.Deserialize<AppData>(json, JsonOptions);
                if (loaded is not null)
                {
                    Data = loaded;
                    NormalizeData();
                    return;
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            TryBackupCorruptFile();
        }

        Data = SeedData.Create();
        Save(silent: true);
    }

    private void NormalizeData()
    {
        Data.Clients ??= new();
        Data.Ingredients ??= new();
        Data.Recipes ??= new();
        Data.Orders ??= new();
        Data.Couriers ??= new();

        foreach (var recipe in Data.Recipes)
        {
            recipe.Ingredients ??= new();
        }

        foreach (var order in Data.Orders)
        {
            order.WrittenOffIngredients ??= new();
        }
    }

    private void TryBackupCorruptFile()
    {
        try
        {
            if (!File.Exists(DataFilePath))
            {
                return;
            }

            var backup = DataFilePath + $".corrupt-{DateTime.Now:yyyyMMdd-HHmmss}.json";
            File.Copy(DataFilePath, backup, overwrite: true);
        }
        catch
        {
            // Резервная копия повреждённого файла — вспомогательная операция.
        }
    }

    public void Save(bool silent = false)
    {
        var directory = Path.GetDirectoryName(DataFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = DataFilePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(Data, JsonOptions));
        File.Move(tempPath, DataFilePath, overwrite: true);

        if (!silent)
        {
            DataChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // ---------------------------------------------------------------------
    // Поиск и идентификаторы
    // ---------------------------------------------------------------------

    private static int NextId(IEnumerable<int> ids) => ids.DefaultIfEmpty(0).Max() + 1;

    public int NextClientId() => NextId(Data.Clients.Select(c => c.Id));
    public int NextIngredientId() => NextId(Data.Ingredients.Select(i => i.Id));
    public int NextRecipeId() => NextId(Data.Recipes.Select(r => r.Id));
    public int NextOrderId() => NextId(Data.Orders.Select(o => o.Id));
    public int NextCourierId() => NextId(Data.Couriers.Select(c => c.Id));

    public Client? FindClient(int id) => Data.Clients.FirstOrDefault(c => c.Id == id);
    public Ingredient? FindIngredient(int id) => Data.Ingredients.FirstOrDefault(i => i.Id == id);
    public Recipe? FindRecipe(int id) => Data.Recipes.FirstOrDefault(r => r.Id == id);
    public Order? FindOrder(int id) => Data.Orders.FirstOrDefault(o => o.Id == id);
    public Courier? FindCourier(int id) => Data.Couriers.FirstOrDefault(c => c.Id == id);

    public Dictionary<int, Ingredient> IngredientMap() => Data.Ingredients.ToDictionary(i => i.Id);

    // ---------------------------------------------------------------------
    // Расчёты
    // ---------------------------------------------------------------------

    public decimal GetRecipeIngredientCost(Recipe recipe, decimal count = 1m)
        => CostCalculator.GetIngredientCost(recipe, IngredientMap(), count);

    public decimal GetRecipeTotalCost(Recipe recipe, decimal count = 1m)
        => CostCalculator.GetTotalCostPerCake(recipe, IngredientMap()) * count;

    public decimal GetRecipeUnitPrice(Recipe recipe)
        => CostCalculator.GetUnitPrice(recipe, IngredientMap());

    private List<OrderIngredientUsage> GetUsageForOrder(Order order)
    {
        if (order.WrittenOffIngredients.Count > 0)
        {
            return order.WrittenOffIngredients;
        }

        var recipe = FindRecipe(order.RecipeId);
        if (recipe is null)
        {
            return new();
        }

        return recipe.Ingredients
            .Select(line => new OrderIngredientUsage
            {
                IngredientId = line.IngredientId,
                Quantity = line.Quantity * order.Quantity
            })
            .ToList();
    }

    /// <summary>Ингредиенты, которые сейчас зарезервированы (списаны) под заказ.</summary>
    public Dictionary<int, decimal> GetReservedQuantities(Order order)
    {
        var result = new Dictionary<int, decimal>();
        if (!order.IngredientsWrittenOff)
        {
            return result;
        }

        foreach (var usage in GetUsageForOrder(order))
        {
            result[usage.IngredientId] = result.GetValueOrDefault(usage.IngredientId) + usage.Quantity;
        }

        return result;
    }

    /// <summary>
    /// Нехватка ингредиентов для приготовления count изделий.
    /// Если replacingOrder задан, его текущий резерв учитывается как доступный:
    /// это позволяет редактировать заказ без ложной нехватки.
    /// </summary>
    public List<StockShortage> GetShortages(Recipe recipe, decimal count, Order? replacingOrder = null)
    {
        var reserved = replacingOrder is not null ? GetReservedQuantities(replacingOrder) : null;
        return CostCalculator.GetShortages(recipe, IngredientMap(), count, reserved);
    }

    // ---------------------------------------------------------------------
    // Заказы
    // ---------------------------------------------------------------------

    private bool ValidateOrderBasics(Order order, out string error)
    {
        error = string.Empty;

        if (order.Quantity < 1 || order.Quantity > 1000)
        {
            error = "Количество изделий должно быть от 1 до 1000.";
            return false;
        }

        if (order.ClientId <= 0)
        {
            error = "Выберите клиента.";
            return false;
        }

        if (order.RecipeId <= 0)
        {
            error = "Выберите рецепт.";
            return false;
        }

        if (order.DeliveryType == DeliveryType.Courier)
        {
            if (order.CourierId is null || FindCourier(order.CourierId.Value) is null)
            {
                error = "Для доставки курьером назначьте курьера.";
                return false;
            }
        }

        return true;
    }

    private void WriteOffForOrder(Order order, Recipe recipe, decimal count)
    {
        var usage = recipe.Ingredients
            .Select(line => new OrderIngredientUsage
            {
                IngredientId = line.IngredientId,
                Quantity = line.Quantity * count
            })
            .ToList();

        foreach (var item in usage)
        {
            var ingredient = FindIngredient(item.IngredientId);
            if (ingredient is null)
            {
                continue;
            }

            ingredient.StockQuantity -= item.Quantity;
            ingredient.UpdatedAt = DateTime.Now;
        }

        order.WrittenOffIngredients = usage;
        order.IngredientsWrittenOff = true;
    }

    private void RestoreForOrder(Order order)
    {
        if (!order.IngredientsWrittenOff)
        {
            return;
        }

        foreach (var item in GetUsageForOrder(order))
        {
            var ingredient = FindIngredient(item.IngredientId);
            if (ingredient is null)
            {
                continue;
            }

            ingredient.StockQuantity += item.Quantity;
            ingredient.UpdatedAt = DateTime.Now;
        }

        order.WrittenOffIngredients = new();
        order.IngredientsWrittenOff = false;
    }

    private string GenerateOrderNumber()
    {
        var prefix = $"З-{DateTime.Today.Year}-";
        var max = Data.Orders
            .Where(o => o.Number.StartsWith(prefix, StringComparison.Ordinal))
            .Select(o => int.TryParse(o.Number.AsSpan(prefix.Length), out var number) ? number : 0)
            .DefaultIfEmpty(0)
            .Max();

        return $"{prefix}{max + 1:D4}";
    }

    public bool TryCreateOrder(Order order, out string error)
    {
        if (!ValidateOrderBasics(order, out error))
        {
            return false;
        }

        var client = FindClient(order.ClientId);
        if (client is null)
        {
            error = "Клиент не найден.";
            return false;
        }

        var recipe = FindRecipe(order.RecipeId);
        if (recipe is null)
        {
            error = "Рецепт не найден.";
            return false;
        }

        var shortages = GetShortages(recipe, order.Quantity);
        if (shortages.Count > 0)
        {
            error = CostCalculator.BuildShortageMessage(shortages);
            return false;
        }

        var totals = CostCalculator.CalculateOrderTotals(recipe, order.Quantity, client.DiscountPercent, IngredientMap());

        order.Id = NextOrderId();
        order.Number = GenerateOrderNumber();
        order.CreatedAt = order.CreatedAt == default ? DateTime.Now : order.CreatedAt;
        order.DueDate = order.DueDate == default ? DateTime.Now.AddDays(1) : order.DueDate;
        order.Status = OrderStatus.Accepted;
        order.CompletedAt = null;
        order.CourierId = order.DeliveryType == DeliveryType.Courier ? order.CourierId : null;
        order.DeliveryAddress = order.DeliveryType == DeliveryType.Courier ? order.DeliveryAddress : string.Empty;
        order.DiscountPercent = totals.DiscountPercent;
        order.Subtotal = totals.Subtotal;
        order.DiscountAmount = totals.DiscountAmount;
        order.TotalAmount = totals.TotalAmount;

        WriteOffForOrder(order, recipe, order.Quantity);
        Data.Orders.Add(order);
        Save();
        return true;
    }

    public bool TryUpdateOrder(Order updated, out string error)
    {
        error = string.Empty;

        var existing = FindOrder(updated.Id);
        if (existing is null)
        {
            error = "Заказ не найден.";
            return false;
        }

        if (!existing.Status.IsActive())
        {
            error = "Нельзя изменить выданный или отменённый заказ.";
            return false;
        }

        if (!ValidateOrderBasics(updated, out error))
        {
            return false;
        }

        var client = FindClient(updated.ClientId);
        if (client is null)
        {
            error = "Клиент не найден.";
            return false;
        }

        var recipe = FindRecipe(updated.RecipeId);
        if (recipe is null)
        {
            error = "Рецепт не найден.";
            return false;
        }

        var shortages = GetShortages(recipe, updated.Quantity, existing);
        if (shortages.Count > 0)
        {
            error = CostCalculator.BuildShortageMessage(shortages);
            return false;
        }

        RestoreForOrder(existing);

        existing.ClientId = updated.ClientId;
        existing.RecipeId = updated.RecipeId;
        existing.Quantity = updated.Quantity;
        existing.DueDate = updated.DueDate;
        existing.DeliveryType = updated.DeliveryType;
        existing.CourierId = updated.DeliveryType == DeliveryType.Courier ? updated.CourierId : null;
        existing.DeliveryAddress = updated.DeliveryType == DeliveryType.Courier ? updated.DeliveryAddress : string.Empty;
        existing.Comment = updated.Comment;

        var totals = CostCalculator.CalculateOrderTotals(recipe, existing.Quantity, client.DiscountPercent, IngredientMap());
        existing.DiscountPercent = totals.DiscountPercent;
        existing.Subtotal = totals.Subtotal;
        existing.DiscountAmount = totals.DiscountAmount;
        existing.TotalAmount = totals.TotalAmount;

        WriteOffForOrder(existing, recipe, existing.Quantity);
        Save();
        return true;
    }

    public bool TryCancelOrder(Order order, out string error)
    {
        error = string.Empty;

        var existing = FindOrder(order.Id);
        if (existing is null)
        {
            error = "Заказ не найден.";
            return false;
        }

        if (!existing.Status.IsActive())
        {
            error = "Заказ уже выдан или отменён.";
            return false;
        }

        RestoreForOrder(existing);
        existing.Status = OrderStatus.Cancelled;
        existing.CompletedAt = null;
        Save();
        return true;
    }

    public bool TryChangeStatus(Order order, OrderStatus newStatus, out string error)
    {
        error = string.Empty;

        var existing = FindOrder(order.Id);
        if (existing is null)
        {
            error = "Заказ не найден.";
            return false;
        }

        if (existing.Status == newStatus)
        {
            return true;
        }

        if (!existing.Status.IsActive())
        {
            error = "Заказ уже завершён — статус изменить нельзя.";
            return false;
        }

        if (newStatus == OrderStatus.Cancelled)
        {
            return TryCancelOrder(existing, out error);
        }

        if (newStatus == OrderStatus.Delivered)
        {
            if (existing.Status != OrderStatus.Ready)
            {
                error = "Выдать можно только заказ, готовый к выдаче.";
                return false;
            }

            if (existing.DeliveryType == DeliveryType.Courier && existing.CourierId is null)
            {
                error = "Для доставки курьером назначьте курьера: откройте заказ для редактирования.";
                return false;
            }

            existing.Status = OrderStatus.Delivered;
            existing.CompletedAt = DateTime.Now;
            Save();
            return true;
        }

        if (newStatus is OrderStatus.Accepted or OrderStatus.Baking or OrderStatus.Decorating or OrderStatus.Ready)
        {
            existing.Status = newStatus;
            Save();
            return true;
        }

        error = "Недопустимый переход статуса.";
        return false;
    }

    public void DeleteOrder(Order order)
    {
        var existing = FindOrder(order.Id);
        if (existing is null)
        {
            return;
        }

        // У выданного заказа ингредиенты уже израсходованы, возвращать их не нужно.
        if (existing.IngredientsWrittenOff && existing.Status != OrderStatus.Delivered)
        {
            RestoreForOrder(existing);
        }

        Data.Orders.Remove(existing);
        Save();
    }

    // ---------------------------------------------------------------------
    // Склад
    // ---------------------------------------------------------------------

    public bool TryAdjustStock(Ingredient ingredient, decimal delta, out string error)
    {
        error = string.Empty;

        var existing = FindIngredient(ingredient.Id);
        if (existing is null)
        {
            error = "Ингредиент не найден.";
            return false;
        }

        if (existing.StockQuantity + delta < 0m)
        {
            error = $"Недостаточно остатка: на складе {existing.StockQuantity:0.###} {existing.Unit}.";
            return false;
        }

        existing.StockQuantity += delta;
        existing.UpdatedAt = DateTime.Now;
        Save();
        return true;
    }

    // ---------------------------------------------------------------------
    // Проверки удаления сущностей
    // ---------------------------------------------------------------------

    public bool TryDeleteIngredient(Ingredient ingredient, out string error)
    {
        error = string.Empty;

        var usedInRecipes = Data.Recipes
            .Where(r => r.Ingredients.Any(line => line.IngredientId == ingredient.Id))
            .Select(r => r.Name)
            .ToList();

        if (usedInRecipes.Count > 0)
        {
            error = "Ингредиент используется в рецептах: " + string.Join(", ", usedInRecipes) + ". Сначала исключите его из состава.";
            return false;
        }

        var usedInActiveOrders = Data.Orders.Any(o =>
            o.Status.IsActive() &&
            o.IngredientsWrittenOff &&
            o.WrittenOffIngredients.Any(u => u.IngredientId == ingredient.Id));

        if (usedInActiveOrders)
        {
            error = "Ингредиент списан под активный заказ. Дождитесь выдачи или отмените заказ.";
            return false;
        }

        Data.Ingredients.RemoveAll(i => i.Id == ingredient.Id);
        Save();
        return true;
    }

    public bool TryDeleteRecipe(Recipe recipe, out string error)
    {
        error = string.Empty;

        var ordersCount = Data.Orders.Count(o => o.RecipeId == recipe.Id);
        if (ordersCount > 0)
        {
            error = $"Рецепт используется в заказах ({ordersCount}). Удаление невозможно, пока история заказов содержит ссылки на него.";
            return false;
        }

        Data.Recipes.RemoveAll(r => r.Id == recipe.Id);
        Save();
        return true;
    }

    public bool TryDeleteClient(Client client, out string error)
    {
        error = string.Empty;

        var ordersCount = Data.Orders.Count(o => o.ClientId == client.Id);
        if (ordersCount > 0)
        {
            error = $"У клиента есть заказы ({ordersCount}). Удаление невозможно, пока история заказов содержит ссылки на него.";
            return false;
        }

        Data.Clients.RemoveAll(c => c.Id == client.Id);
        Save();
        return true;
    }

    public bool TryDeleteCourier(Courier courier, out string error)
    {
        error = string.Empty;

        var ordersCount = Data.Orders.Count(o => o.CourierId == courier.Id);
        if (ordersCount > 0)
        {
            error = $"Курьер указан в заказах ({ordersCount}). Удаление невозможно, пока история заказов содержит ссылки на него.";
            return false;
        }

        Data.Couriers.RemoveAll(c => c.Id == courier.Id);
        Save();
        return true;
    }
}
