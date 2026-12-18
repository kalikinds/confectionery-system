using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels.Dialogs;

public sealed class IngredientEditorViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly Ingredient? _existing;

    private string _name = string.Empty;
    private string _selectedUnit = "кг";
    private decimal _pricePerUnit;
    private decimal _stockQuantity;
    private decimal _minStock;
    private string _supplier = string.Empty;
    private string _errorMessage = string.Empty;

    public IngredientEditorViewModel(DataService data, Ingredient? ingredient)
    {
        _data = data;
        _existing = ingredient;

        if (ingredient is not null)
        {
            _name = ingredient.Name;
            _selectedUnit = ingredient.Unit;
            _pricePerUnit = ingredient.PricePerUnit;
            _stockQuantity = ingredient.StockQuantity;
            _minStock = ingredient.MinStock;
            _supplier = ingredient.Supplier;
        }
    }

    public IReadOnlyList<string> Units { get; } = new[] { "кг", "г", "л", "мл", "шт" };

    public string Title => _existing is null ? "Новый ингредиент" : "Редактирование ингредиента";
    public string Subtitle => _existing is null
        ? "Укажите цену за единицу и текущий остаток"
        : $"Последнее изменение: {TextHelpers.FormatDateTime(_existing.UpdatedAt)}";
    public string SaveButtonText => _existing is null ? "Добавить ингредиент" : "Сохранить изменения";

    public string Name { get => _name; set => SetProperty(ref _name, value ?? string.Empty); }

    public string SelectedUnit
    {
        get => _selectedUnit;
        set => SetProperty(ref _selectedUnit, string.IsNullOrWhiteSpace(value) ? "кг" : value);
    }

    public decimal PricePerUnit
    {
        get => _pricePerUnit;
        set
        {
            var clamped = Math.Max(0m, value);
            if (clamped != value)
            {
                OnPropertyChanged(nameof(PricePerUnit));
            }

            SetProperty(ref _pricePerUnit, clamped);
        }
    }

    public decimal StockQuantity
    {
        get => _stockQuantity;
        set
        {
            var clamped = Math.Max(0m, value);
            if (clamped != value)
            {
                OnPropertyChanged(nameof(StockQuantity));
            }

            SetProperty(ref _stockQuantity, clamped);
        }
    }

    public decimal MinStock
    {
        get => _minStock;
        set
        {
            var clamped = Math.Max(0m, value);
            if (clamped != value)
            {
                OnPropertyChanged(nameof(MinStock));
            }

            SetProperty(ref _minStock, clamped);
        }
    }

    public string Supplier { get => _supplier; set => SetProperty(ref _supplier, value ?? string.Empty); }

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

        if (string.IsNullOrWhiteSpace(Name))
        {
            return Fail("Укажите наименование ингредиента.", out error);
        }

        if (PricePerUnit <= 0m)
        {
            return Fail("Цена за единицу должна быть больше нуля.", out error);
        }

        if (StockQuantity < 0m || MinStock < 0m)
        {
            return Fail("Остаток и минимальный запас не могут быть отрицательными.", out error);
        }

        if (_existing is not null && !string.Equals(_existing.Unit, SelectedUnit, StringComparison.Ordinal))
        {
            var usedInRecipes = _data.Data.Recipes.Any(r => r.Ingredients.Any(line => line.IngredientId == _existing.Id));
            if (usedInRecipes)
            {
                return Fail("Нельзя изменить единицу измерения: ингредиент уже используется в рецептах.", out error);
            }
        }

        var ingredient = _existing ?? new Ingredient
        {
            Id = _data.NextIngredientId()
        };

        ingredient.Name = Name.Trim();
        ingredient.Unit = SelectedUnit;
        ingredient.PricePerUnit = PricePerUnit;
        ingredient.StockQuantity = StockQuantity;
        ingredient.MinStock = MinStock;
        ingredient.Supplier = Supplier.Trim();
        ingredient.UpdatedAt = DateTime.Now;

        if (_existing is null)
        {
            _data.Data.Ingredients.Add(ingredient);
        }

        _data.Save();
        return true;
    }

    private bool Fail(string message, out string error)
    {
        ErrorMessage = message;
        error = message;
        return false;
    }
}
