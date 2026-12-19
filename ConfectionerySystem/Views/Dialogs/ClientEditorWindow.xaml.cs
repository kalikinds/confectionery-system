using System.Windows;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.ViewModels.Dialogs;

namespace ConfectionerySystem.Views.Dialogs;

public partial class ClientEditorWindow : Window
{
    private readonly ClientEditorViewModel _viewModel;

    public ClientEditorWindow(ClientEditorViewModel viewModel)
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
