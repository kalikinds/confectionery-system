using System.Globalization;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels.Dialogs;

public sealed class DeliveryOption
{
    public DeliveryType Type { get; init; }
    public string Name { get; init; } = string.Empty;
}

public sealed class OrderEditorViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly Order? _existing;
    private string _lastAutoAddress = string.Empty;

    private Client? _selectedClient;
    private Recipe? _selectedRecipe;
    private int _quantity = 1;
    private DateTime _dueDate = DateTime.Today.AddDays(1);
    private string _selectedDueTime = "18:00";
    private DeliveryOption _selectedDeliveryOption;
    private Courier? _selectedCourier;
    private string _deliveryAddress = string.Empty;
    private string _comment = string.Empty;

    private decimal _unitPrice;
    private decimal _subtotal;
    private decimal _discountAmount;
    private decimal _totalAmount;
    private decimal _costAmount;
    private bool _hasShortages;
    private string _stockMessage = string.Empty;
    private string _errorMessage = string.Empty;

    public OrderEditorViewModel(DataService data, Order? order)
    {
        _data = data;
        _existing = order;

        Clients = data.Data.Clients.OrderBy(c => c.FullName).ToList();
        Recipes = data.Data.Recipes.OrderBy(r => r.Name).ToList();
        Couriers = data.Data.Couriers
            .Where(c => c.IsAvailable || (order?.CourierId is int id && id == c.Id))
            .OrderBy(c => c.FullName)
            .ToList();

        DeliveryOptions = new List<DeliveryOption>
        {
            new() { Type = DeliveryType.Pickup, Name = "Самовывоз" },
            new() { Type = DeliveryType.Courier, Name = "Доставка курьером" }
        };

        DueTimeOptions = Enumerable.Range(10, 11).Select(hour => $"{hour:00}:00").ToList();

        _selectedDeliveryOption = DeliveryOptions[0];

        if (order is not null)
        {
            _selectedClient = Clients.FirstOrDefault(c => c.Id == order.ClientId) ?? Clients.FirstOrDefault();
            _selectedRecipe = Recipes.FirstOrDefault(r => r.Id == order.RecipeId) ?? Recipes.FirstOrDefault();
            _quantity = Math.Clamp(order.Quantity, 1, 1000);
            _dueDate = order.DueDate.Date;

            var timeText = order.DueDate.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (!DueTimeOptions.Contains(timeText))
            {
                DueTimeOptions.Add(timeText);
                DueTimeOptions.Sort(StringComparer.Ordinal);
            }

            _selectedDueTime = timeText;
            _selectedDeliveryOption = DeliveryOptions.FirstOrDefault(o => o.Type == order.DeliveryType) ?? DeliveryOptions[0];
            _selectedCourier = Couriers.FirstOrDefault(c => c.Id == order.CourierId);
            _deliveryAddress = order.DeliveryAddress;
            _comment = order.Comment;
        }
        else
        {
            _selectedClient = Clients.FirstOrDefault();
            _selectedRecipe = Recipes.FirstOrDefault();
            _quantity = 1;
            _dueDate = DateTime.Today.AddDays(1);
            _selectedDueTime = "18:00";
            _selectedDeliveryOption = DeliveryOptions[0];
            _deliveryAddress = string.Empty;
            _comment = string.Empty;
        }

        _lastAutoAddress = _selectedClient?.Address ?? string.Empty;
        Recalculate();
    }

    public List<Client> Clients { get; }
    public List<Recipe> Recipes { get; }
    public List<Courier> Couriers { get; }
    public List<DeliveryOption> DeliveryOptions { get; }
    public List<string> DueTimeOptions { get; }

    public bool IsEdit => _existing is not null;
    public string Title => _existing is not null ? $"Заказ {_existing.Number}" : "Новый заказ";
    public string Subtitle => _existing is not null
        ? $"Создан {TextHelpers.FormatDateTime(_existing.CreatedAt)} · статус «{_existing.Status.ToDisplayName()}»"
        : "Заполните параметры — номер, скидка и стоимость рассчитаются автоматически";
    public string SaveButtonText => IsEdit ? "Сохранить изменения" : "Создать заказ";

    public Client? SelectedClient
    {
        get => _selectedClient;
        set
        {
            if (SetProperty(ref _selectedClient, value))
            {
                OnPropertyChanged(nameof(ClientPhone));
                OnPropertyChanged(nameof(ClientAddress));
                OnPropertyChanged(nameof(ClientDiscountText));
                OnPropertyChanged(nameof(HasDiscount));

                if (IsCourierDelivery && value is not null)
                {
                    if (string.IsNullOrWhiteSpace(_deliveryAddress)
                        || string.Equals(_deliveryAddress, _lastAutoAddress, StringComparison.Ordinal))
                    {
                        DeliveryAddress = value.Address;
                    }
                }

                _lastAutoAddress = value?.Address ?? string.Empty;
                Recalculate();
            }
        }
    }

    public Recipe? SelectedRecipe
    {
        get => _selectedRecipe;
        set
        {
            if (SetProperty(ref _selectedRecipe, value))
            {
                OnPropertyChanged(nameof(RecipeMetaText));
                Recalculate();
            }
        }
    }

    public int Quantity
    {
        get => _quantity;
        set
        {
            var clamped = Math.Clamp(value, 1, 1000);
            if (clamped != value)
            {
                OnPropertyChanged(nameof(Quantity));
            }

            if (SetProperty(ref _quantity, clamped))
            {
                Recalculate();
            }
        }
    }

    public DateTime DueDate
    {
        get => _dueDate;
        set
        {
            var date = value.Date;
            if (SetProperty(ref _dueDate, date))
            {
                OnPropertyChanged(nameof(DueDate));
            }
        }
    }

    public string SelectedDueTime
    {
        get => _selectedDueTime;
        set => SetProperty(ref _selectedDueTime, value ?? "18:00");
    }

    public DeliveryOption SelectedDeliveryOption
    {
        get => _selectedDeliveryOption;
        set
        {
            if (value is not null && SetProperty(ref _selectedDeliveryOption, value))
            {
                OnPropertyChanged(nameof(IsCourierDelivery));
                OnPropertyChanged(nameof(IsCourierEnabled));
                OnPropertyChanged(nameof(AddressEnabled));

                if (IsCourierDelivery)
                {
                    if (SelectedCourier is null)
                    {
                        SelectedCourier = Couriers.FirstOrDefault();
                    }

                    if (string.IsNullOrWhiteSpace(_deliveryAddress) && SelectedClient is not null)
                    {
                        DeliveryAddress = SelectedClient.Address;
                    }
                }
            }
        }
    }

    public Courier? SelectedCourier
    {
        get => _selectedCourier;
        set => SetProperty(ref _selectedCourier, value);
    }

    public string DeliveryAddress
    {
        get => _deliveryAddress;
        set => SetProperty(ref _deliveryAddress, value ?? string.Empty);
    }

    public string Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value ?? string.Empty);
    }

    public bool IsCourierDelivery => SelectedDeliveryOption?.Type == DeliveryType.Courier;
    public bool IsCourierEnabled => IsCourierDelivery;
    public bool AddressEnabled => IsCourierDelivery;
    public bool NoCouriers => Couriers.Count == 0;

    public string ClientPhone => SelectedClient?.Phone ?? "—";
    public string ClientAddress => SelectedClient?.Address ?? "—";
    public string ClientDiscountText => SelectedClient is null
        ? "—"
        : SelectedClient.DiscountPercent > 0 ? $"{SelectedClient.DiscountPercent}%" : "без скидки";

    public bool HasDiscount => SelectedClient is not null && SelectedClient.DiscountPercent > 0;

    public string RecipeMetaText
    {
        get
        {
            if (SelectedRecipe is null)
            {
                return "—";
            }

            var map = _data.IngredientMap();
            var price = CostCalculator.GetUnitPrice(SelectedRecipe, map);
            return $"{SelectedRecipe.Category} · {TextHelpers.FormatWeight(SelectedRecipe.WeightGrams)} · {TextHelpers.Money(price)}";
        }
    }

    public string UnitPriceText => TextHelpers.Money(_unitPrice);
    public string SubtotalText => TextHelpers.Money(_subtotal);
    public string DiscountLineText => SelectedClient is not null && SelectedClient.DiscountPercent > 0
        ? $"Скидка клиента ({SelectedClient.DiscountPercent}%)"
        : "Скидка клиента";
    public string DiscountAmountText => _discountAmount > 0m ? $"−{TextHelpers.Money(_discountAmount)}" : "0,00 ₽";
    public string TotalText => TextHelpers.Money(_totalAmount);
    public string CostText => TextHelpers.Money(_costAmount);
    public string ProfitText => TextHelpers.Money(_totalAmount - _costAmount);
    public string StockMessage => _stockMessage;
    public bool HasShortages => _hasShortages;
    public bool StockOk => !_hasShortages;

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    private void Recalculate()
    {
        var recipe = _selectedRecipe;
        var client = _selectedClient;

        if (recipe is null || client is null)
        {
            _unitPrice = 0m;
            _subtotal = 0m;
            _discountAmount = 0m;
            _totalAmount = 0m;
            _costAmount = 0m;
            _hasShortages = false;
            _stockMessage = "Выберите клиента и рецепт, чтобы рассчитать стоимость.";
            OnPropertyChanged(string.Empty);
            return;
        }

        var map = _data.IngredientMap();
        var totals = CostCalculator.CalculateOrderTotals(recipe, _quantity, client.DiscountPercent, map);

        _unitPrice = totals.UnitPrice;
        _subtotal = totals.Subtotal;
        _discountAmount = totals.DiscountAmount;
        _totalAmount = totals.TotalAmount;
        _costAmount = CostCalculator.GetTotalCostPerCake(recipe, map) * _quantity;

        var shortages = _data.GetShortages(recipe, _quantity, _existing);
        _hasShortages = shortages.Count > 0;
        _stockMessage = _hasShortages
            ? CostCalculator.BuildShortageMessage(shortages)
            : $"Ингредиентов достаточно для {TextHelpers.ProductsGenitive(_quantity)}";

        OnPropertyChanged(string.Empty);
    }

    public bool TrySave(out string error)
    {
        error = string.Empty;
        ErrorMessage = string.Empty;

        if (SelectedClient is null)
        {
            return Fail("Выберите клиента.", out error);
        }

        if (SelectedRecipe is null)
        {
            return Fail("Выберите рецепт.", out error);
        }

        var dueDate = DueDate.Date;
        if (dueDate < DateTime.Today)
        {
            return Fail("Срок изготовления не может быть раньше сегодняшнего дня.", out error);
        }

        if (!TimeSpan.TryParseExact(SelectedDueTime, @"hh\:mm", CultureInfo.InvariantCulture, out var time))
        {
            time = new TimeSpan(18, 0, 0);
        }

        var due = dueDate + time;
        if (due <= DateTime.Now)
        {
            return Fail("Срок изготовления должен быть позже текущего времени.", out error);
        }

        if (IsCourierDelivery)
        {
            if (SelectedCourier is null)
            {
                return Fail("Для доставки курьером выберите курьера.", out error);
            }

            if (string.IsNullOrWhiteSpace(DeliveryAddress))
            {
                return Fail("Укажите адрес доставки.", out error);
            }
        }

        var draft = new Order
        {
            Id = _existing?.Id ?? 0,
            ClientId = SelectedClient.Id,
            RecipeId = SelectedRecipe.Id,
            Quantity = Quantity,
            DueDate = due,
            DeliveryType = SelectedDeliveryOption.Type,
            CourierId = IsCourierDelivery ? SelectedCourier?.Id : null,
            DeliveryAddress = IsCourierDelivery ? DeliveryAddress.Trim() : string.Empty,
            Comment = Comment.Trim()
        };

        var ok = _existing is null
            ? _data.TryCreateOrder(draft, out error)
            : _data.TryUpdateOrder(draft, out error);

        if (!ok)
        {
            return Fail(error, out _);
        }

        return true;
    }

    private bool Fail(string message, out string error)
    {
        ErrorMessage = message;
        error = message;
        return false;
    }
}
