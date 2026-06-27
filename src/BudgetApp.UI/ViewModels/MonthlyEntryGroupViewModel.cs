using BudgetApp.UI.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Windows.Media;

namespace BudgetApp.UI.ViewModels;

public class MonthlyEntryGroupViewModel : ObservableObject
{
    public string CategoryName { get; init; } = "";
    public string CategoryColor { get; init; } = "";
    public string DisplayName => string.IsNullOrEmpty(CategoryName) ? "Okategoriserat" : CategoryName;
    public SolidColorBrush AccentBrush => ColorHelper.ToBrush(CategoryColor);
    public SolidColorBrush HeaderBrush => ColorHelper.ToHeaderBrush(CategoryColor);
    public ObservableCollection<MonthlyEntryRowViewModel> Items { get; } = [];
}
