using System.Collections.ObjectModel;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels;

public sealed class DashboardViewModel : ObservableObject
{
    private readonly DataService _data;

    private int _activeOrdersCount;
    private int _readyCount;
    private decimal _monthRevenue;
    private int _lowStockCount;
    private string _activeOrdersHint = string.Empty;
    private string _readyHint = string.Empty;
    private string _monthRevenueHint = string.Empty;
    private string _lowStockHint = string.Empty;
    private string _greeting = string.Empty;
    private string _heroSummary = string.Empty;

    public DashboardViewModel(DataService data)
    {
        _data = data;
        _data.DataChanged += (_, _) => Refresh();
        Refresh();
    }

    public ObservableCollection<DashboardOrderRow> ActiveOrders { get; } = new();
    public ObservableCollection<LowStockRow> LowStockItems { get; } = new();

    public int ActiveOrdersCount { get => _activeOrdersCount; private set => _activeOrdersCount = value; }
    public int ReadyCount { get => _readyCount; private set => _readyCount = value; }
    public decimal MonthRevenue { get => _monthRevenue; private set => _monthRevenue = value; }
    public int LowStockCount { get => _lowStockCount; private set => _lowStockCount = value; }

    public string ActiveOrdersHint { get => _activeOrdersHint; private set => _activeOrdersHint = value; }
    public string ReadyHint { get => _readyHint; private set => _readyHint = value; }
    public string MonthRevenueText => TextHelpers.Money(MonthRevenue);
    public string MonthRevenueHint { get => _monthRevenueHint; private set => _monthRevenueHint = value; }
    public string LowStockHint { get => _lowStockHint; private set => _lowStockHint = value; }
    public string Greeting { get => _greeting; private set => _greeting = value; }
    public string HeroSummary { get => _heroSummary; private set => _heroSummary = value; }

    public bool HasActiveOrders => ActiveOrders.Count > 0;
    public bool HasNoActiveOrders => !HasActiveOrders;
    public bool HasLowStock => LowStockItems.Count > 0;
    public bool HasNoLowStock => !HasLowStock;

    public void Refresh()
    {
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var active = _data.Data.Orders.Where(o => o.Status.IsActive()).ToList();
        var deliveredThisMonth = _data.Data.Orders
            .Where(o => o.Status == OrderStatus.Delivered && o.CompletedAt is not null && o.CompletedAt.Value >= monthStart)
            .ToList();

        ActiveOrdersCount = active.Count;
        ReadyCount = active.Count(o => o.Status == OrderStatus.Ready);
        MonthRevenue = deliveredThisMonth.Sum(o => o.TotalAmount);

        var lowStock = _data.Data.Ingredients
            .Where(i => i.StockQuantity <= i.MinStock)
            .OrderBy(i => i.StockQuantity <= 0m ? 0 : 1)
            .ThenBy(i => i.MinStock <= 0m ? 0m : i.StockQuantity / i.MinStock)
            .ToList();

        LowStockCount = lowStock.Count;

        ActiveOrdersHint = ReadyCount > 0
            ? $"{ReadyCount} {TextHelpers.Plural(ReadyCount, "заказ готов", "заказа готовы", "заказов готовы")} к выдаче"
            : "Принятые и производимые заказы";

        ReadyHint = ReadyCount > 0 ? "Можно передавать клиентам" : "Пока ничего не готово";

        MonthRevenueHint = $"Выдано {TextHelpers.OrdersCount(deliveredThisMonth.Count)} с начала месяца";

        LowStockHint = lowStock.Count == 0
            ? "Все запасы в норме"
            : $"{TextHelpers.PositionsCount(lowStock.Count)} ниже минимума";

        Greeting = DateTime.Now.Hour switch
        {
            >= 5 and < 12 => "Доброе утро",
            >= 12 and < 18 => "Добрый день",
            >= 18 and < 23 => "Добрый вечер",
            _ => "Доброй ночи"
        };

        var readyWord = TextHelpers.Plural(ReadyCount, "готов", "готовы", "готовы");
        var stockTail = lowStock.Count > 0
            ? $"На складе {TextHelpers.PositionsCount(lowStock.Count)} {TextHelpers.Plural(lowStock.Count, "требует", "требуют", "требуют")} пополнения."
            : "Все запасы на складе в норме.";

        HeroSummary = $"В работе {TextHelpers.OrdersCount(active.Count)}, {ReadyCount} {readyWord} к выдаче. {stockTail}";

        ActiveOrders.Clear();
        foreach (var order in active.OrderBy(o => o.DueDate).Take(6))
        {
            ActiveOrders.Add(new DashboardOrderRow(order, _data));
        }

        LowStockItems.Clear();
        foreach (var ingredient in lowStock.Take(6))
        {
            LowStockItems.Add(new LowStockRow(ingredient));
        }

        OnPropertyChanged(string.Empty);
    }
}

public sealed class DashboardOrderRow
{
    public DashboardOrderRow(Order order, DataService data)
    {
        Order = order;
        var recipeName = data.FindRecipe(order.RecipeId)?.Name ?? "Рецепт удалён";
        var clientName = data.FindClient(order.ClientId)?.FullName ?? "Клиент удалён";
        Title = $"{recipeName} × {order.Quantity}";
        Subtitle = clientName;
        DueText = TextHelpers.FormatDue(order.DueDate);
    }

    public Order Order { get; }
    public string Title { get; }
    public string Subtitle { get; }
    public string DueText { get; }
    public OrderStatus Status => Order.Status;
    public string StatusDisplay => Order.Status.ToDisplayName();
}

public sealed class LowStockRow
{
    public LowStockRow(Ingredient ingredient)
    {
        Name = ingredient.Name;
        StockText = TextHelpers.FormatQuantity(ingredient.StockQuantity, ingredient.Unit);
        MinText = TextHelpers.FormatQuantity(ingredient.MinStock, ingredient.Unit);
        BadgeText = ingredient.StockQuantity <= 0m ? "нет в наличии" : "ниже минимума";
    }

    public string Name { get; }
    public string StockText { get; }
    public string MinText { get; }
    public string BadgeText { get; }
}
