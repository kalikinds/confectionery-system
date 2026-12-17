using System.Collections.ObjectModel;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels;

public sealed class StatusFilterOption
{
    public string Name { get; init; } = string.Empty;
    public OrderStatus? Status { get; init; }
}

public sealed class OrdersViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly IDialogService _dialogs;
    private readonly List<OrderRowViewModel> _all = new();

    private string _searchText = string.Empty;
    private StatusFilterOption _selectedStatusFilter;
    private int _totalCount;
    private int _activeCount;
    private int _filteredCount;
    private decimal _filteredAmount;
    private string _summaryText = string.Empty;

    public OrdersViewModel(DataService data, IDialogService dialogs)
    {
        _data = data;
        _dialogs = dialogs;

        StatusFilters = new List<StatusFilterOption>
        {
            new() { Name = "Все статусы", Status = null },
            new() { Name = "Принят", Status = OrderStatus.Accepted },
            new() { Name = "Печётся", Status = OrderStatus.Baking },
            new() { Name = "Украшается", Status = OrderStatus.Decorating },
            new() { Name = "Готов к выдаче", Status = OrderStatus.Ready },
            new() { Name = "Выдан", Status = OrderStatus.Delivered },
            new() { Name = "Отменён", Status = OrderStatus.Cancelled }
        };

        _selectedStatusFilter = StatusFilters[0];

        CreateOrderCommand = new RelayCommand(CreateOrder);
        EditOrderCommand = new RelayCommand<OrderRowViewModel>(EditOrder);
        CancelOrderCommand = new RelayCommand<OrderRowViewModel>(CancelOrder);
        DeleteOrderCommand = new RelayCommand<OrderRowViewModel>(DeleteOrder);
        RefreshCommand = new RelayCommand(Refresh);
        ResetFiltersCommand = new RelayCommand(ResetFilters);

        _data.DataChanged += (_, _) => Refresh();
        Refresh();
    }

    public ObservableCollection<OrderRowViewModel> Orders { get; } = new();
    public List<StatusFilterOption> StatusFilters { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
            {
                ApplyFilter();
            }
        }
    }

    public StatusFilterOption SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set
        {
            if (value is not null && SetProperty(ref _selectedStatusFilter, value))
            {
                ApplyFilter();
            }
        }
    }

    public int TotalCount { get => _totalCount; private set => _totalCount = value; }
    public int ActiveCount { get => _activeCount; private set => _activeCount = value; }
    public int FilteredCount { get => _filteredCount; private set => _filteredCount = value; }
    public decimal FilteredAmount { get => _filteredAmount; private set => _filteredAmount = value; }
    public string SummaryText { get => _summaryText; private set => _summaryText = value; }

    public bool HasOrders => Orders.Count > 0;
    public bool HasNoOrders => !HasOrders;

    public RelayCommand CreateOrderCommand { get; }
    public RelayCommand<OrderRowViewModel> EditOrderCommand { get; }
    public RelayCommand<OrderRowViewModel> CancelOrderCommand { get; }
    public RelayCommand<OrderRowViewModel> DeleteOrderCommand { get; }
    public RelayCommand RefreshCommand { get; }
    public RelayCommand ResetFiltersCommand { get; }

    public void Refresh()
    {
        _all.Clear();
        foreach (var order in _data.Data.Orders)
        {
            _all.Add(new OrderRowViewModel(order, _data));
        }

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<OrderRowViewModel> query = _all;

        if (SelectedStatusFilter?.Status is OrderStatus status)
        {
            query = query.Where(row => row.Status == status);
        }

        var search = SearchText.Trim();
        if (search.Length > 0)
        {
            query = query.Where(row => row.Matches(search));
        }

        var filtered = query
            .OrderBy(row => row.Status.IsActive() ? 0 : 1)
            .ThenBy(row => row.Status.IsActive() ? row.Order.DueDate : DateTime.MaxValue)
            .ThenByDescending(row => row.Order.CreatedAt)
            .ToList();

        Orders.Clear();
        foreach (var row in filtered)
        {
            Orders.Add(row);
        }

        TotalCount = _all.Count;
        ActiveCount = _all.Count(row => row.Status.IsActive());
        FilteredCount = Orders.Count;
        FilteredAmount = Orders.Sum(row => row.Order.TotalAmount);
        SummaryText = $"{TextHelpers.OrdersCount(FilteredCount)} · сумма {TextHelpers.Money(FilteredAmount)}";

        OnPropertyChanged(nameof(HasOrders));
        OnPropertyChanged(nameof(HasNoOrders));
    }

    private void ResetFilters()
    {
        _searchText = string.Empty;
        OnPropertyChanged(nameof(SearchText));

        _selectedStatusFilter = StatusFilters[0];
        OnPropertyChanged(nameof(SelectedStatusFilter));

        ApplyFilter();
    }

    private void CreateOrder()
    {
        _dialogs.EditOrder(null);
    }

    private void EditOrder(OrderRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        if (!row.CanEdit)
        {
            _dialogs.ShowError("Выданный или отменённый заказ нельзя редактировать.");
            return;
        }

        _dialogs.EditOrder(row.Order);
    }

    private void CancelOrder(OrderRowViewModel? row)
    {
        if (row is null || !row.CanCancel)
        {
            return;
        }

        var message = $"Отменить заказ {row.Number}?\nИнгредиенты вернутся на склад, клиент и курьер будут уведомлены по регламенту.";
        if (!_dialogs.Confirm(message, "Отмена заказа"))
        {
            return;
        }

        if (!_data.TryCancelOrder(row.Order, out var error))
        {
            _dialogs.ShowError(error);
        }
    }

    private void DeleteOrder(OrderRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        var message = row.Status.IsActive()
            ? $"Удалить заказ {row.Number}? Активный заказ будет удалён, а списанные ингредиенты вернутся на склад."
            : $"Удалить заказ {row.Number} из истории?";

        if (!_dialogs.Confirm(message, "Удаление заказа"))
        {
            return;
        }

        _data.DeleteOrder(row.Order);
    }
}

public sealed class OrderRowViewModel
{
    public OrderRowViewModel(Order order, DataService data)
    {
        Order = order;

        var client = data.FindClient(order.ClientId);
        var recipe = data.FindRecipe(order.RecipeId);
        var courier = order.CourierId is int courierId ? data.FindCourier(courierId) : null;

        ClientName = client?.FullName ?? "Клиент удалён";
        ClientPhone = client?.Phone ?? string.Empty;
        RecipeName = recipe?.Name ?? "Рецепт удалён";
        CourierName = courier?.FullName ?? string.Empty;

        DeliveryText = order.DeliveryType == DeliveryType.Pickup
            ? "Самовывоз"
            : courier is not null
                ? $"Курьер: {TextHelpers.ShortName(courier.FullName)}"
                : "Курьер не назначен";

        DeliveryTooltip = order.DeliveryType == DeliveryType.Courier && courier is not null
            ? string.IsNullOrWhiteSpace(order.DeliveryAddress)
                ? courier.FullName
                : $"{courier.FullName} · {order.DeliveryAddress}"
            : DeliveryText;
    }

    public Order Order { get; }
    public string Number => Order.Number;
    public string CreatedText => TextHelpers.FormatDateTime(Order.CreatedAt);
    public string ClientName { get; }
    public string ClientPhone { get; }
    public string RecipeName { get; }
    public string CourierName { get; }
    public string QuantityText => $"× {Order.Quantity}";
    public string DueText => TextHelpers.FormatDue(Order.DueDate);
    public bool IsOverdue => Order.Status.IsActive() && Order.DueDate < DateTime.Now;
    public string DeliveryText { get; }
    public string DeliveryTooltip { get; }
    public string DeliveryIcon => Order.DeliveryType == DeliveryType.Courier ? "\uE806" : "\uE719";
    public string TotalText => TextHelpers.Money(Order.TotalAmount);
    public OrderStatus Status => Order.Status;
    public string StatusDisplay => Order.Status.ToDisplayName();
    public bool CanEdit => Order.Status.IsActive();
    public bool CanCancel => Order.Status.IsActive();

    public bool Matches(string search)
    {
        return Number.Contains(search, StringComparison.OrdinalIgnoreCase)
            || ClientName.Contains(search, StringComparison.OrdinalIgnoreCase)
            || ClientPhone.Contains(search, StringComparison.OrdinalIgnoreCase)
            || RecipeName.Contains(search, StringComparison.OrdinalIgnoreCase)
            || CourierName.Contains(search, StringComparison.OrdinalIgnoreCase)
            || DeliveryText.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Order.Comment.Contains(search, StringComparison.OrdinalIgnoreCase);
    }
}
