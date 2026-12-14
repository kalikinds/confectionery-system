using System.Windows;

namespace ConfectionerySystem.Infrastructure;

public static class WindowHelpers
{
    /// <summary>Ограничивает размер диалогового окна рабочей областью экрана.</summary>
    public static void FitToWorkArea(Window window, double margin = 24)
    {
        var area = SystemParameters.WorkArea;
        window.MaxWidth = area.Width;
        window.MaxHeight = area.Height;

        if (window.Width > area.Width - margin)
        {
            window.Width = Math.Max(window.MinWidth, area.Width - margin);
        }

        if (window.Height > area.Height - margin)
        {
            window.Height = Math.Max(window.MinHeight, area.Height - margin);
        }
    }
}
