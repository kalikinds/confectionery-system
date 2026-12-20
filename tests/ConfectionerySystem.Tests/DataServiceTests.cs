using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.Tests;

public sealed class DataServiceTests
{
    [Fact]
    public void SaveAndReload_PersistsOrdersAndStock()
    {
        using var workspace = new TestWorkspace();
        var path = workspace.PathFor("persist.json");
        var data = new DataService(path);

        var order = new Order
        {
            ClientId = 1,
            RecipeId = 5,
            Quantity = 2,
            DueDate = DateTime.Now.AddDays(2),
            DeliveryType = DeliveryType.Pickup
        };

        Assert.True(data.TryCreateOrder(order, out var error), error);
        var expectedStock = data.FindIngredient(1)!.StockQuantity;

        Assert.True(File.Exists(path));
        var reloaded = new DataService(path);
        Assert.Equal(data.Data.Orders.Count, reloaded.Data.Orders.Count);
        Assert.Equal(expectedStock, reloaded.FindIngredient(1)!.StockQuantity);
        Assert.Contains(reloaded.Data.Orders, o => o.Id == order.Id && o.Number == order.Number);
        Assert.Equal(OrderStatus.Accepted, reloaded.FindOrder(order.Id)!.Status);
    }

    [Fact]
    public void DeleteGuards_ProtectRelatedEntities()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("guards");

        Assert.False(data.TryDeleteIngredient(data.FindIngredient(1)!, out var error));
        Assert.Contains("рецепт", error, StringComparison.OrdinalIgnoreCase);
        Assert.False(data.TryDeleteRecipe(data.FindRecipe(1)!, out error));
        Assert.Contains("заказ", error, StringComparison.OrdinalIgnoreCase);
        Assert.False(data.TryDeleteClient(data.FindClient(1)!, out _));
        Assert.False(data.TryDeleteCourier(data.FindCourier(1)!, out _));

        var freeIngredient = new Ingredient
        {
            Id = data.NextIngredientId(),
            Name = "Тестовый ингредиент",
            Unit = "кг",
            PricePerUnit = 10m,
            StockQuantity = 1m,
            MinStock = 0m
        };

        data.Data.Ingredients.Add(freeIngredient);
        data.Save();
        Assert.True(data.TryDeleteIngredient(freeIngredient, out error), error);
    }

    [Fact]
    public void AdjustStock_AllowsIncomingAndOutgoing_ButNotNegativeBalance()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("stock-adjust");
        var ingredient = data.FindIngredient(1)!;
        var start = ingredient.StockQuantity;

        Assert.True(data.TryAdjustStock(ingredient, 10m, out var error), error);
        Assert.Equal(start + 10m, ingredient.StockQuantity);

        Assert.True(data.TryAdjustStock(ingredient, -5m, out error), error);
        Assert.Equal(start + 5m, ingredient.StockQuantity);

        Assert.False(data.TryAdjustStock(ingredient, -(start + 1000m), out error));
        Assert.Contains("Недостаточно", error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(start + 5m, ingredient.StockQuantity);
    }

    [Fact]
    public void CorruptDataFile_IsBackedUp_AndDemoDataIsRestored()
    {
        using var workspace = new TestWorkspace();
        var path = workspace.PathFor("corrupt.json");
        File.WriteAllText(path, "{ broken json");

        var data = new DataService(path);

        Assert.Equal(12, data.Data.Orders.Count);
        Assert.True(Directory.GetFiles(workspace.PathFor("."), "corrupt.json.corrupt-*").Length > 0);
    }
}
