using ConfectionerySystem.Models;

namespace ConfectionerySystem.Services;

public interface IDialogService
{
    bool EditOrder(Order? order);
    bool EditClient(Client? client);
    bool EditIngredient(Ingredient? ingredient);
    bool AdjustStock(Ingredient ingredient);
    bool EditCourier(Courier? courier);
    bool EditRecipe(Recipe? recipe);

    bool Confirm(string message, string title = "Подтверждение");
    void ShowError(string message, string title = "Ошибка");
    void ShowInfo(string message, string title = "Готово");
}
