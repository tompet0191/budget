using BudgetApp.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MaterialDesignThemes.Wpf;

namespace BudgetApp.UI.Dialogs;

public partial class NewProjectDialogViewModel : ObservableObject
{
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(CreateCommand))] private string _projectName = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsOneTime))] private int _selectedTypeIndex = 1;
    [ObservableProperty] private string _capText = "";

    public bool IsOneTime => SelectedTypeIndex == 1;
    public bool CanCreate => !string.IsNullOrWhiteSpace(ProjectName);

    public BudgetProject? Result { get; private set; }

    [RelayCommand(CanExecute = nameof(CanCreate))]
    private void Create()
    {
        decimal? cap = null;
        if (IsOneTime && decimal.TryParse(CapText.Replace(" ", "").Replace(",", "."),
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var parsed))
        {
            cap = parsed;
        }

        Result = new BudgetProject
        {
            Name = ProjectName.Trim(),
            Type = IsOneTime ? ProjectType.OneTime : ProjectType.Monthly,
            TotalCapAmount = cap,
            InitialCapAmount = cap,
            StartDate = IsOneTime ? DateTime.Today : null
        };

        DialogHost.CloseDialogCommand.Execute(Result, null);
    }
}
