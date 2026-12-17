using System.Collections.ObjectModel;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels;

public sealed class StatusBoardViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly IDialogService _dialogs;

    private string _summaryText = string.Empty;
    private string _overdueText = string.Empty;
    private bool _hasOverdue;

    public StatusBoardViewModel(DataService data, IDialogService dialogs)
    {
        _data = data;
        _dialogs = dialogs;

        MoveNextCommand = new RelayCommand<OrderCardViewModel>(MoveNext);
        MoveBackCommand = new RelayCommand<OrderCardViewModel>(MoveBack);
        EditOrderCommand = new RelayCommand<OrderCardViewModel>(EditOrder);
        RefreshCommand = new RelayCommand(Refresh);

        _data.DataChanged += (_, _) => Refresh();
        Refresh();
    }

    public ObservableCollection<StatusColumnViewModel> Columns { get; } = new();

    public string SummaryText { get => _summaryText; private set => _summaryText = value; }
    public string OverdueText { get => _overdueText; private set => _overdueText = value; }
    public bool HasOverdue { get => _hasOverdue; private set => _hasOverdue = value; }

    public RelayCommand<OrderCardViewModel> MoveNextCommand { get; }
    public RelayCommand<OrderCardViewModel> MoveBackCommand { get; }
    public RelayCommand<OrderCardViewModel> EditOrderCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public void Refresh()
    {
        var active = _data.Data.Orders.Where(o => o.Status.IsActive()).ToList();
        var overdue = active.Count(o => o.DueDate < DateTime.Now);
        var totalItems = active.Sum(o => o.Quantity);

        SummaryText = $"{TextHelpers.OrdersCount(active.Count)} в производстве · {totalItems} {TextHelpers.Plural(totalItems, "изделие", "изделия", "изделий")}";
        OverdueText = $"Просрочено: {overdue}";
        HasOverdue = overdue > 0;

        var statuses = new[] { OrderStatus.Accepted, OrderStatus.Baking, OrderStatus.Decorating, OrderStatus.Ready };

        Columns.Clear();
        foreach (var status in statuses)
        {
            var column = new StatusColumnViewModel
            {
                Status = status,
                Title = status.ToDisplayName()
            };

            foreach (var order in active.Where(o => o.Status == status).OrderBy(o => o.DueDate))
            {
                column.Orders.Add(new OrderCardViewModel(order, _data));
            }

            Columns.Add(column);
        }

        OnPropertyChanged(nameof(SummaryText));
        OnPropertyChanged(nameof(OverdueText));
        OnPropertyChanged(nameof(HasOverdue));
    }

    private void MoveNext(OrderCardViewModel? card)
    {
        if (card is null)
        {
            return;
        }

        var next = card.Status.NextActiveStatus();
        if (next is null)
        {
            return;
        }

        if (!_data.TryChangeStatus(card.Order, next.Value, out var error))
        {
            _dialogs.ShowError(error);
        }
    }

    private void MoveBack(OrderCardViewModel? card)
    {
        if (card is null)
        {
            return;
        }

        var previous = card.Status.PreviousActiveStatus();
        if (previous is null)
        {
            return;
        }

        if (!_data.TryChangeStatus(card.Order, previous.Value, out var error))
        {
            _dialogs.ShowError(error);
        }
    }

    private void EditOrder(OrderCardViewModel? card)
    {
        if (card is null)
        {
            return;
        }

        _dialogs.EditOrder(card.Order);
    }
}

public sealed class StatusColumnViewModel : ObservableObject
{
    public OrderStatus Status { get; init; }
    public string Title { get; init; } = string.Empty;
    public ObservableCollection<OrderCardViewModel> Orders { get; } = new();
    public int Count => Orders.Count;
    public bool HasNoOrders => Orders.Count == 0;
}

public sealed class OrderCardViewModel
{
    public OrderCardViewModel(Order order, DataService data)
    {
        Order = order;

        var client = data.FindClient(order.ClientId);
        var recipe = data.FindRecipe(order.RecipeId);
        var courier = order.CourierId is int courierId ? data.FindCourier(courierId) : null;

        ClientName = client?.FullName ?? "Клиент удалён";
        RecipeName = recipe?.Name ?? "Рецепт удалён";
        ClientLine = $"{ClientName} · {order.Quantity} шт.";
        DueText = TextHelpers.FormatDue(order.DueDate);
        IsOverdue = order.Status.IsActive() && order.DueDate < DateTime.Now;

        DeliveryIcon = order.DeliveryType == DeliveryType.Courier ? "\uE806" : "\uE719";
        DeliveryText = order.DeliveryType == DeliveryType.Pickup
            ? "Самовывоз"
            : courier is not null
                ? $"Курьер: {courier.FullName}"
                : "Курьер не назначен";

        NeedsCourier = order.DeliveryType == DeliveryType.Courier && order.CourierId is null;
    }

    public Order Order { get; }
    public string Number => Order.Number;
    public string RecipeName { get; }
    public string ClientName { get; }
    public string ClientLine { get; }
    public string DueText { get; }
    public bool IsOverdue { get; }
    public string DeliveryIcon { get; }
    public string DeliveryText { get; }
    public bool NeedsCourier { get; }
    public OrderStatus Status => Order.Status;
    public bool CanMoveBack => Order.Status.PreviousActiveStatus() is not null;

    public string NextActionText => Order.Status switch
    {
        OrderStatus.Accepted => "Начать печь",
        OrderStatus.Baking => "К украшению",
        OrderStatus.Decorating => "Готов к выдаче",
        OrderStatus.Ready => "Выдать",
        _ => string.Empty
    };
}
