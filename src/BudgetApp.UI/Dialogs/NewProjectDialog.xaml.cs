using System.Windows.Controls;

namespace BudgetApp.UI.Dialogs;

public partial class NewProjectDialog : UserControl
{
    public NewProjectDialog()
    {
        InitializeComponent();
        DataContext = new NewProjectDialogViewModel();
        Loaded += (_, _) => NameBox.Focus();
    }

    public NewProjectDialogViewModel ViewModel => (NewProjectDialogViewModel)DataContext;
}
