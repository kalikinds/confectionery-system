using System.Windows.Controls;
using System.Windows.Input;
using ConfectionerySystem.ViewModels;

namespace ConfectionerySystem.Views;

public partial class OrdersView : UserControl
{
    public OrdersView()
    {
        InitializeComponent();
    }

    private void OrdersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is OrdersViewModel vm && OrdersGrid.SelectedItem is OrderRowViewModel row)
        {
            vm.EditOrderCommand.Execute(row);
        }
    }
}
