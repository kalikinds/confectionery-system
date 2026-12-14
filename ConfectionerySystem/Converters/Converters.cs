using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using ConfectionerySystem.Models;

namespace ConfectionerySystem.Converters;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var flag = value is bool b && b;
        if (Invert)
        {
            flag = !flag;
        }

        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}

public sealed class StringNotEmptyToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var hasText = value is string text && !string.IsNullOrWhiteSpace(text);
        if (Invert)
        {
            hasText = !hasText;
        }

        return hasText ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}

public abstract class EnumBrushConverter<TEnum> : IValueConverter where TEnum : struct, Enum
{
    private readonly Dictionary<TEnum, SolidColorBrush> _brushes;

    protected EnumBrushConverter(Dictionary<TEnum, string> palette)
    {
        _brushes = palette.ToDictionary(pair => pair.Key, pair => CreateBrush(pair.Value));
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is TEnum key && _brushes.TryGetValue(key, out var brush))
        {
            return brush;
        }

        return _brushes.Values.FirstOrDefault() ?? Brushes.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;

    private static SolidColorBrush CreateBrush(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}

public sealed class StatusToBrushConverter : EnumBrushConverter<OrderStatus>
{
    public StatusToBrushConverter() : base(new Dictionary<OrderStatus, string>
    {
        [OrderStatus.Accepted] = "#4F7EA8",
        [OrderStatus.Baking] = "#C9832B",
        [OrderStatus.Decorating] = "#A45A9C",
        [OrderStatus.Ready] = "#4E8C6A",
        [OrderStatus.Delivered] = "#6F6A66",
        [OrderStatus.Cancelled] = "#C34B4B"
    })
    {
    }
}

public sealed class StatusToLightBrushConverter : EnumBrushConverter<OrderStatus>
{
    public StatusToLightBrushConverter() : base(new Dictionary<OrderStatus, string>
    {
        [OrderStatus.Accepted] = "#E7F0F8",
        [OrderStatus.Baking] = "#FCF0DF",
        [OrderStatus.Decorating] = "#F4E8F3",
        [OrderStatus.Ready] = "#E6F2EA",
        [OrderStatus.Delivered] = "#EEECE9",
        [OrderStatus.Cancelled] = "#FBE7E7"
    })
    {
    }
}

public sealed class StockStateToBrushConverter : EnumBrushConverter<StockState>
{
    public StockStateToBrushConverter() : base(new Dictionary<StockState, string>
    {
        [StockState.Normal] = "#4E8C6A",
        [StockState.Low] = "#C9832B",
        [StockState.Out] = "#C34B4B"
    })
    {
    }
}

public sealed class StockStateToLightBrushConverter : EnumBrushConverter<StockState>
{
    public StockStateToLightBrushConverter() : base(new Dictionary<StockState, string>
    {
        [StockState.Normal] = "#E6F2EA",
        [StockState.Low] = "#FCF0DF",
        [StockState.Out] = "#FBE7E7"
    })
    {
    }
}
