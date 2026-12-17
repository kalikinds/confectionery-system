using System.Collections.ObjectModel;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels;

public sealed class CostCalculatorViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly IDialogService _dialogs;

    private bool _isLoading;
    private bool _suppressReload;

    private Recipe? _selectedRecipe;
    private int _cakeCount = 1;
    private decimal _packagingCost;
    private decimal _laborCost;
    private decimal _markupPercent;

    private decimal _ingredientCost;
    private decimal _extraCost;
    private decimal _totalCost;
    private decimal _unitCost;
    private decimal _unitPrice;
    private decimal _price;
    private decimal _profit;
    private decimal _marginPercent;
    private decimal _costPerKg;
    private decimal _pricePerKg;
    private int _maxCakes;
    private bool _hasShortages;
    private string _shortageText = string.Empty;
    private string _recipeMetaText = string.Empty;

    public CostCalculatorViewModel(DataService data, IDialogService dialogs)
    {
        _data = data;
        _dialogs = dialogs;

        IncreaseCountCommand = new RelayCommand(() => CakeCount = Math.Min(1000, CakeCount + 1));
        DecreaseCountCommand = new RelayCommand(() => CakeCount = Math.Max(1, CakeCount - 1));
        SaveToRecipeCommand = new RelayCommand(SaveToRecipe, () => _selectedRecipe is not null);
        RefreshCommand = new RelayCommand(ReloadFromData);

        _data.DataChanged += OnDataChanged;

        _isLoading = true;
        ReloadRecipes(selectId: null, loadSettings: true);
        _isLoading = false;
        Recalculate();
    }

    public ObservableCollection<Recipe> Recipes { get; } = new();
    public ObservableCollection<CostLineViewModel> Lines { get; } = new();

    public Recipe? SelectedRecipe
    {
        get => _selectedRecipe;
        set
        {
            if (SetProperty(ref _selectedRecipe, value))
            {
                LoadFromRecipe();
                SaveToRecipeCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public int CakeCount
    {
        get => _cakeCount;
        set
        {
            var clamped = Math.Clamp(value, 1, 1000);
            if (clamped != value)
            {
                OnPropertyChanged(nameof(CakeCount));
            }

            if (SetProperty(ref _cakeCount, clamped))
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
    public decimal UnitCost => _unitCost;
    public decimal UnitPrice => _unitPrice;
    public decimal Price => _price;
    public decimal Profit => _profit;
    public decimal MarginPercent => _marginPercent;
    public decimal CostPerKg => _costPerKg;
    public decimal PricePerKg => _pricePerKg;
    public int MaxCakes => _maxCakes;
    public bool HasShortages => _hasShortages;
    public string ShortageText => _shortageText;
    public string RecipeMetaText => _recipeMetaText;

    public bool HasRecipe => _selectedRecipe is not null;
    public bool HasNoRecipe => !HasRecipe;

    public string IngredientCostText => TextHelpers.Money(IngredientCost);
    public string ExtraCostText => TextHelpers.Money(ExtraCost);
    public string TotalCostText => TextHelpers.Money(TotalCost);
    public string UnitCostText => TextHelpers.Money(UnitCost);
    public string UnitPriceText => TextHelpers.Money(UnitPrice);
    public string PriceText => TextHelpers.Money(Price);
    public string ProfitText => TextHelpers.Money(Profit);
    public string MarginText => $"{MarginPercent:0.#} %";
    public string CostPerKgText => TextHelpers.Money(CostPerKg);
    public string PricePerKgText => TextHelpers.Money(PricePerKg);
    public string MaxCakesText => MaxCakes <= 0
        ? "Недостаточно ингредиентов"
        : TextHelpers.CakesCount(MaxCakes);
    public string PriceTitle => CakeCount == 1 ? "Цена изделия" : $"Цена за {TextHelpers.CakesCount(CakeCount)}";
    public string CostTitle => CakeCount == 1 ? "Себестоимость изделия" : $"Себестоимость партии ({CakeCount} шт.)";

    public RelayCommand IncreaseCountCommand { get; }
    public RelayCommand DecreaseCountCommand { get; }
    public RelayCommand SaveToRecipeCommand { get; }
    public RelayCommand RefreshCommand { get; }

    private void ReloadFromData()
    {
        ReloadRecipes(_selectedRecipe?.Id, loadSettings: _selectedRecipe is null);
    }

    private void ReloadRecipes(int? selectId, bool loadSettings)
    {
        var recipes = _data.Data.Recipes.OrderBy(r => r.Name).ToList();
        Recipes.Clear();
        foreach (var recipe in recipes)
        {
            Recipes.Add(recipe);
        }

        var match = recipes.FirstOrDefault(r => r.Id == selectId) ?? recipes.FirstOrDefault();
        _selectedRecipe = match;
        OnPropertyChanged(nameof(SelectedRecipe));
        SaveToRecipeCommand.RaiseCanExecuteChanged();

        if (loadSettings)
        {
            LoadFromRecipe();
        }
        else
        {
            Recalculate();
        }
    }

    private void LoadFromRecipe()
    {
        _isLoading = true;

        if (_selectedRecipe is null)
        {
            _packagingCost = 0m;
            _laborCost = 0m;
            _markupPercent = 0m;
        }
        else
        {
            _packagingCost = _selectedRecipe.PackagingCost;
            _laborCost = _selectedRecipe.LaborCost;
            _markupPercent = _selectedRecipe.MarkupPercent;
        }

        _isLoading = false;

        OnPropertyChanged(nameof(PackagingCost));
        OnPropertyChanged(nameof(LaborCost));
        OnPropertyChanged(nameof(MarkupPercent));
        Recalculate();
    }

    private void Recalculate()
    {
        if (_isLoading)
        {
            return;
        }

        var recipe = _selectedRecipe;
        if (recipe is null)
        {
            _ingredientCost = 0m;
            _extraCost = 0m;
            _totalCost = 0m;
            _unitCost = 0m;
            _unitPrice = 0m;
            _price = 0m;
            _profit = 0m;
            _marginPercent = 0m;
            _costPerKg = 0m;
            _pricePerKg = 0m;
            _maxCakes = 0;
            _hasShortages = false;
            _shortageText = string.Empty;
            _recipeMetaText = string.Empty;
            Lines.Clear();
            OnPropertyChanged(string.Empty);
            return;
        }

        var map = _data.IngredientMap();
        var count = Math.Max(1, _cakeCount);

        var ingredientPerCake = CostCalculator.GetIngredientCost(recipe, map);
        var ingredientTotal = ingredientPerCake * count;
        var extraTotal = (_packagingCost + _laborCost) * count;
        var totalCost = ingredientTotal + extraTotal;
        var unitCost = ingredientPerCake + _packagingCost + _laborCost;
        var unitPrice = CostCalculator.GetUnitPrice(unitCost, _markupPercent);
        var price = unitPrice * count;
        var profit = price - totalCost;
        var margin = price > 0m ? profit / price * 100m : 0m;

        var weightKg = recipe.WeightGrams / 1000m;
        var totalWeightKg = weightKg * count;

        _ingredientCost = ingredientTotal;
        _extraCost = extraTotal;
        _totalCost = totalCost;
        _unitCost = unitCost;
        _unitPrice = unitPrice;
        _price = price;
        _profit = profit;
        _marginPercent = margin;
        _costPerKg = totalWeightKg > 0m ? totalCost / totalWeightKg : 0m;
        _pricePerKg = totalWeightKg > 0m ? price / totalWeightKg : 0m;

        var shortages = _data.GetShortages(recipe, count);
        _hasShortages = shortages.Count > 0;
        _shortageText = _hasShortages ? CostCalculator.BuildShortageMessage(shortages) : string.Empty;
        _maxCakes = CostCalculator.GetMaxCakesFromStock(recipe, map);

        var ingredientCount = recipe.Ingredients.Count;
        _recipeMetaText = $"{recipe.Category} · {TextHelpers.FormatWeight(recipe.WeightGrams)} · {ingredientCount} {TextHelpers.Plural(ingredientCount, "ингредиент", "ингредиента", "ингредиентов")}";

        Lines.Clear();
        foreach (var line in recipe.Ingredients)
        {
            if (!map.TryGetValue(line.IngredientId, out var ingredient))
            {
                continue;
            }

            var totalQuantity = line.Quantity * count;
            var sum = totalQuantity * ingredient.PricePerUnit;
            var share = ingredientTotal > 0m ? sum / ingredientTotal * 100m : 0m;

            Lines.Add(new CostLineViewModel
            {
                Name = ingredient.Name,
                Unit = ingredient.Unit,
                QuantityPerCake = line.Quantity,
                TotalQuantity = totalQuantity,
                PricePerUnit = ingredient.PricePerUnit,
                Sum = sum,
                SharePercent = Math.Clamp(share, 0m, 100m),
                IsEnough = ingredient.StockQuantity >= totalQuantity,
                StockAvailable = ingredient.StockQuantity
            });
        }

        OnPropertyChanged(string.Empty);
    }

    private void OnDataChanged(object? sender, EventArgs e)
    {
        if (_suppressReload)
        {
            return;
        }

        var selectedId = _selectedRecipe?.Id;
        var recipes = _data.Data.Recipes.OrderBy(r => r.Name).ToList();
        Recipes.Clear();
        foreach (var recipe in recipes)
        {
            Recipes.Add(recipe);
        }

        var match = recipes.FirstOrDefault(r => r.Id == selectedId);
        if (match is null)
        {
            _selectedRecipe = recipes.FirstOrDefault();
            OnPropertyChanged(nameof(SelectedRecipe));
            LoadFromRecipe();
        }
        else
        {
            _selectedRecipe = match;
            OnPropertyChanged(nameof(SelectedRecipe));
            Recalculate();
        }

        SaveToRecipeCommand.RaiseCanExecuteChanged();
    }

    private void SaveToRecipe()
    {
        if (_selectedRecipe is null)
        {
            return;
        }

        _suppressReload = true;
        try
        {
            _selectedRecipe.PackagingCost = _packagingCost;
            _selectedRecipe.LaborCost = _laborCost;
            _selectedRecipe.MarkupPercent = _markupPercent;
            _data.Save();
        }
        finally
        {
            _suppressReload = false;
        }

        _dialogs.ShowInfo($"Параметры расчёта сохранены в рецепт «{_selectedRecipe.Name}».");
    }
}

public sealed class CostLineViewModel
{
    public string Name { get; init; } = string.Empty;
    public string Unit { get; init; } = string.Empty;
    public decimal QuantityPerCake { get; init; }
    public decimal TotalQuantity { get; init; }
    public decimal PricePerUnit { get; init; }
    public decimal Sum { get; init; }
    public decimal SharePercent { get; init; }
    public bool IsEnough { get; init; }
    public decimal StockAvailable { get; init; }

    public string QuantityText => $"{TotalQuantity:0.###} {Unit}";
    public string PerCakeText => $"на 1 шт.: {QuantityPerCake:0.###} {Unit}";
    public string PriceText => TextHelpers.Money(PricePerUnit);
    public string SumText => TextHelpers.Money(Sum);
    public string ShareText => $"{SharePercent:0.#} %";
    public string StockStateText => IsEnough ? "хватает" : "не хватает";
    public string StockTooltip => $"На складе: {StockAvailable:0.###} {Unit}";
}
