using System.Globalization;

namespace ConfectionerySystem.Infrastructure;

public static class TextHelpers
{
    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

    public static string Plural(int number, string one, string few, string many)
    {
        var n = Math.Abs(number);
        var mod100 = n % 100;
        var mod10 = mod100 % 10;

        if (mod100 is >= 11 and <= 14)
        {
            return many;
        }

        return mod10 switch
        {
            1 => one,
            >= 2 and <= 4 => few,
            _ => many
        };
    }

    public static string OrdersCount(int number) => $"{number} {Plural(number, "заказ", "заказа", "заказов")}";

    public static string PositionsCount(int number) => $"{number} {Plural(number, "позиция", "позиции", "позиций")}";

    public static string ClientsCount(int number) => $"{number} {Plural(number, "клиент", "клиента", "клиентов")}";

    public static string CakesCount(int number) => $"{number} {Plural(number, "изделие", "изделия", "изделий")}";

    public static string ProductsGenitive(int number) => $"{number} {Plural(number, "изделия", "изделий", "изделий")}";

    public static string ShortName(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return "—";
        }

        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 1)
        {
            return parts[0];
        }

        return $"{parts[0]} {char.ToUpper(parts[1][0], RuCulture)}.";
    }

    public static string Capitalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return char.ToUpper(text[0], RuCulture) + text[1..];
    }

    public static string Initials(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return "?";
        }

        var parts = fullName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length == 1)
        {
            return parts[0][..Math.Min(2, parts[0].Length)].ToUpper(RuCulture);
        }

        return $"{char.ToUpper(parts[0][0], RuCulture)}{char.ToUpper(parts[1][0], RuCulture)}";
    }

    public static string FormatDue(DateTime due)
    {
        var today = DateTime.Today;
        var date = due.Date;

        string day;
        if (date == today)
        {
            day = "Сегодня";
        }
        else if (date == today.AddDays(1))
        {
            day = "Завтра";
        }
        else if (date == today.AddDays(-1))
        {
            day = "Вчера";
        }
        else
        {
            day = due.ToString("d MMM", RuCulture);
        }

        return $"{day}, {due:HH:mm}";
    }

    public static string FormatDate(DateTime date) => date.ToString("dd.MM.yyyy", RuCulture);

    public static string FormatDateTime(DateTime date) => date.ToString("dd.MM.yyyy HH:mm", RuCulture);

    public static string FormatWeight(decimal grams)
    {
        if (grams >= 1000m)
        {
            return $"{grams / 1000m:0.##} кг";
        }

        return $"{grams:0.#} г";
    }

    public static string FormatQuantity(decimal value, string unit) => $"{value:0.###} {unit}";

    public static string Money(decimal value) => $"{value:N2} ₽";

    public static string MoneyShort(decimal value) => $"{value:N0} ₽";
}
