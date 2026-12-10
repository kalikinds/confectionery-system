namespace ConfectionerySystem.Models;

public sealed class Recipe
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Торт";
    public string Description { get; set; } = string.Empty;

    /// <summary>Выход готового изделия в граммах.</summary>
    public decimal WeightGrams { get; set; }

    /// <summary>Упаковка на одно изделие, ₽.</summary>
    public decimal PackagingCost { get; set; }

    /// <summary>Работа кондитера на одно изделие, ₽.</summary>
    public decimal LaborCost { get; set; }

    /// <summary>Наценка к полной себестоимости, %.</summary>
    public decimal MarkupPercent { get; set; } = 60m;

    public List<RecipeIngredient> Ingredients { get; set; } = new();
}

public sealed class RecipeIngredient
{
    public int IngredientId { get; set; }
    public decimal Quantity { get; set; }
}
