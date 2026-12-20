using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.Tests;

public sealed class OrderLifecycleTests
{
    private static Order NewOrder(int recipeId, int quantity = 1, int clientId = 4) => new()
    {
        ClientId = clientId,
        RecipeId = recipeId,
        Quantity = quantity,
        DueDate = DateTime.Now.AddDays(2),
        DeliveryType = DeliveryType.Pickup
    };

    [Fact]
    public void CreateOrder_WritesOffIngredients_AndCancelRestoresThem()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("create-cancel");
        var recipe = data.FindRecipe(5)!;
        var before = TestWorkspace.StockSnapshot(data);

        var order = NewOrder(recipeId: 5, quantity: 2);
        Assert.True(data.TryCreateOrder(order, out var error), error);
        Assert.StartsWith("З-", order.Number);
        Assert.Equal(OrderStatus.Accepted, order.Status);
        Assert.True(order.IngredientsWrittenOff);
        Assert.Equal(recipe.Ingredients.Count, order.WrittenOffIngredients.Count);
        Assert.True(order.TotalAmount > 0m);

        foreach (var line in recipe.Ingredients)
        {
            var ingredient = data.FindIngredient(line.IngredientId)!;
            Assert.Equal(before[ingredient.Id] - line.Quantity * 2m, ingredient.StockQuantity);
        }

        Assert.True(data.TryCancelOrder(order, out error), error);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.False(order.IngredientsWrittenOff);

        foreach (var ingredient in data.Data.Ingredients)
        {
            Assert.Equal(before[ingredient.Id], ingredient.StockQuantity);
        }
    }

    [Fact]
    public void UpdateOrder_RecalculatesWriteOffAndComposition()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("update");
        var recipe5 = data.FindRecipe(5)!;
        var recipe3 = data.FindRecipe(3)!;
        var before = TestWorkspace.StockSnapshot(data);

        var order = NewOrder(recipeId: 5, quantity: 1, clientId: 1);
        Assert.True(data.TryCreateOrder(order, out var error), error);

        var updateQuantity = NewOrder(recipeId: 5, quantity: 3, clientId: 2);
        updateQuantity.Id = order.Id;
        updateQuantity.DueDate = DateTime.Now.AddDays(3);
        updateQuantity.Comment = "Новый комментарий";

        Assert.True(data.TryUpdateOrder(updateQuantity, out error), error);
        var saved = data.FindOrder(order.Id)!;
        Assert.Equal(3, saved.Quantity);
        Assert.Equal(2, saved.ClientId);
        Assert.Equal("Новый комментарий", saved.Comment);

        foreach (var line in recipe5.Ingredients)
        {
            var ingredient = data.FindIngredient(line.IngredientId)!;
            Assert.Equal(before[ingredient.Id] - line.Quantity * 3m, ingredient.StockQuantity);
        }

        var updateRecipe = NewOrder(recipeId: 3, quantity: 1, clientId: 2);
        updateRecipe.Id = order.Id;
        updateRecipe.DueDate = DateTime.Now.AddDays(3);

        Assert.True(data.TryUpdateOrder(updateRecipe, out error), error);
        foreach (var line in recipe3.Ingredients)
        {
            var ingredient = data.FindIngredient(line.IngredientId)!;
            Assert.Equal(before[ingredient.Id] - line.Quantity, ingredient.StockQuantity);
        }

        Assert.True(data.TryCancelOrder(order, out error), error);
        foreach (var ingredient in data.Data.Ingredients)
        {
            Assert.Equal(before[ingredient.Id], ingredient.StockQuantity);
        }
    }

    [Fact]
    public void CreateOrder_IsBlocked_WhenIngredientsAreShort()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("shortage");
        var ingredient = data.FindIngredient(8)!;
        ingredient.StockQuantity = 0.01m;
        var ordersBefore = data.Data.Orders.Count;

        var order = NewOrder(recipeId: 5, quantity: 5);

        Assert.False(data.TryCreateOrder(order, out var error));
        Assert.Contains("Недостаточно", error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(ordersBefore, data.Data.Orders.Count);
        Assert.Equal(0.01m, ingredient.StockQuantity);
    }

    [Fact]
    public void StatusFlow_GoesFromAcceptedToDelivered()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("status");
        var order = NewOrder(recipeId: 5, quantity: 1);

        Assert.True(data.TryCreateOrder(order, out var error), error);
        var stockAfterOrder = TestWorkspace.StockSnapshot(data);

        Assert.True(data.TryChangeStatus(order, OrderStatus.Baking, out error), error);
        Assert.True(data.TryChangeStatus(order, OrderStatus.Decorating, out error), error);
        Assert.True(data.TryChangeStatus(order, OrderStatus.Ready, out error), error);
        Assert.True(data.TryChangeStatus(order, OrderStatus.Delivered, out error), error);

        var saved = data.FindOrder(order.Id)!;
        Assert.Equal(OrderStatus.Delivered, saved.Status);
        Assert.NotNull(saved.CompletedAt);
        Assert.False(data.TryChangeStatus(saved, OrderStatus.Baking, out _));

        foreach (var ingredient in data.Data.Ingredients)
        {
            Assert.Equal(stockAfterOrder[ingredient.Id], ingredient.StockQuantity);
        }
    }

    [Fact]
    public void CourierDelivery_RequiresCourier()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("courier");

        var bad = NewOrder(recipeId: 5);
        bad.DeliveryType = DeliveryType.Courier;
        bad.CourierId = null;

        Assert.False(data.TryCreateOrder(bad, out var error));
        Assert.Contains("курьер", error, StringComparison.OrdinalIgnoreCase);

        var good = NewOrder(recipeId: 5);
        good.DeliveryType = DeliveryType.Courier;
        good.CourierId = 1;
        good.DeliveryAddress = "ул. Тестовая, 1";

        Assert.True(data.TryCreateOrder(good, out error), error);
        Assert.True(data.TryChangeStatus(good, OrderStatus.Baking, out error), error);
        Assert.True(data.TryChangeStatus(good, OrderStatus.Decorating, out error), error);
        Assert.True(data.TryChangeStatus(good, OrderStatus.Ready, out error), error);

        var saved = data.FindOrder(good.Id)!;
        saved.CourierId = null;
        Assert.False(data.TryChangeStatus(good, OrderStatus.Delivered, out error));
        Assert.Contains("курьер", error, StringComparison.OrdinalIgnoreCase);

        saved.CourierId = 1;
        Assert.True(data.TryChangeStatus(good, OrderStatus.Delivered, out error), error);
        Assert.Equal(OrderStatus.Delivered, saved.Status);
    }

    [Fact]
    public void DeleteOrder_RestoresStockForActiveOrder_ButNotForDelivered()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("delete");
        var before = TestWorkspace.StockSnapshot(data);

        var active = NewOrder(recipeId: 5, quantity: 2);
        Assert.True(data.TryCreateOrder(active, out var error), error);
        data.DeleteOrder(active);

        foreach (var ingredient in data.Data.Ingredients)
        {
            Assert.Equal(before[ingredient.Id], ingredient.StockQuantity);
        }

        var delivered = NewOrder(recipeId: 5, quantity: 1);
        Assert.True(data.TryCreateOrder(delivered, out error), error);
        Assert.True(data.TryChangeStatus(delivered, OrderStatus.Baking, out error), error);
        Assert.True(data.TryChangeStatus(delivered, OrderStatus.Decorating, out error), error);
        Assert.True(data.TryChangeStatus(delivered, OrderStatus.Ready, out error), error);
        Assert.True(data.TryChangeStatus(delivered, OrderStatus.Delivered, out error), error);

        var stockAfterDelivery = TestWorkspace.StockSnapshot(data);
        data.DeleteOrder(delivered);

        foreach (var ingredient in data.Data.Ingredients)
        {
            Assert.Equal(stockAfterDelivery[ingredient.Id], ingredient.StockQuantity);
        }
    }

    [Fact]
    public void WriteOffSnapshot_ProtectsStock_WhenRecipeChangesLater()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("recipe-snapshot");
        var recipe = data.FindRecipe(5)!;
        var before = TestWorkspace.StockSnapshot(data);

        var order = NewOrder(recipeId: 5, quantity: 2);
        Assert.True(data.TryCreateOrder(order, out var error), error);

        recipe.Ingredients.First(line => line.IngredientId == 1).Quantity += 1m;
        data.Save();

        Assert.True(data.TryCancelOrder(order, out error), error);

        foreach (var ingredient in data.Data.Ingredients)
        {
            Assert.Equal(before[ingredient.Id], ingredient.StockQuantity);
        }
    }
}
