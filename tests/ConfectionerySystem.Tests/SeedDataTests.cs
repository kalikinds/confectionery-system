using ConfectionerySystem.Models;

namespace ConfectionerySystem.Tests;

public sealed class SeedDataTests
{
    [Fact]
    public void DemoData_IsFilledAndConsistent()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("seed");

        Assert.Equal(6, data.Data.Clients.Count);
        Assert.Equal(12, data.Data.Ingredients.Count);
        Assert.Equal(5, data.Data.Recipes.Count);
        Assert.Equal(12, data.Data.Orders.Count);
        Assert.Equal(5, data.Data.Couriers.Count);
        Assert.Equal(1, data.Data.Ingredients.Count(i => i.StockQuantity <= i.MinStock));
        Assert.Equal(3, data.Data.Orders.Count(o => o.Status == OrderStatus.Delivered));
    }
}
