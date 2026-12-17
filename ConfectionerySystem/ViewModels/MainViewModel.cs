using System.Collections.ObjectModel;
using System.Globalization;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly IDialogService _dialogs;
    private NavigationItem? _selectedNav;

    public MainViewModel(DataService data, IDialogService dialogs)
    {
        _data = data;
        _dialogs = dialogs;

        Dashboard = new DashboardViewModel(data);
        Orders = new OrdersViewModel(data, dialogs);
        StatusBoard = new StatusBoardViewModel(data, dialogs);
        Clients = new ClientsViewModel(data, dialogs);
        Recipes = new RecipesViewModel(data, dialogs);
        Warehouse = new WarehouseViewModel(data, dialogs);
        Couriers = new CouriersViewModel(data, dialogs);
        Calculator = new CostCalculatorViewModel(data, dialogs);

        NavItems = new ObservableCollection<NavigationItem>
        {
            new() { Key = "dashboard", Title = "Панель управления", Subtitle = "Главное о кондитерской сегодня", Icon = "\uE80F", ViewModel = Dashboard },
            new() { Key = "status", Title = "Доска статусов", Subtitle = "Производство заказов по этапам", Icon = "\uE8FD", ViewModel = StatusBoard },
            new() { Key = "orders", Title = "Заказы", Subtitle = "Оформление, сроки и выдача", Icon = "\uE8A5", ViewModel = Orders },
            new() { Key = "clients", Title = "Клиенты", Subtitle = "База покупателей и скидки", Icon = "\uE716", ViewModel = Clients },
            new() { Key = "recipes", Title = "Рецептуры", Subtitle = "Состав тортов, себестоимость и цены", Icon = "\uE8CD", ViewModel = Recipes },
            new() { Key = "warehouse", Title = "Ингредиентный склад", Subtitle = "Остатки, цены и минимальные запасы", Icon = "\uE7B8", ViewModel = Warehouse },
            new() { Key = "couriers", Title = "Курьеры", Subtitle = "Смены и доставка заказов", Icon = "\uE806", ViewModel = Couriers },
            new() { Key = "calculator", Title = "Калькулятор", Subtitle = "Себестоимость торта по ингредиентам", Icon = "\uE8EF", ViewModel = Calculator }
        };

        SelectedNav = NavItems[0];

        var startPage = Environment.GetEnvironmentVariable("CONFECTIONERY_START_PAGE");
        if (!string.IsNullOrWhiteSpace(startPage))
        {
            var page = NavItems.FirstOrDefault(n => string.Equals(n.Key, startPage, StringComparison.OrdinalIgnoreCase));
            if (page is not null)
            {
                SelectedNav = page;
            }
        }

        TodayText = TextHelpers.Capitalize(DateTime.Today.ToString("dddd, d MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU")));
        NewOrderCommand = new RelayCommand(CreateNewOrder);
    }

    public DashboardViewModel Dashboard { get; }
    public OrdersViewModel Orders { get; }
    public StatusBoardViewModel StatusBoard { get; }
    public ClientsViewModel Clients { get; }
    public RecipesViewModel Recipes { get; }
    public WarehouseViewModel Warehouse { get; }
    public CouriersViewModel Couriers { get; }
    public CostCalculatorViewModel Calculator { get; }

    public ObservableCollection<NavigationItem> NavItems { get; }

    public NavigationItem? SelectedNav
    {
        get => _selectedNav;
        set
        {
            if (SetProperty(ref _selectedNav, value))
            {
                OnPropertyChanged(nameof(CurrentViewModel));
                OnPropertyChanged(nameof(CurrentTitle));
                OnPropertyChanged(nameof(CurrentSubtitle));
            }
        }
    }

    public ObservableObject? CurrentViewModel => SelectedNav?.ViewModel;
    public string CurrentTitle => SelectedNav?.Title ?? "Система учёта кондитерской";
    public string CurrentSubtitle => SelectedNav?.Subtitle ?? string.Empty;
    public string TodayText { get; }

    public RelayCommand NewOrderCommand { get; }

    private void CreateNewOrder()
    {
        var ordersNav = NavItems.FirstOrDefault(n => n.Key == "orders");
        if (ordersNav is not null)
        {
            SelectedNav = ordersNav;
        }

        Orders.CreateOrderCommand.Execute(null);
    }
}
