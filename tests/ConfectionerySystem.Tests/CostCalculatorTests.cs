using ConfectionerySystem.Services;

namespace ConfectionerySystem.Tests;

public sealed class CostCalculatorTests
{
    [Fact]
    public void CostAndPrice_AreCalculatedFromRecipeIngredients()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("cost");
        var recipe = data.FindRecipe(1)!;
        var map = data.IngredientMap();

        var expectedIngredientCost = recipe.Ingredients.Sum(line => line.Quantity * map[line.IngredientId].PricePerUnit);
        Assert.Equal(expectedIngredientCost, CostCalculator.GetIngredientCost(recipe, map));

        var totalCost = CostCalculator.GetTotalCostPerCake(recipe, map);
        Assert.Equal(expectedIngredientCost + recipe.PackagingCost + recipe.LaborCost, totalCost);

        var unitPrice = CostCalculator.GetUnitPrice(recipe, map);
        Assert.Equal(CostCalculator.RoundMoney(totalCost * (1m + recipe.MarkupPercent / 100m)), unitPrice);
    }

    [Fact]
    public void OrderTotals_ApplyClientDiscount()
    {
        using var workspace = new TestWorkspace();
        var data = workspace.NewService("discount");
        var recipe = data.FindRecipe(1)!;
        var map = data.IngredientMap();
        var unitPrice = CostCalculator.GetUnitPrice(recipe, map);

        var totals = CostCalculator.CalculateOrderTotals(recipe, 2, 5, map);

        Assert.Equal(CostCalculator.RoundMoney(unitPrice * 2), totals.Subtotal);
        Assert.Equal(CostCalculator.RoundMoney(totals.Subtotal * 0.05m), totals.DiscountAmount);
        Assert.Equal(totals.Subtotal - totals.DiscountAmount, totals.TotalAmount);
        Assert.Equal(5, totals.DiscountPercent);
    }
}
