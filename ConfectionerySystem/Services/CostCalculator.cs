using ConfectionerySystem.Models;

namespace ConfectionerySystem.Services;

public sealed record OrderTotals(
    decimal UnitPrice,
    decimal Subtotal,
    int DiscountPercent,
    decimal DiscountAmount,
    decimal TotalAmount);

public sealed record StockShortage(
    int IngredientId,
    string Name,
    string Unit,
    decimal Required,
    decimal Available,
    decimal Missing);

/// <summary>
/// Единая точка расчёта себестоимости, цены и потребности в ингредиентах.
/// Используется и в интерфейсе, и при оформлении заказов, и в демо-данных.
/// </summary>
public static class CostCalculator
{
    public static decimal RoundMoney(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static decimal GetIngredientCost(Recipe recipe, IReadOnlyDictionary<int, Ingredient> ingredients, decimal count = 1m)
    {
        decimal sum = 0m;
        foreach (var line in recipe.Ingredients)
        {
            if (ingredients.TryGetValue(line.IngredientId, out var ingredient))
            {
                sum += line.Quantity * ingredient.PricePerUnit;
            }
        }

        return sum * count;
    }

    public static decimal GetExtraCostPerCake(Recipe recipe) => recipe.PackagingCost + recipe.LaborCost;

    public static decimal GetTotalCostPerCake(Recipe recipe, IReadOnlyDictionary<int, Ingredient> ingredients)
        => GetIngredientCost(recipe, ingredients) + GetExtraCostPerCake(recipe);

    public static decimal GetUnitPrice(decimal totalCostPerCake, decimal markupPercent)
        => RoundMoney(totalCostPerCake * (1m + Math.Max(0m, markupPercent) / 100m));

    public static decimal GetUnitPrice(Recipe recipe, IReadOnlyDictionary<int, Ingredient> ingredients)
        => GetUnitPrice(GetTotalCostPerCake(recipe, ingredients), recipe.MarkupPercent);

    public static OrderTotals CalculateOrderTotals(
        Recipe recipe,
        int quantity,
        int discountPercent,
        IReadOnlyDictionary<int, Ingredient> ingredients)
    {
        var unitPrice = GetUnitPrice(recipe, ingredients);
        var subtotal = RoundMoney(unitPrice * quantity);
        var discount = Math.Clamp(discountPercent, 0, 100);
        var discountAmount = RoundMoney(subtotal * discount / 100m);
        return new OrderTotals(unitPrice, subtotal, discount, discountAmount, subtotal - discountAmount);
    }

    /// <summary>Сколько целых изделий можно приготовить из текущего остатка.</summary>
    public static int GetMaxCakesFromStock(Recipe recipe, IReadOnlyDictionary<int, Ingredient> ingredients)
    {
        if (recipe.Ingredients.Count == 0)
        {
            return 0;
        }

        int? min = null;
        foreach (var line in recipe.Ingredients)
        {
            if (line.Quantity <= 0m || !ingredients.TryGetValue(line.IngredientId, out var ingredient))
            {
                return 0;
            }

            var possible = (int)Math.Floor(ingredient.StockQuantity / line.Quantity);
            min = min is null ? possible : Math.Min(min.Value, possible);
        }

        return min ?? 0;
    }

    public static List<StockShortage> GetShortages(
        Recipe recipe,
        IReadOnlyDictionary<int, Ingredient> ingredients,
        decimal count,
        IReadOnlyDictionary<int, decimal>? reserved = null)
    {
        var result = new List<StockShortage>();

        foreach (var line in recipe.Ingredients)
        {
            if (!ingredients.TryGetValue(line.IngredientId, out var ingredient))
            {
                continue;
            }

            var required = line.Quantity * count;
            var available = ingredient.StockQuantity + (reserved is not null && reserved.TryGetValue(ingredient.Id, out var extra) ? extra : 0m);

            if (available < required)
            {
                result.Add(new StockShortage(
                    ingredient.Id,
                    ingredient.Name,
                    ingredient.Unit,
                    required,
                    available,
                    required - available));
            }
        }

        return result;
    }

    public static string BuildShortageMessage(IEnumerable<StockShortage> shortages)
    {
        var parts = shortages.Select(s => $"{s.Name} — не хватает {s.Missing:0.###} {s.Unit}");
        return "Недостаточно ингредиентов: " + string.Join("; ", parts) + ".";
    }
}
