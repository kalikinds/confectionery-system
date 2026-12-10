namespace ConfectionerySystem.Models;

public sealed class Order
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int RecipeId { get; set; }
    public int Quantity { get; set; } = 1;
    public OrderStatus Status { get; set; } = OrderStatus.Accepted;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime DueDate { get; set; } = DateTime.Now.AddDays(1);
    public DateTime? CompletedAt { get; set; }

    public DeliveryType DeliveryType { get; set; } = DeliveryType.Pickup;
    public int? CourierId { get; set; }
    public string DeliveryAddress { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;

    public decimal Subtotal { get; set; }
    public int DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }

    /// <summary>Списаны ли ингредиенты под этот заказ в данный момент.</summary>
    public bool IngredientsWrittenOff { get; set; }

    /// <summary>
    /// Снимок фактически списанных ингредиентов. Нужен для корректного возврата на склад,
    /// даже если рецепт был изменён после оформления заказа.
    /// </summary>
    public List<OrderIngredientUsage> WrittenOffIngredients { get; set; } = new();
}

public sealed class OrderIngredientUsage
{
    public int IngredientId { get; set; }
    public decimal Quantity { get; set; }
}
