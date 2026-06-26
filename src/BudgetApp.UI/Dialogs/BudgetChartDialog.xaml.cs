using System.Windows.Controls;

namespace BudgetApp.UI.Dialogs;

public partial class BudgetChartDialog : UserControl
{
    public BudgetChartDialog(BudgetChartDialogViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }
}
