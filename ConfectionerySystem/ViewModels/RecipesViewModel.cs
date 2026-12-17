using System.Collections.ObjectModel;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels;

public sealed class RecipesViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly IDialogService _dialogs;
    private readonly List<RecipeCardViewModel> _all = new();

    private string _searchText = string.Empty;
    private string _summaryText = string.Empty;

    public RecipesViewModel(DataService data, IDialogService dialogs)
    {
        _data = data;
        _dialogs = dialogs;

        AddRecipeCommand = new RelayCommand(AddRecipe);
        EditRecipeCommand = new RelayCommand<RecipeCardViewModel>(EditRecipe);
        DeleteRecipeCommand = new RelayCommand<RecipeCardViewModel>(DeleteRecipe);
        RefreshCommand = new RelayCommand(Refresh);

        _data.DataChanged += (_, _) => Refresh();
        Refresh();
    }

    public ObservableCollection<RecipeCardViewModel> Recipes { get; } = new();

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

    public bool HasRecipes => Recipes.Count > 0;
    public bool HasNoRecipes => !HasRecipes;

    public RelayCommand AddRecipeCommand { get; }
    public RelayCommand<RecipeCardViewModel> EditRecipeCommand { get; }
    public RelayCommand<RecipeCardViewModel> DeleteRecipeCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public void Refresh()
    {
        var map = _data.IngredientMap();
        _all.Clear();

        foreach (var recipe in _data.Data.Recipes)
        {
            _all.Add(new RecipeCardViewModel(recipe, map));
        }

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var search = SearchText.Trim();

        var filtered = _all
            .Where(row => search.Length == 0 || row.Matches(search))
            .OrderBy(row => row.Category)
            .ThenBy(row => row.Name)
            .ToList();

        Recipes.Clear();
        foreach (var row in filtered)
        {
            Recipes.Add(row);
        }

        SummaryText = $"{Recipes.Count} {TextHelpers.Plural(Recipes.Count, "рецепт", "рецепта", "рецептов")} в каталоге";

        OnPropertyChanged(nameof(HasRecipes));
        OnPropertyChanged(nameof(HasNoRecipes));
    }

    private void AddRecipe()
    {
        _dialogs.EditRecipe(null);
    }

    private void EditRecipe(RecipeCardViewModel? row)
    {
        if (row is not null)
        {
            _dialogs.EditRecipe(row.Recipe);
        }
    }

    private void DeleteRecipe(RecipeCardViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        if (!_dialogs.Confirm($"Удалить рецепт «{row.Name}»?", "Удаление рецепта"))
        {
            return;
        }

        if (!_data.TryDeleteRecipe(row.Recipe, out var error))
        {
            _dialogs.ShowError(error);
        }
    }
}

public sealed class RecipeCardViewModel
{
    public RecipeCardViewModel(Recipe recipe, IReadOnlyDictionary<int, Ingredient> ingredients)
    {
        Recipe = recipe;

        var ingredientCost = CostCalculator.GetIngredientCost(recipe, ingredients);
        var totalCost = CostCalculator.GetTotalCostPerCake(recipe, ingredients);
        var price = CostCalculator.GetUnitPrice(totalCost, recipe.MarkupPercent);
        var margin = price > 0m ? (price - totalCost) / price * 100m : 0m;

        IngredientCostText = TextHelpers.Money(ingredientCost);
        TotalCostText = TextHelpers.Money(totalCost);
        PriceText = TextHelpers.Money(price);
        MarginText = $"{margin:0.#} %";
        WeightText = TextHelpers.FormatWeight(recipe.WeightGrams);
        HasDescription = !string.IsNullOrWhiteSpace(recipe.Description);

        var names = recipe.Ingredients
            .Select(line => ingredients.TryGetValue(line.IngredientId, out var ingredient) ? ingredient.Name : null)
            .Where(name => name is not null)
            .Cast<string>()
            .ToList();

        var count = names.Count;
        var countText = $"{count} {TextHelpers.Plural(count, "ингредиент", "ингредиента", "ингредиентов")}";
        if (count == 0)
        {
            CompositionText = "Состав пока не заполнен";
        }
        else
        {
            var preview = string.Join(" · ", names.Take(4));
            CompositionText = count > 4 ? $"{preview} · ещё {count - 4}" : preview;
        }
    }

    public Recipe Recipe { get; }
    public string Name => Recipe.Name;
    public string Category => Recipe.Category;
    public string Description => Recipe.Description;
    public bool HasDescription { get; }
    public string WeightText { get; }
    public string IngredientCostText { get; }
    public string TotalCostText { get; }
    public string PriceText { get; }
    public string MarginText { get; }
    public string CompositionText { get; }

    public bool Matches(string search)
    {
        return Name.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Category.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Description.Contains(search, StringComparison.OrdinalIgnoreCase)
            || CompositionText.Contains(search, StringComparison.OrdinalIgnoreCase);
    }
}
