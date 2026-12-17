using ConfectionerySystem.Infrastructure;

namespace ConfectionerySystem.ViewModels;

public sealed class NavigationItem : ObservableObject
{
    public string Key { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;
    public string Icon { get; init; } = string.Empty;
    public ObservableObject ViewModel { get; init; } = null!;
}
