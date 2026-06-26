using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;

namespace BudgetApp.UI.ViewModels;

public partial class MonthlyBudgetViewModel : ObservableObject
{
    private readonly ICategoryRepository _categoryRepo;
    private readonly ITransactionRepository _transactionRepo;
    private CancellationTokenSource _cts = new();

    [ObservableProperty] private BudgetProject _project = null!;
    [ObservableProperty] private int _selectedMonth = DateTime.Now.Month;
    [ObservableProperty] private int _selectedYear = DateTime.Now.Year;
    [ObservableProperty] private ObservableCollection<CategoryRowViewModel> _incomeRows = [];
    [ObservableProperty] private ObservableCollection<CategoryRowViewModel> _expenseRows = [];
    [ObservableProperty] private bool _isLoading;

    private static readonly CultureInfo Swedish = new("sv-SE");

    public MonthlyBudgetViewModel(ICategoryRepository categoryRepo, ITransactionRepository transactionRepo)
    {
        _categoryRepo = categoryRepo;
        _transactionRepo = transactionRepo;
    }

    public void SetProject(BudgetProject project)
    {
        Project = project;
        SelectedMonth = DateTime.Now.Month;
        SelectedYear = DateTime.Now.Year;
    }

    public string MonthLabel => new DateTime(SelectedYear, SelectedMonth, 1)
        .ToString("MMMM yyyy", Swedish);

    public decimal TotalIncomeBudget => IncomeRows.Sum(r => r.BudgetedAmount);
    public decimal TotalIncomeActual => IncomeRows.Sum(r => r.ActualAmount);
    public decimal TotalExpenseBudget => ExpenseRows.Sum(r => r.BudgetedAmount);
    public decimal TotalExpenseActual => ExpenseRows.Sum(r => r.ActualAmount);
    public decimal TotalIncomeDelta => TotalIncomeBudget - TotalIncomeActual;
    public decimal TotalExpenseDelta => TotalExpenseBudget - TotalExpenseActual;

    public async Task LoadAsync()
    {
        _cts.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        IsLoading = true;
        try
        {
            var categories = await _categoryRepo.GetByProjectAsync(Project.Id, SelectedMonth, SelectedYear);
            var transactions = await _transactionRepo.GetByProjectAsync(Project.Id, SelectedMonth, SelectedYear);

            if (token.IsCancellationRequested) return;

            var actuals = transactions
                .Where(t => t.CategoryId.HasValue)
                .GroupBy(t => t.CategoryId!.Value)
                .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));

            IncomeRows.Clear();
            ExpenseRows.Clear();

            foreach (var cat in categories)
            {
                var row = new CategoryRowViewModel(cat)
                {
                    ActualAmount = actuals.GetValueOrDefault(cat.Id, 0m)
                };

                if (cat.Kind == CategoryKind.Income) IncomeRows.Add(row);
                else ExpenseRows.Add(row);
            }

            RefreshTotals();
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private async Task PreviousMonth()
    {
        var d = new DateTime(SelectedYear, SelectedMonth, 1).AddMonths(-1);
        SelectedYear = d.Year;
        SelectedMonth = d.Month;
        OnPropertyChanged(nameof(MonthLabel));
        await LoadAsync();
    }

    [RelayCommand]
    private async Task NextMonth()
    {
        var d = new DateTime(SelectedYear, SelectedMonth, 1).AddMonths(1);
        SelectedYear = d.Year;
        SelectedMonth = d.Month;
        OnPropertyChanged(nameof(MonthLabel));
        await LoadAsync();
    }

    private void RefreshTotals()
    {
        OnPropertyChanged(nameof(TotalIncomeBudget));
        OnPropertyChanged(nameof(TotalIncomeActual));
        OnPropertyChanged(nameof(TotalExpenseBudget));
        OnPropertyChanged(nameof(TotalExpenseActual));
        OnPropertyChanged(nameof(TotalIncomeDelta));
        OnPropertyChanged(nameof(TotalExpenseDelta));
    }
}
