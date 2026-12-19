using System.Windows;

namespace ConfectionerySystem;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Окно не должно выходить за рабочую область экрана на ноутбуках с небольшим разрешением.
        var workArea = SystemParameters.WorkArea;
        MaxWidth = workArea.Width;
        MaxHeight = workArea.Height;
        Width = Math.Min(Width, Math.Max(MinWidth, workArea.Width - 40));
        Height = Math.Min(Height, Math.Max(MinHeight, workArea.Height - 40));
    }
}
