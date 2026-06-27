using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Globalization;

namespace BudgetApp.UI.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly IProjectRepository _projectRepo;
    private readonly IBudgetItemRepository _itemRepo;
    private readonly IRecurringItemRepository _recurringRepo;
    private readonly IMonthlyActualRepository _actualsRepo;
    private readonly IMonthlyEntryRepository _entryRepo;
    private static readonly CultureInfo Swedish = new("sv-SE");

    [ObservableProperty] private ObservableCollection<ProjectSummaryViewModel> _topProjects = [];
    [ObservableProperty] private bool _isLoading;

    // Current month summary
    [ObservableProperty] private decimal _currentMonthIncome;
    [ObservableProperty] private decimal _currentMonthExpenses;
    [ObservableProperty] private decimal _currentMonthBalance;
    [ObservableProperty] private bool _hasMonthlyData;

    public string CurrentMonthLabel =>
        new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).ToString("MMMM yyyy", Swedish);

    public bool HasNoProjects => TopProjects.Count == 0 && !HasMonthlyData && !IsLoading;
    public bool HasTopProjects => TopProjects.Count > 0;
    public bool IsBalancePositive => CurrentMonthBalance >= 0;

    public DashboardViewModel(IProjectRepository projectRepo, IBudgetItemRepository itemRepo,
        IRecurringItemRepository recurringRepo, IMonthlyActualRepository actualsRepo,
        IMonthlyEntryRepository entryRepo)
    {
        _projectRepo = projectRepo;
        _itemRepo = itemRepo;
        _recurringRepo = recurringRepo;
        _actualsRepo = actualsRepo;
        _entryRepo = entryRepo;
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var now = DateTime.Now;
            TopProjects.Clear();

            // ── One-time projects ────────────────────────────────────
            var all = await _projectRepo.GetAllAsync();
            var oneTimeSummaries = new List<ProjectSummaryViewModel>();

            foreach (var project in all.Where(p => !p.IsArchived && p.Type == ProjectType.OneTime))
            {
                var items = await _itemRepo.GetByProjectAsync(project.Id);
                var summary = new ProjectSummaryViewModel
                {
                    Project = project,
                    BudgetTotal = project.TotalCapAmount ?? 0,
                    AmountSpent = items.Where(i => i.IsCompleted).Sum(i => i.ActualAmount ?? i.PlannedAmount),
                    TotalPlanned = items.Where(i => !i.IsCompleted).Sum(i => i.PlannedAmount),
                    PeriodLabel = project.StartDate?.ToString("yyyy") ?? "",
                };
                oneTimeSummaries.Add(summary);
            }

            var active = oneTimeSummaries.Where(s => !s.Project.IsCompleted).ToList();
            var completed = oneTimeSummaries.Where(s => s.Project.IsCompleted).ToList();
            var top = active.Take(10).ToList();
            if (top.Count < 10)
                top.AddRange(completed.Take(10 - top.Count));

            foreach (var s in top)
                TopProjects.Add(s);

            // ── Current month summary from recurring tables ──────────
            var allRecurring = await _recurringRepo.GetAllAsync();
            var actuals = await _actualsRepo.GetByMonthAsync(now.Year, now.Month);
            var entries = await _entryRepo.GetByMonthAsync(now.Year, now.Month);

            var actualsMap = actuals.ToDictionary(a => a.RecurringItemId, a => a.Amount);

            var monthlyIncome = allRecurring
                .Where(r => r.Kind == CategoryKind.Income && r.AppliesTo(now.Year, now.Month))
                .Sum(r => actualsMap.TryGetValue(r.Id, out var amt) ? amt : r.DefaultAmount);

            var monthlyExpenses = allRecurring
                .Where(r => r.Kind == CategoryKind.Expense && r.AppliesTo(now.Year, now.Month))
                .Sum(r => actualsMap.TryGetValue(r.Id, out var amt) ? amt : r.DefaultAmount);

            var oneTimeIncome = entries.Where(e => e.Kind == CategoryKind.Income).Sum(e => e.Amount);
            var oneTimeExpenses = entries.Where(e => e.Kind == CategoryKind.Expense).Sum(e => e.Amount);

            CurrentMonthIncome = monthlyIncome + oneTimeIncome;
            CurrentMonthExpenses = monthlyExpenses + oneTimeExpenses;
            CurrentMonthBalance = CurrentMonthIncome - CurrentMonthExpenses;
            HasMonthlyData = allRecurring.Any(r => r.AppliesTo(now.Year, now.Month)) || entries.Count > 0;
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
        OnPropertyChanged(nameof(IsBalancePositive));
        OnPropertyChanged(nameof(CurrentMonthLabel));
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
    public string Name => Project?.Name ?? "";
    public decimal Remaining => BudgetTotal - AmountSpent;
    public bool IsOverBudget => AmountSpent > BudgetTotal && BudgetTotal > 0;
    public bool IsOverPlanned => BudgetTotal > 0 && AmountSpent + TotalPlanned > BudgetTotal;
    public double ProgressPercent => BudgetTotal > 0 ? Math.Min(1.0, (double)(AmountSpent / BudgetTotal)) : 0;
    public double TotalProgressPercent => BudgetTotal > 0 ? Math.Min(1.0, (double)((AmountSpent + TotalPlanned) / BudgetTotal)) : 0;
}
