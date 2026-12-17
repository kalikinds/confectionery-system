using System.Collections.ObjectModel;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels;

public sealed class WarehouseViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly IDialogService _dialogs;
    private readonly List<IngredientRowViewModel> _all = new();

    private string _searchText = string.Empty;
    private bool _onlyLowStock;
    private int _totalPositions;
    private int _lowStockCount;
    private string _totalStockValueText = "0,00 ₽";
    private string _summaryText = string.Empty;

    public WarehouseViewModel(DataService data, IDialogService dialogs)
    {
        _data = data;
        _dialogs = dialogs;

        AddIngredientCommand = new RelayCommand(AddIngredient);
        EditIngredientCommand = new RelayCommand<IngredientRowViewModel>(EditIngredient);
        DeleteIngredientCommand = new RelayCommand<IngredientRowViewModel>(DeleteIngredient);
        AdjustStockCommand = new RelayCommand<IngredientRowViewModel>(AdjustStock);
        RefreshCommand = new RelayCommand(Refresh);

        _data.DataChanged += (_, _) => Refresh();
        Refresh();
    }

    public ObservableCollection<IngredientRowViewModel> Ingredients { get; } = new();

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

    public bool OnlyLowStock
    {
        get => _onlyLowStock;
        set
        {
            if (SetProperty(ref _onlyLowStock, value))
            {
                ApplyFilter();
            }
        }
    }

    public int TotalPositions { get => _totalPositions; private set => _totalPositions = value; }
    public int LowStockCount { get => _lowStockCount; private set => _lowStockCount = value; }
    public string TotalStockValueText { get => _totalStockValueText; private set => _totalStockValueText = value; }
    public string SummaryText { get => _summaryText; private set => _summaryText = value; }

    public bool HasIngredients => Ingredients.Count > 0;
    public bool HasNoIngredients => !HasIngredients;

    public RelayCommand AddIngredientCommand { get; }
    public RelayCommand<IngredientRowViewModel> EditIngredientCommand { get; }
    public RelayCommand<IngredientRowViewModel> DeleteIngredientCommand { get; }
    public RelayCommand<IngredientRowViewModel> AdjustStockCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public void Refresh()
    {
        _all.Clear();

        foreach (var ingredient in _data.Data.Ingredients.OrderBy(i => i.Name))
        {
            var usageCount = _data.Data.Recipes.Count(r => r.Ingredients.Any(line => line.IngredientId == ingredient.Id));
            _all.Add(new IngredientRowViewModel(ingredient, usageCount));
        }

        TotalPositions = _all.Count;
        LowStockCount = _all.Count(row => row.IsLowStock);
        TotalStockValueText = TextHelpers.Money(_all.Sum(row => row.StockValue));

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var search = SearchText.Trim();

        var filtered = _all
            .Where(row => !OnlyLowStock || row.IsLowStock)
            .Where(row => search.Length == 0 || row.Matches(search))
            .OrderBy(row => row.Name)
            .ToList();

        Ingredients.Clear();
        foreach (var row in filtered)
        {
            Ingredients.Add(row);
        }

        SummaryText = $"Показано {Ingredients.Count} из {_all.Count}";
        OnPropertyChanged(nameof(HasIngredients));
        OnPropertyChanged(nameof(HasNoIngredients));
    }

    private void AddIngredient()
    {
        _dialogs.EditIngredient(null);
    }

    private void EditIngredient(IngredientRowViewModel? row)
    {
        if (row is not null)
        {
            _dialogs.EditIngredient(row.Ingredient);
        }
    }

    private void DeleteIngredient(IngredientRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        if (!_dialogs.Confirm($"Удалить ингредиент «{row.Name}» со склада?", "Удаление ингредиента"))
        {
            return;
        }

        if (!_data.TryDeleteIngredient(row.Ingredient, out var error))
        {
            _dialogs.ShowError(error);
        }
    }

    private void AdjustStock(IngredientRowViewModel? row)
    {
        if (row is not null)
        {
            _dialogs.AdjustStock(row.Ingredient);
        }
    }
}

public sealed class IngredientRowViewModel
{
    public IngredientRowViewModel(Ingredient ingredient, int usageCount)
    {
        Ingredient = ingredient;

        StockState = ingredient.GetStockState();
        IsLowStock = StockState != StockState.Normal;
        IsOut = StockState == StockState.Out;

        PriceText = TextHelpers.Money(ingredient.PricePerUnit);
        StockText = TextHelpers.FormatQuantity(ingredient.StockQuantity, ingredient.Unit);
        MinStockText = $"минимум {TextHelpers.FormatQuantity(ingredient.MinStock, ingredient.Unit)}";
        StockValue = ingredient.StockQuantity * ingredient.PricePerUnit;
        StockValueText = TextHelpers.Money(StockValue);
        Supplier = string.IsNullOrWhiteSpace(ingredient.Supplier) ? "Поставщик не указан" : ingredient.Supplier;

        UsageText = usageCount == 0
            ? "—"
            : $"{usageCount} {TextHelpers.Plural(usageCount, "рецепт", "рецепта", "рецептов")}";

        StateText = StockState switch
        {
            StockState.Out => "Нет в наличии",
            StockState.Low => "Заканчивается",
            _ => "В норме"
        };
    }

    public Ingredient Ingredient { get; }
    public string Name => Ingredient.Name;
    public string Unit => Ingredient.Unit;
    public string Supplier { get; }
    public string PriceText { get; }
    public string StockText { get; }
    public string MinStockText { get; }
    public decimal StockValue { get; }
    public string StockValueText { get; }
    public string UsageText { get; }
    public StockState StockState { get; }
    public string StateText { get; }
    public bool IsLowStock { get; }
    public bool IsOut { get; }

    public bool Matches(string search)
    {
        return Name.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Supplier.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Unit.Contains(search, StringComparison.OrdinalIgnoreCase);
    }
}
