using System.Collections.ObjectModel;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels;

public sealed class CouriersViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly IDialogService _dialogs;
    private readonly List<CourierCardViewModel> _all = new();

    private string _searchText = string.Empty;
    private string _summaryText = string.Empty;

    public CouriersViewModel(DataService data, IDialogService dialogs)
    {
        _data = data;
        _dialogs = dialogs;

        AddCourierCommand = new RelayCommand(AddCourier);
        EditCourierCommand = new RelayCommand<CourierCardViewModel>(EditCourier);
        DeleteCourierCommand = new RelayCommand<CourierCardViewModel>(DeleteCourier);
        ToggleShiftCommand = new RelayCommand<CourierCardViewModel>(ToggleShift);
        RefreshCommand = new RelayCommand(Refresh);

        _data.DataChanged += (_, _) => Refresh();
        Refresh();
    }

    public ObservableCollection<CourierCardViewModel> Couriers { get; } = new();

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

    public string SummaryText { get => _summaryText; private set => _summaryText = value; }
    public bool HasCouriers => Couriers.Count > 0;
    public bool HasNoCouriers => !HasCouriers;

    public RelayCommand AddCourierCommand { get; }
    public RelayCommand<CourierCardViewModel> EditCourierCommand { get; }
    public RelayCommand<CourierCardViewModel> DeleteCourierCommand { get; }
    public RelayCommand<CourierCardViewModel> ToggleShiftCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public void Refresh()
    {
        _all.Clear();

        foreach (var courier in _data.Data.Couriers.OrderByDescending(c => c.IsAvailable).ThenBy(c => c.FullName))
        {
            var orders = _data.Data.Orders.Where(o => o.CourierId == courier.Id).ToList();
            _all.Add(new CourierCardViewModel(courier, orders));
        }

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var search = SearchText.Trim();

        var filtered = _all
            .Where(row => search.Length == 0 || row.Matches(search))
            .OrderByDescending(row => row.IsAvailable)
            .ThenBy(row => row.FullName)
            .ToList();

        Couriers.Clear();
        foreach (var row in filtered)
        {
            Couriers.Add(row);
        }

        var onShift = _all.Count(row => row.IsAvailable);
        SummaryText = $"{_all.Count} {TextHelpers.Plural(_all.Count, "курьер", "курьера", "курьеров")} · на смене: {onShift}";

        OnPropertyChanged(nameof(HasCouriers));
        OnPropertyChanged(nameof(HasNoCouriers));
    }

    private void AddCourier()
    {
        _dialogs.EditCourier(null);
    }

    private void EditCourier(CourierCardViewModel? row)
    {
        if (row is not null)
        {
            _dialogs.EditCourier(row.Courier);
        }
    }

    private void DeleteCourier(CourierCardViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        if (!_dialogs.Confirm($"Удалить курьера «{row.FullName}»?", "Удаление курьера"))
        {
            return;
        }

        if (!_data.TryDeleteCourier(row.Courier, out var error))
        {
            _dialogs.ShowError(error);
        }
    }

    private void ToggleShift(CourierCardViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        if (row.IsAvailable && row.ActiveDeliveries > 0)
        {
            _dialogs.ShowError($"Нельзя снять курьера со смены: у него {row.ActiveDeliveries} {TextHelpers.Plural(row.ActiveDeliveries, "активная доставка", "активные доставки", "активных доставок")}. Сначала завершите или переназначьте заказы.");
            return;
        }

        row.Courier.IsAvailable = !row.Courier.IsAvailable;
        _data.Save();
    }
}

public sealed class CourierCardViewModel
{
    public CourierCardViewModel(Courier courier, IReadOnlyCollection<Order> orders)
    {
        Courier = courier;

        Initials = TextHelpers.Initials(courier.FullName);
        ActiveDeliveries = orders.Count(o => o.Status.IsActive() && o.DeliveryType == DeliveryType.Courier);
        CompletedDeliveries = orders.Count(o => o.Status == OrderStatus.Delivered);
        ActiveDeliveriesText = ActiveDeliveries.ToString();
        CompletedDeliveriesText = CompletedDeliveries.ToString();
        ShiftActionText = courier.IsAvailable ? "Снять со смены" : "Выйти на смену";
        VehicleText = string.IsNullOrWhiteSpace(courier.Vehicle) ? "Транспорт не указан" : courier.Vehicle;
        NotesText = courier.Notes;
    }

    public Courier Courier { get; }
    public string FullName => Courier.FullName;
    public string Phone => Courier.Phone;
    public string Initials { get; }
    public bool IsAvailable => Courier.IsAvailable;
    public string VehicleText { get; }
    public string NotesText { get; }
    public int ActiveDeliveries { get; }
    public int CompletedDeliveries { get; }
    public string ActiveDeliveriesText { get; }
    public string CompletedDeliveriesText { get; }
    public string ShiftActionText { get; }

    public bool Matches(string search)
    {
        return FullName.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Phone.Contains(search, StringComparison.OrdinalIgnoreCase)
            || VehicleText.Contains(search, StringComparison.OrdinalIgnoreCase)
            || NotesText.Contains(search, StringComparison.OrdinalIgnoreCase);
    }
}
