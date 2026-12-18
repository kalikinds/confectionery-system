using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;

namespace ConfectionerySystem.ViewModels.Dialogs;

public sealed class RecipeLineViewModel : ObservableObject
{
    private Ingredient? _selectedIngredient;
    private decimal _quantity;

    public RecipeLineViewModel(IReadOnlyList<Ingredient> availableIngredients, Ingredient? selectedIngredient = null, decimal quantity = 0.1m)
    {
        AvailableIngredients = availableIngredients;
        _selectedIngredient = selectedIngredient;
        _quantity = quantity;
    }

    public IReadOnlyList<Ingredient> AvailableIngredients { get; }

    public Ingredient? SelectedIngredient
    {
        get => _selectedIngredient;
        set
        {
            if (SetProperty(ref _selectedIngredient, value))
            {
                OnPropertyChanged(nameof(Unit));
                OnPropertyChanged(nameof(PricePerUnit));
                OnPropertyChanged(nameof(PriceText));
                OnPropertyChanged(nameof(Sum));
                OnPropertyChanged(nameof(SumText));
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
                OnPropertyChanged(nameof(Sum));
                OnPropertyChanged(nameof(SumText));
            }
        }
    }

    public string Unit => SelectedIngredient?.Unit ?? string.Empty;
    public decimal PricePerUnit => SelectedIngredient?.PricePerUnit ?? 0m;
    public string PriceText => TextHelpers.Money(PricePerUnit);
    public decimal Sum => Quantity * PricePerUnit;
    public string SumText => TextHelpers.Money(Sum);
}
