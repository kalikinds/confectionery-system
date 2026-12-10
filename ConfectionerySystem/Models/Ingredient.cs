namespace ConfectionerySystem.Models;

public sealed class Ingredient
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Единица измерения: кг, г, л, мл, шт.</summary>
    public string Unit { get; set; } = "кг";

    public decimal PricePerUnit { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal MinStock { get; set; }
    public string Supplier { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public StockState GetStockState()
    {
        if (StockQuantity <= 0m) return StockState.Out;
        if (StockQuantity <= MinStock) return StockState.Low;
        return StockState.Normal;
    }
}
