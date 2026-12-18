using System.Collections.ObjectModel;
using System.ComponentModel;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels.Dialogs;

public sealed class RecipeEditorViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly Recipe? _existing;
    private bool _isLoading;

    private string _name = string.Empty;
    private string _category = "Торт";
    private string _description = string.Empty;
    private decimal _weightGrams = 1000m;
    private decimal _packagingCost = 100m;
    private decimal _laborCost = 400m;
    private decimal _markupPercent = 60m;

    private decimal _ingredientCost;
    private decimal _extraCost;
    private decimal _totalCost;
    private decimal _price;
    private decimal _profit;
    private decimal _marginPercent;
    private decimal _costPerKg;

    private string _errorMessage = string.Empty;

    public RecipeEditorViewModel(DataService data, Recipe? recipe)
    {
        _data = data;
        _existing = recipe;

        AvailableIngredients = data.Data.Ingredients.OrderBy(i => i.Name).ToList();

        AddLineCommand = new RelayCommand(AddLine);
        RemoveLineCommand = new RelayCommand<RecipeLineViewModel>(RemoveLine);

        _isLoading = true;

        if (recipe is not null)
        {
            _name = recipe.Name;
            _category = recipe.Category;
            _description = recipe.Description;
            _weightGrams = recipe.WeightGrams;
            _packagingCost = recipe.PackagingCost;
            _laborCost = recipe.LaborCost;
            _markupPercent = recipe.MarkupPercent;

            foreach (var line in recipe.Ingredients)
            {
                var ingredient = AvailableIngredients.FirstOrDefault(i => i.Id == line.IngredientId);
                if (ingredient is not null)
                {
                    AddLineCore(ingredient, line.Quantity);
                }
            }
        }
        else if (AvailableIngredients.Count > 0)
        {
            AddLineCore(AvailableIngredients[0], 0.1m);
        }

        _isLoading = false;
        Recalculate();
    }

    public IReadOnlyList<Ingredient> AvailableIngredients { get; }
    public IReadOnlyList<string> Categories { get; } = new[] { "Торт", "Чизкейк", "Капкейки", "Пирожное", "Другое" };
    public ObservableCollection<RecipeLineViewModel> Lines { get; } = new();

    public string Title => _existing is null ? "Новый рецепт" : "Редактирование рецепта";
    public string Subtitle => _existing is null
        ? "Опишите состав, упаковку и наценку — себестоимость посчитается автоматически"
        : "Себестоимость и цена пересчитываются сразу при изменении состава";
    public string SaveButtonText => _existing is null ? "Создать рецепт" : "Сохранить изменения";

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value ?? string.Empty);
    }

    public string Category
    {
        get => _category;
        set => SetProperty(ref _category, string.IsNullOrWhiteSpace(value) ? "Торт" : value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value ?? string.Empty);
    }

    public decimal WeightGrams
    {
        get => _weightGrams;
        set
        {
            var clamped = Math.Max(0m, value);
            if (clamped != value)
            {
                OnPropertyChanged(nameof(WeightGrams));
            }

            if (SetProperty(ref _weightGrams, clamped))
            {
                Recalculate();
            }
        }
    }

    public decimal PackagingCost
    {
        get => _packagingCost;
        set
        {
            var clamped = Math.Max(0m, value);
            if (clamped != value)
            {
                OnPropertyChanged(nameof(PackagingCost));
            }

            if (SetProperty(ref _packagingCost, clamped))
            {
                Recalculate();
            }
        }
    }

    public decimal LaborCost
    {
        get => _laborCost;
        set
        {
            var clamped = Math.Max(0m, value);
            if (clamped != value)
            {
                OnPropertyChanged(nameof(LaborCost));
            }

            if (SetProperty(ref _laborCost, clamped))
            {
                Recalculate();
            }
        }
    }

    public decimal MarkupPercent
    {
        get => _markupPercent;
        set
        {
            var clamped = Math.Clamp(value, 0m, 1000m);
            if (clamped != value)
            {
                OnPropertyChanged(nameof(MarkupPercent));
            }

            if (SetProperty(ref _markupPercent, clamped))
            {
                Recalculate();
            }
        }
    }

    public decimal IngredientCost => _ingredientCost;
    public decimal ExtraCost => _extraCost;
    public decimal TotalCost => _totalCost;
    public decimal Price => _price;
    public decimal Profit => _profit;
    public decimal MarginPercent => _marginPercent;
    public decimal CostPerKg => _costPerKg;

    public string IngredientCostText => TextHelpers.Money(IngredientCost);
    public string ExtraCostText => TextHelpers.Money(ExtraCost);
    public string TotalCostText => TextHelpers.Money(TotalCost);
    public string PriceText => TextHelpers.Money(Price);
    public string ProfitText => TextHelpers.Money(Profit);
    public string MarginText => $"{MarginPercent:0.#} %";
    public string CostPerKgText => TextHelpers.Money(CostPerKg);

    public bool HasLines => Lines.Count > 0;
    public bool HasNoLines => !HasLines;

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

    public RelayCommand AddLineCommand { get; }
    public RelayCommand<RecipeLineViewModel> RemoveLineCommand { get; }

    private void AddLineCore(Ingredient ingredient, decimal quantity)
    {
        var line = new RecipeLineViewModel(AvailableIngredients, ingredient, quantity);
        line.PropertyChanged += Line_PropertyChanged;
        Lines.Add(line);
        OnPropertyChanged(nameof(HasLines));
        OnPropertyChanged(nameof(HasNoLines));
    }

    private void Line_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(RecipeLineViewModel.SelectedIngredient) or nameof(RecipeLineViewModel.Quantity))
        {
            Recalculate();
        }
    }

    private void AddLine()
    {
        ErrorMessage = string.Empty;

        var usedIds = Lines
            .Where(line => line.SelectedIngredient is not null)
            .Select(line => line.SelectedIngredient!.Id)
            .ToHashSet();

        var ingredient = AvailableIngredients.FirstOrDefault(i => !usedIds.Contains(i.Id));
        if (ingredient is null)
        {
            ErrorMessage = "Все ингредиенты склада уже включены в рецепт. Добавьте новый ингредиент на склад.";
            return;
        }

        AddLineCore(ingredient, 0.1m);
        Recalculate();
    }

    private void RemoveLine(RecipeLineViewModel? line)
    {
        if (line is null)
        {
            return;
        }

        line.PropertyChanged -= Line_PropertyChanged;
        Lines.Remove(line);
        OnPropertyChanged(nameof(HasLines));
        OnPropertyChanged(nameof(HasNoLines));
        Recalculate();
    }

    private void Recalculate()
    {
        if (_isLoading)
        {
            return;
        }

        _ingredientCost = Lines.Sum(line => line.Sum);
        _extraCost = PackagingCost + LaborCost;
        _totalCost = _ingredientCost + _extraCost;
        _price = CostCalculator.GetUnitPrice(_totalCost, MarkupPercent);
        _profit = _price - _totalCost;
        _marginPercent = _price > 0m ? _profit / _price * 100m : 0m;
        _costPerKg = WeightGrams > 0m ? _totalCost / (WeightGrams / 1000m) : 0m;

        OnPropertyChanged(string.Empty);
    }

    public bool TrySave(out string error)
    {
        error = string.Empty;
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Name))
        {
            return Fail("Укажите название рецепта.", out error);
        }

        if (WeightGrams <= 0m)
        {
            return Fail("Укажите вес готового изделия в граммах.", out error);
        }

        if (Lines.Count == 0)
        {
            return Fail("Добавьте в рецепт хотя бы один ингредиент.", out error);
        }

        var ingredientIds = new HashSet<int>();
        var composition = new List<RecipeIngredient>();

        foreach (var line in Lines)
        {
            if (line.SelectedIngredient is null)
            {
                return Fail("В одной из строк состава не выбран ингредиент.", out error);
            }

            if (line.Quantity <= 0m)
            {
                return Fail($"Укажите количество больше нуля для ингредиента «{line.SelectedIngredient.Name}».", out error);
            }

            if (!ingredientIds.Add(line.SelectedIngredient.Id))
            {
                return Fail($"Ингредиент «{line.SelectedIngredient.Name}» указан в составе несколько раз.", out error);
            }

            composition.Add(new RecipeIngredient
            {
                IngredientId = line.SelectedIngredient.Id,
                Quantity = line.Quantity
            });
        }

        var recipe = _existing ?? new Recipe
        {
            Id = _data.NextRecipeId()
        };

        recipe.Name = Name.Trim();
        recipe.Category = Category.Trim();
        recipe.Description = Description.Trim();
        recipe.WeightGrams = WeightGrams;
        recipe.PackagingCost = PackagingCost;
        recipe.LaborCost = LaborCost;
        recipe.MarkupPercent = MarkupPercent;
        recipe.Ingredients = composition;

        if (_existing is null)
        {
            _data.Data.Recipes.Add(recipe);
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
