using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;

namespace BudgetApp.UI.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly IProjectRepository _projectRepo;
    private readonly ITransactionRepository _transactionRepo;
    private readonly ICategoryRepository _categoryRepo;
    private readonly IBudgetItemRepository _itemRepo;

    [ObservableProperty] private ObservableCollection<ProjectSummaryViewModel> _topProjects = [];
    [ObservableProperty] private ObservableCollection<ProjectSummaryViewModel> _monthlyProjects = [];
    [ObservableProperty] private bool _isLoading;

    public bool HasNoProjects => TopProjects.Count == 0 && MonthlyProjects.Count == 0 && !IsLoading;
    public bool HasTopProjects => TopProjects.Count > 0;
    public bool HasMonthlyProjects => MonthlyProjects.Count > 0;

    public DashboardViewModel(IProjectRepository projectRepo, ITransactionRepository transactionRepo,
        ICategoryRepository categoryRepo, IBudgetItemRepository itemRepo)
    {
        _projectRepo = projectRepo;
        _transactionRepo = transactionRepo;
        _categoryRepo = categoryRepo;
        _itemRepo = itemRepo;
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var all = await _projectRepo.GetAllAsync();
            var now = DateTime.Now;
            TopProjects.Clear();
            MonthlyProjects.Clear();

            var oneTimeSummaries = new List<ProjectSummaryViewModel>();

            foreach (var project in all.Where(p => !p.IsArchived))
            {
                var summary = new ProjectSummaryViewModel { Project = project };

                if (project.Type == ProjectType.Monthly)
                {
                    var categories = await _categoryRepo.GetByProjectAsync(project.Id, now.Month, now.Year);
                    var transactions = await _transactionRepo.GetByProjectAsync(project.Id, now.Month, now.Year);

                    summary.BudgetTotal = categories.Where(c => c.Kind == CategoryKind.Income).Sum(c => c.BudgetedAmount);
                    summary.AmountSpent = transactions.Where(t => t.Kind == CategoryKind.Expense).Sum(t => t.Amount);
                    summary.TotalPlanned = 0;
                    summary.PeriodLabel = now.ToString("MMMM yyyy", new System.Globalization.CultureInfo("sv-SE"));
                    MonthlyProjects.Add(summary);
                }
                else
                {
                    var items = await _itemRepo.GetByProjectAsync(project.Id);
                    summary.BudgetTotal = project.TotalCapAmount ?? 0;
                    summary.AmountSpent = items.Where(i => i.IsCompleted).Sum(i => i.ActualAmount ?? i.PlannedAmount);
                    summary.TotalPlanned = items.Where(i => !i.IsCompleted).Sum(i => i.PlannedAmount);
                    summary.PeriodLabel = project.StartDate?.ToString("yyyy") ?? "";
                    oneTimeSummaries.Add(summary);
                }
            }

            // Active projects first, fill remaining slots (up to 10) with completed
            var active = oneTimeSummaries.Where(s => !s.Project.IsCompleted).ToList();
            var completed = oneTimeSummaries.Where(s => s.Project.IsCompleted).ToList();
            var top = active.Take(10).ToList();
            if (top.Count < 10)
                top.AddRange(completed.Take(10 - top.Count));

            foreach (var s in top)
                TopProjects.Add(s);
        }
        finally
        {
            IsLoading = false;
            NotifyDerivedProps();
        }
    }

    partial void OnIsLoadingChanged(bool value) => NotifyDerivedProps();

    private void NotifyDerivedProps()
    {
        OnPropertyChanged(nameof(HasNoProjects));
        OnPropertyChanged(nameof(HasTopProjects));
        OnPropertyChanged(nameof(HasMonthlyProjects));
    }
}

public partial class ProjectSummaryViewModel : ObservableObject
{
    public BudgetProject Project { get; set; } = null!;
    public string PeriodLabel { get; set; } = "";

    [ObservableProperty] private decimal _budgetTotal;
    [ObservableProperty] private decimal _amountSpent;
    [ObservableProperty] private decimal _totalPlanned;

    public bool IsCompleted => Project?.IsCompleted ?? false;
    public decimal Remaining => BudgetTotal - AmountSpent;
    public bool IsOverBudget => AmountSpent > BudgetTotal && BudgetTotal > 0;
    public bool IsOverPlanned => BudgetTotal > 0 && AmountSpent + TotalPlanned > BudgetTotal;
    public double ProgressPercent => BudgetTotal > 0 ? Math.Min(1.0, (double)(AmountSpent / BudgetTotal)) : 0;
    public double TotalProgressPercent => BudgetTotal > 0 ? Math.Min(1.0, (double)((AmountSpent + TotalPlanned) / BudgetTotal)) : 0;
    public string TypeLabel => Project.Type == ProjectType.Monthly ? "Månadsbudget" : "Projektbudget";
}
