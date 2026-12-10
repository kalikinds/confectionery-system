namespace ConfectionerySystem.Models;

/// <summary>Корневой объект локального хранилища (JSON).</summary>
public sealed class AppData
{
    public List<Client> Clients { get; set; } = new();
    public List<Ingredient> Ingredients { get; set; } = new();
    public List<Recipe> Recipes { get; set; } = new();
    public List<Order> Orders { get; set; } = new();
    public List<Courier> Couriers { get; set; } = new();
}
