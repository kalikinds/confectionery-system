using System.Windows;
using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.ViewModels.Dialogs;

namespace ConfectionerySystem.Views.Dialogs;

public partial class RecipeEditorWindow : Window
{
    private readonly RecipeEditorViewModel _viewModel;

    public RecipeEditorWindow(RecipeEditorViewModel viewModel)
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
