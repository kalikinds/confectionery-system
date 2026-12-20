using System.Windows;
using ConfectionerySystem.Models;
using ConfectionerySystem.ViewModels.Dialogs;
using ConfectionerySystem.Views.Dialogs;

namespace ConfectionerySystem.Services;

public sealed class DialogService : IDialogService
{
    private readonly DataService _data;

    public DialogService(DataService data)
    {
        _data = data;
    }

    private static Window? Owner => Application.Current?.MainWindow;

    public bool EditOrder(Order? order)
    {
        if (order is null && (_data.Data.Clients.Count == 0 || _data.Data.Recipes.Count == 0))
        {
            ShowError("Сначала добавьте хотя бы одного клиента и один рецепт.");
            return false;
        }

        var viewModel = new OrderEditorViewModel(_data, order);
        return ShowDialog(new OrderEditorWindow(viewModel));
    }

    public bool EditClient(Client? client)
    {
        var viewModel = new ClientEditorViewModel(_data, client);
        return ShowDialog(new ClientEditorWindow(viewModel));
    }

    public bool EditIngredient(Ingredient? ingredient)
    {
        var viewModel = new IngredientEditorViewModel(_data, ingredient);
        return ShowDialog(new IngredientEditorWindow(viewModel));
    }

    public bool AdjustStock(Ingredient ingredient)
    {
        var viewModel = new StockAdjustViewModel(_data, ingredient);
        return ShowDialog(new StockAdjustWindow(viewModel));
    }

    public bool EditCourier(Courier? courier)
    {
        var viewModel = new CourierEditorViewModel(_data, courier);
        return ShowDialog(new CourierEditorWindow(viewModel));
    }

    public bool EditRecipe(Recipe? recipe)
    {
        if (recipe is null && _data.Data.Ingredients.Count == 0)
        {
            ShowError("Сначала добавьте хотя бы один ингредиент на склад — из них формируется состав рецепта.");
            return false;
        }

        var viewModel = new RecipeEditorViewModel(_data, recipe);
        return ShowDialog(new RecipeEditorWindow(viewModel));
    }

    public bool Confirm(string message, string title = "Подтверждение")
    {
        var result = Owner is not null
            ? MessageBox.Show(Owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question)
            : MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);

        return result == MessageBoxResult.Yes;
    }

    public void ShowError(string message, string title = "Ошибка")
    {
        if (Owner is not null)
        {
            MessageBox.Show(Owner, message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        else
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public void ShowInfo(string message, string title = "Готово")
    {
        if (Owner is not null)
        {
            MessageBox.Show(Owner, message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private static bool ShowDialog(Window window)
    {
        if (Owner is not null && Owner.IsLoaded)
        {
            window.Owner = Owner;
        }

        return window.ShowDialog() == true;
    }
}
