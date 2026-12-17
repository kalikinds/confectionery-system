using System.Collections.ObjectModel;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels;

public sealed class ClientsViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly IDialogService _dialogs;
    private readonly List<ClientRowViewModel> _all = new();

    private string _searchText = string.Empty;
    private int _totalCount;
    private int _filteredCount;
    private string _summaryText = string.Empty;

    public ClientsViewModel(DataService data, IDialogService dialogs)
    {
        _data = data;
        _dialogs = dialogs;

        AddClientCommand = new RelayCommand(AddClient);
        EditClientCommand = new RelayCommand<ClientRowViewModel>(EditClient);
        DeleteClientCommand = new RelayCommand<ClientRowViewModel>(DeleteClient);
        RefreshCommand = new RelayCommand(Refresh);

        _data.DataChanged += (_, _) => Refresh();
        Refresh();
    }

    public ObservableCollection<ClientRowViewModel> Clients { get; } = new();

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

    public int TotalCount { get => _totalCount; private set => _totalCount = value; }
    public int FilteredCount { get => _filteredCount; private set => _filteredCount = value; }
    public string SummaryText { get => _summaryText; private set => _summaryText = value; }

    public bool HasClients => Clients.Count > 0;
    public bool HasNoClients => !HasClients;

    public RelayCommand AddClientCommand { get; }
    public RelayCommand<ClientRowViewModel> EditClientCommand { get; }
    public RelayCommand<ClientRowViewModel> DeleteClientCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public void Refresh()
    {
        _all.Clear();

        foreach (var client in _data.Data.Clients.OrderByDescending(c => c.CreatedAt))
        {
            var orders = _data.Data.Orders.Where(o => o.ClientId == client.Id).ToList();
            _all.Add(new ClientRowViewModel(client, orders));
        }

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var search = SearchText.Trim();

        var filtered = _all
            .Where(row => search.Length == 0 || row.Matches(search))
            .OrderByDescending(row => row.OrdersCount)
            .ThenBy(row => row.FullName)
            .ToList();

        Clients.Clear();
        foreach (var row in filtered)
        {
            Clients.Add(row);
        }

        TotalCount = _all.Count;
        FilteredCount = Clients.Count;
        var withDiscount = _all.Count(row => row.Client.DiscountPercent > 0);
        SummaryText = $"{TextHelpers.ClientsCount(TotalCount)} · со скидкой: {withDiscount}";

        OnPropertyChanged(nameof(HasClients));
        OnPropertyChanged(nameof(HasNoClients));
    }

    private void AddClient()
    {
        _dialogs.EditClient(null);
    }

    private void EditClient(ClientRowViewModel? row)
    {
        if (row is not null)
        {
            _dialogs.EditClient(row.Client);
        }
    }

    private void DeleteClient(ClientRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        if (!_dialogs.Confirm($"Удалить клиента «{row.FullName}»?", "Удаление клиента"))
        {
            return;
        }

        if (!_data.TryDeleteClient(row.Client, out var error))
        {
            _dialogs.ShowError(error);
        }
    }
}

public sealed class ClientRowViewModel
{
    public ClientRowViewModel(Client client, IReadOnlyCollection<Order> orders)
    {
        Client = client;

        var nonCancelled = orders.Where(o => o.Status != OrderStatus.Cancelled).ToList();
        OrdersCount = orders.Count;
        TotalSpent = nonCancelled.Sum(o => o.TotalAmount);
        TotalSpentText = TextHelpers.Money(TotalSpent);
        Initials = TextHelpers.Initials(client.FullName);
        DiscountText = client.DiscountPercent > 0 ? $"{client.DiscountPercent}%" : "—";
        HasDiscount = client.DiscountPercent > 0;
        LastOrderText = orders.Count > 0
            ? TextHelpers.FormatDate(orders.Max(o => o.CreatedAt))
            : "Заказов ещё не было";
    }

    public Client Client { get; }
    public string FullName => Client.FullName;
    public string Initials { get; }
    public string Phone => Client.Phone;
    public string Email => Client.Email;
    public string Address => Client.Address;
    public string DiscountText { get; }
    public bool HasDiscount { get; }
    public int OrdersCount { get; }
    public decimal TotalSpent { get; }
    public string TotalSpentText { get; }
    public string LastOrderText { get; }

    public bool Matches(string search)
    {
        return FullName.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Phone.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Email.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Address.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Client.Notes.Contains(search, StringComparison.OrdinalIgnoreCase);
    }
}
