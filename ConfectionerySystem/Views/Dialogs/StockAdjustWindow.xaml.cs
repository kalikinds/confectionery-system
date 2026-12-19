using System.Windows;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.ViewModels.Dialogs;

namespace ConfectionerySystem.Views.Dialogs;

public partial class StockAdjustWindow : Window
{
    private readonly StockAdjustViewModel _viewModel;

    public StockAdjustWindow(StockAdjustViewModel viewModel)
    {
        InitializeComponent();
        WindowHelpers.FitToWorkArea(this);
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.TrySave(out _))
        {
            DialogResult = true;
        }
    }
}
