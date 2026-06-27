using BudgetApp.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MaterialDesignThemes.Wpf;

namespace BudgetApp.UI.Dialogs;

public partial class NewProjectDialogViewModel : ObservableObject
{
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(CreateCommand))] private string _projectName = "";
    [ObservableProperty] private string _capText = "";

    public bool CanCreate => !string.IsNullOrWhiteSpace(ProjectName);

    [RelayCommand(CanExecute = nameof(CanCreate))]
    private void Create()
    {
        decimal? cap = null;
        if (decimal.TryParse(CapText.Replace(" ", "").Replace(",", "."),
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var parsed))
        {
            cap = parsed;
        }

        var result = new BudgetProject
        {
            Name = ProjectName.Trim(),
            Type = ProjectType.OneTime,
            TotalCapAmount = cap,
            InitialCapAmount = cap,
            StartDate = DateTime.Today,
        };

        DialogHost.CloseDialogCommand.Execute(result, null);
    }
}
