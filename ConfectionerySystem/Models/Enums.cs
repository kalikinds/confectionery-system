namespace ConfectionerySystem.Models;

/// <summary>
/// Этапы жизненного цикла заказа.
/// Первые четыре статуса отображаются на производственной доске.
/// </summary>
public enum OrderStatus
{
    Accepted = 0,
    Baking = 1,
    Decorating = 2,
    Ready = 3,
    Delivered = 4,
    Cancelled = 5
}

public enum DeliveryType
{
    Pickup = 0,
    Courier = 1
}

public enum StockState
{
    Normal = 0,
    Low = 1,
    Out = 2
}

public static class OrderStatusExtensions
{
    public static bool IsActive(this OrderStatus status) => status is OrderStatus.Accepted or OrderStatus.Baking or OrderStatus.Decorating or OrderStatus.Ready;

    public static string ToDisplayName(this OrderStatus status) => status switch
    {
        OrderStatus.Accepted => "Принят",
        OrderStatus.Baking => "Печётся",
        OrderStatus.Decorating => "Украшается",
        OrderStatus.Ready => "Готов к выдаче",
        OrderStatus.Delivered => "Выдан",
        OrderStatus.Cancelled => "Отменён",
        _ => "Неизвестно"
    };

    public static OrderStatus? NextActiveStatus(this OrderStatus status) => status switch
    {
        OrderStatus.Accepted => OrderStatus.Baking,
        OrderStatus.Baking => OrderStatus.Decorating,
        OrderStatus.Decorating => OrderStatus.Ready,
        OrderStatus.Ready => OrderStatus.Delivered,
        _ => null
    };

    public static OrderStatus? PreviousActiveStatus(this OrderStatus status) => status switch
    {
        OrderStatus.Baking => OrderStatus.Accepted,
        OrderStatus.Decorating => OrderStatus.Baking,
        OrderStatus.Ready => OrderStatus.Decorating,
        _ => null
    };
}
