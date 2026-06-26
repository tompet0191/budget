using BudgetApp.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BudgetApp.UI.ViewModels;

public partial class CategoryRowViewModel : ObservableObject
{
    public BudgetCategory Category { get; }

    [ObservableProperty] private decimal _actualAmount;

    public CategoryRowViewModel(BudgetCategory category)
    {
        Category = category;
    }

    public string Name => Category.Name;
    public decimal BudgetedAmount => Category.BudgetedAmount;
    public decimal Delta => Category.BudgetedAmount - ActualAmount;
    public bool IsOverBudget => ActualAmount > Category.BudgetedAmount;
    public double PercentUsed => Category.BudgetedAmount > 0
        ? Math.Min(1.0, (double)(ActualAmount / Category.BudgetedAmount))
        : 0;

    partial void OnActualAmountChanged(decimal value) => OnPropertyChanged(nameof(Delta));
}
