using BudgetApp.UI.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows.Media;

namespace BudgetApp.UI.ViewModels;

public partial class MonthlyExpenseGroupViewModel : ObservableObject
{
    public string CategoryName { get; init; } = "";
    public string CategoryColor { get; init; } = "";
    public string DisplayName => string.IsNullOrEmpty(CategoryName) ? "Okategoriserat" : CategoryName;

    public SolidColorBrush AccentBrush => ColorHelper.ToBrush(CategoryColor);
    public SolidColorBrush HeaderBrush => ColorHelper.ToHeaderBrush(CategoryColor);

    public ObservableCollection<MonthlyRowViewModel> Items { get; } = [];
    public ObservableCollection<MonthlyEntryRowViewModel> OneTimeItems { get; } = [];

    [ObservableProperty] private bool _isExpanded = true;

    [RelayCommand]
    private void ToggleExpanded() => IsExpanded = !IsExpanded;

    public decimal TotalBudgeted => Items.Sum(r => r.EffectiveBudgeted)
                                  + OneTimeItems.Sum(e => e.Entry.Amount);
    public decimal Total => Items.Sum(r => r.EffectiveActual ?? r.EffectiveBudgeted)
                           + OneTimeItems.Sum(e => e.Entry.ActualAmount ?? e.Entry.Amount);
    public void RefreshTotal()
    {
        OnPropertyChanged(nameof(TotalBudgeted));
        OnPropertyChanged(nameof(Total));
    }
}
