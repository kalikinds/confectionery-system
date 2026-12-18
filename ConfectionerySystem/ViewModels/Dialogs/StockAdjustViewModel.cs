using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels.Dialogs;

public sealed class StockAdjustViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly Ingredient _ingredient;

    private string _selectedOperation;
    private decimal _quantity;
    private string _errorMessage = string.Empty;

    public StockAdjustViewModel(DataService data, Ingredient ingredient)
    {
        _data = data;
        _ingredient = ingredient;
        OperationOptions = new List<string> { "Приход", "Списание" };
        _selectedOperation = OperationOptions[0];
    }

    public List<string> OperationOptions { get; }

    public string Title => "Корректировка остатка";
    public string Subtitle => $"{_ingredient.Name} · сейчас на складе {TextHelpers.FormatQuantity(_ingredient.StockQuantity, _ingredient.Unit)}";
    public string SaveButtonText => "Применить";

    public string SelectedOperation
    {
        get => _selectedOperation;
        set
        {
            if (SetProperty(ref _selectedOperation, value ?? OperationOptions[0]))
            {
                OnPropertyChanged(nameof(ResultText));
                OnPropertyChanged(nameof(IsResultNegative));
            }
        }
    }

    public decimal Quantity
    {
        get => _quantity;
        set
        {
            var clamped = Math.Max(0m, value);
            if (clamped != value)
            {
                OnPropertyChanged(nameof(Quantity));
            }

            if (SetProperty(ref _quantity, clamped))
            {
                OnPropertyChanged(nameof(ResultText));
                OnPropertyChanged(nameof(IsResultNegative));
            }
        }
    }

    public string Unit => _ingredient.Unit;
    public string CurrentStockText => TextHelpers.FormatQuantity(_ingredient.StockQuantity, _ingredient.Unit);
    public decimal ResultQuantity => _ingredient.StockQuantity + Delta;
    public decimal Delta => SelectedOperation == "Приход" ? Quantity : -Quantity;
    public string ResultText => TextHelpers.FormatQuantity(ResultQuantity, Unit);
    public bool IsResultNegative => ResultQuantity < 0m;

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

    public bool TrySave(out string error)
    {
        error = string.Empty;
        ErrorMessage = string.Empty;

        if (Quantity <= 0m)
        {
            return Fail("Укажите количество больше нуля.", out error);
        }

        if (ResultQuantity < 0m)
        {
            return Fail("Остаток на складе не может стать отрицательным.", out error);
        }

        if (!_data.TryAdjustStock(_ingredient, Delta, out error))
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
