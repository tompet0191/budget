using System.Windows.Controls;

namespace BudgetApp.UI.Dialogs;

public partial class ConfirmDeleteDialog : UserControl
{
    public ConfirmDeleteDialog(string projectName)
    {
        InitializeComponent();
        MessageText.Text = $"Är du säker på att du vill ta bort \"{projectName}\"? Detta kan inte ångras.";
    }
}
