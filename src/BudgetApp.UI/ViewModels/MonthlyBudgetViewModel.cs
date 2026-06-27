using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.UI.Controls;
using BudgetApp.UI.Dialogs;
using BudgetApp.UI.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MaterialDesignThemes.Wpf;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Media;

namespace BudgetApp.UI.ViewModels;

public partial class MonthlyBudgetViewModel : ObservableObject
{
    private readonly IRecurringItemRepository _recurringRepo;
    private readonly IMonthlyActualRepository _actualsRepo;
    private readonly IMonthlySkipRepository _skipRepo;
    private readonly IMonthlyEntryRepository _entryRepo;
    private readonly IExpenseCategoryRepository _catRepo;
    private static readonly CultureInfo Swedish = new("sv-SE");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPinButton))]
    [NotifyPropertyChangedFor(nameof(IsCurrentMonth))]
    private int _selectedMonth = DateTime.Now.Month;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPinButton))]
    [NotifyPropertyChangedFor(nameof(IsCurrentMonth))]
    private int _selectedYear = DateTime.Now.Year;

    [ObservableProperty] private bool _isPinned;
    [ObservableProperty] private ObservableCollection<MonthlyRowViewModel> _incomeRows = [];

    [ObservableProperty] private ObservableCollection<MonthlyExpenseGroupViewModel> _expenseCategoryGroups = [];

    [ObservableProperty] private ObservableCollection<MonthlyEntryRowViewModel> _oneTimeIncomeRows = [];
    [ObservableProperty] private bool _isLoading;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddOneTimeIncomeCommand))]
    private string _newOneTimeIncomeDescription = "";
    [ObservableProperty] private string _newOneTimeIncomeAmountText = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddOneTimeExpenseCommand))]
    private string _newOneTimeExpenseDescription = "";
    [ObservableProperty] private string _newOneTimeExpenseAmountText = "";

    public string MonthLabel => new DateTime(SelectedYear, SelectedMonth, 1)
        .ToString("MMMM yyyy", Swedish);

    public bool ShowPinButton
    {
        get
        {
            var now = DateTime.Now;
            return SelectedYear > now.Year || (SelectedYear == now.Year && SelectedMonth > now.Month);
        }
    }

    public bool IsCurrentMonth
    {
        get
        {
            var now = DateTime.Now;
            return SelectedYear == now.Year && SelectedMonth == now.Month;
        }
    }

    // Set by MainViewModel after navigation
    public Func<int, int, bool>? GetIsPinned { get; set; }
    public Action<int, int, bool>? OnPinChanged { get; set; }
    public Action<int, int>? OnMonthNavigated { get; set; }

    public decimal TotalBudgetedIncome => IncomeRows.Sum(r => r.EffectiveBudgeted)
                                        + OneTimeIncomeRows.Sum(e => e.Entry.Amount);
    public decimal TotalIncome => IncomeRows.Sum(r => r.EffectiveActual ?? r.EffectiveBudgeted)
                                 + OneTimeIncomeRows.Sum(e => e.Entry.ActualAmount ?? e.Entry.Amount);
    public decimal TotalBudgetedExpenses => ExpenseCategoryGroups.Sum(g => g.TotalBudgeted);
    public decimal TotalExpenses => ExpenseCategoryGroups.Sum(g => g.Total);
    public decimal Balance => TotalIncome - TotalExpenses;
    public bool IsBalancePositive => Balance >= 0;

    public bool HasAnyExpenses => ExpenseCategoryGroups.Count > 0;

    public ObservableCollection<ExpenseCategory> AvailableCategoriesForPicker { get; }
        = new ObservableCollection<ExpenseCategory> { ExpenseCategory.None };

    // ── Chart ───────────────────────────────────────────────────────────────────

    public IReadOnlyList<PieSlice> ChartSlices { get; private set; } = [];
    public string ChartCenterLabel { get; private set; } = "";
    public bool IsOverBudget => Balance < 0;

    private static readonly Brush s_remainBrush =
        Freeze(new SolidColorBrush(Color.FromRgb(0xEA, 0xF3, 0xEE)));
    private static Brush Freeze(SolidColorBrush b) { b.Freeze(); return b; }

    public MonthlyBudgetViewModel(IRecurringItemRepository recurringRepo,
        IMonthlyActualRepository actualsRepo, IMonthlySkipRepository skipRepo,
        IMonthlyEntryRepository entryRepo, IExpenseCategoryRepository catRepo)
    {
        _recurringRepo = recurringRepo;
        _actualsRepo = actualsRepo;
        _skipRepo = skipRepo;
        _entryRepo = entryRepo;
        _catRepo = catRepo;
    }

    public void SetMonth(int year, int month)
    {
        SelectedYear = year;
        SelectedMonth = month;
        OnPropertyChanged(nameof(MonthLabel));
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var allCats = await _catRepo.GetAllAsync();
            AvailableCategoriesForPicker.Clear();
            AvailableCategoriesForPicker.Add(ExpenseCategory.None);
            foreach (var cat in allCats) AvailableCategoriesForPicker.Add(cat);

            var allRecurring = await _recurringRepo.GetAllAsync();
            var actuals = await _actualsRepo.GetByMonthAsync(SelectedYear, SelectedMonth);
            var skippedIds = await _skipRepo.GetSkippedIdsAsync(SelectedYear, SelectedMonth);
            var entries = await _entryRepo.GetByMonthAsync(SelectedYear, SelectedMonth);

            var actualsMap = actuals.ToDictionary(a => a.RecurringItemId, a => a.Amount);

            IncomeRows.Clear();
            ExpenseCategoryGroups.Clear();
            OneTimeIncomeRows.Clear();

            // Recurring income — sorted by effective amount descending
            var incomeTemp = new List<MonthlyRowViewModel>();
            foreach (var item in allRecurring.Where(r =>
                r.AppliesTo(SelectedYear, SelectedMonth) && r.Kind == CategoryKind.Income))
            {
                var existingActual = actualsMap.TryGetValue(item.Id, out var amt) ? amt : (decimal?)null;
                var row = new MonthlyRowViewModel(item, SelectedYear, SelectedMonth, existingActual,
                    skippedIds.Contains(item.Id), _actualsRepo, _skipRepo, _recurringRepo, AvailableCategoriesForPicker);
                row.OnActualChanged = RefreshTotals;
                incomeTemp.Add(row);
            }
            foreach (var row in incomeTemp.OrderByDescending(r => r.ActualAmount ?? r.BudgetedAmount))
                IncomeRows.Add(row);

            // Recurring expenses — named groups first, uncategorized to grey group at end
            var uncatExpenseTemp = new List<MonthlyRowViewModel>();
            var categoryGroupMap = new Dictionary<string, (MonthlyExpenseGroupViewModel Group, List<MonthlyRowViewModel> Items)>();
            foreach (var item in allRecurring.Where(r =>
                r.AppliesTo(SelectedYear, SelectedMonth) && r.Kind == CategoryKind.Expense))
            {
                var existingActual = actualsMap.TryGetValue(item.Id, out var amt2) ? amt2 : (decimal?)null;
                var row = new MonthlyRowViewModel(item, SelectedYear, SelectedMonth, existingActual,
                    skippedIds.Contains(item.Id), _actualsRepo, _skipRepo, _recurringRepo, AvailableCategoriesForPicker);
                row.OnActualChanged = () =>
                {
                    ExpenseCategoryGroups.FirstOrDefault(g => g.Items.Contains(row))?.RefreshTotal();
                    RefreshTotals();
                };
                row.OnCategoryChanged = () => MoveRecurringExpenseRow(row);

                if (string.IsNullOrEmpty(item.Category?.Name))
                    uncatExpenseTemp.Add(row);
                else
                {
                    var key = item.Category.Name;
                    if (!categoryGroupMap.TryGetValue(key, out var pair))
                    {
                        var g = new MonthlyExpenseGroupViewModel { CategoryName = key, CategoryColor = item.Category.Color };
                        pair = (g, new List<MonthlyRowViewModel>());
                        categoryGroupMap[key] = pair;
                    }
                    pair.Items.Add(row);
                }
            }

            // Flush named groups alphabetically, items sorted descending
            foreach (var (g, items) in categoryGroupMap.Values.OrderBy(p => p.Group.CategoryName))
            {
                foreach (var row in items.OrderByDescending(r => r.ActualAmount ?? r.BudgetedAmount))
                    g.Items.Add(row);
                ExpenseCategoryGroups.Add(g);
            }

            // One-time expenses
            var uncatOneTimeTemp = new List<MonthlyEntryRowViewModel>();
            var catOneTimeTemp = new Dictionary<string, (string Color, List<MonthlyEntryRowViewModel> Rows)>();
            foreach (var entry in entries.Where(e => e.Kind == CategoryKind.Expense))
            {
                var row = MakeOneTimeExpenseRow(entry);
                if (string.IsNullOrEmpty(entry.Category?.Name))
                    uncatOneTimeTemp.Add(row);
                else
                {
                    var key = entry.Category.Name;
                    if (!catOneTimeTemp.ContainsKey(key))
                        catOneTimeTemp[key] = (entry.Category.Color ?? "", new List<MonthlyEntryRowViewModel>());
                    catOneTimeTemp[key].Rows.Add(row);
                }
            }
            foreach (var (key, (color, rows)) in catOneTimeTemp)
            {
                var group = ExpenseCategoryGroups.FirstOrDefault(g => g.CategoryName == key);
                if (group is null)
                {
                    group = new MonthlyExpenseGroupViewModel { CategoryName = key, CategoryColor = color };
                    InsertExpenseCategoryGroup(group);
                }
                foreach (var row in rows.OrderByDescending(r => r.Entry.Amount))
                    group.OneTimeItems.Add(row);
            }

            // All uncategorized items go into the grey group at the end
            if (uncatExpenseTemp.Any() || uncatOneTimeTemp.Any())
            {
                var uncatGroup = EnsureUncategorizedGroup();
                foreach (var row in uncatExpenseTemp.OrderByDescending(r => r.ActualAmount ?? r.BudgetedAmount))
                    uncatGroup.Items.Add(row);
                foreach (var row in uncatOneTimeTemp.OrderByDescending(r => r.Entry.Amount))
                    uncatGroup.OneTimeItems.Add(row);
            }

            // One-time income — flat, sorted descending
            foreach (var entry in entries.Where(e => e.Kind == CategoryKind.Income)
                                         .OrderByDescending(e => e.Amount))
                OneTimeIncomeRows.Add(MakeIncomeEntryRow(entry));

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
        IsPinned = GetIsPinned?.Invoke(SelectedYear, SelectedMonth) ?? false;
        OnMonthNavigated?.Invoke(SelectedYear, SelectedMonth);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task NextMonth()
    {
        var d = new DateTime(SelectedYear, SelectedMonth, 1).AddMonths(1);
        SelectedYear = d.Year;
        SelectedMonth = d.Month;
        OnPropertyChanged(nameof(MonthLabel));
        IsPinned = GetIsPinned?.Invoke(SelectedYear, SelectedMonth) ?? false;
        OnMonthNavigated?.Invoke(SelectedYear, SelectedMonth);
        await LoadAsync();
    }

    [RelayCommand]
    private void TogglePin()
    {
        IsPinned = !IsPinned;
        OnPinChanged?.Invoke(SelectedYear, SelectedMonth, IsPinned);
    }

    [RelayCommand]
    private async Task GoToCurrentMonth()
    {
        var now = DateTime.Now;
        SelectedYear = now.Year;
        SelectedMonth = now.Month;
        OnPropertyChanged(nameof(MonthLabel));
        IsPinned = GetIsPinned?.Invoke(SelectedYear, SelectedMonth) ?? false;
        OnMonthNavigated?.Invoke(SelectedYear, SelectedMonth);
        await LoadAsync();
    }

    private bool CanAddOneTimeIncome => !string.IsNullOrWhiteSpace(NewOneTimeIncomeDescription);

    [RelayCommand(CanExecute = nameof(CanAddOneTimeIncome))]
    private async Task AddOneTimeIncome()
    {
        decimal.TryParse(NewOneTimeIncomeAmountText.Replace(" ", "").Replace(",", "."),
            NumberStyles.Any, CultureInfo.InvariantCulture, out var amount);
        var entry = await _entryRepo.AddAsync(new MonthlyEntry
        {
            Year = SelectedYear, Month = SelectedMonth,
            Description = NewOneTimeIncomeDescription.Trim(),
            Kind = CategoryKind.Income, Amount = amount,
        });
        OneTimeIncomeRows.Add(MakeIncomeEntryRow(entry));
        NewOneTimeIncomeDescription = "";
        NewOneTimeIncomeAmountText = "";
        RefreshTotals();
    }

    private bool CanAddOneTimeExpense => !string.IsNullOrWhiteSpace(NewOneTimeExpenseDescription);

    [RelayCommand(CanExecute = nameof(CanAddOneTimeExpense))]
    private async Task AddOneTimeExpense()
    {
        decimal.TryParse(NewOneTimeExpenseAmountText.Replace(" ", "").Replace(",", "."),
            NumberStyles.Any, CultureInfo.InvariantCulture, out var amount);
        var entry = await _entryRepo.AddAsync(new MonthlyEntry
        {
            Year = SelectedYear, Month = SelectedMonth,
            Description = NewOneTimeExpenseDescription.Trim(),
            Kind = CategoryKind.Expense, Amount = amount,
        });
        var uncatGroup = EnsureUncategorizedGroup();
        uncatGroup.OneTimeItems.Add(MakeOneTimeExpenseRow(entry));
        uncatGroup.RefreshTotal();
        NewOneTimeExpenseDescription = "";
        NewOneTimeExpenseAmountText = "";
        RefreshTotals();
    }

    // ── Move-on-category-change ──────────────────────────────────────

    private void MoveRecurringExpenseRow(MonthlyRowViewModel row)
    {
        var cur = ExpenseCategoryGroups.FirstOrDefault(g => g.Items.Contains(row));
        if (cur is not null)
        {
            cur.Items.Remove(row);
            cur.RefreshTotal();
            if (!cur.Items.Any() && !cur.OneTimeItems.Any())
                ExpenseCategoryGroups.Remove(cur);
        }

        var newKey = row.Item.Category?.Name ?? "";
        if (string.IsNullOrEmpty(newKey))
        {
            EnsureUncategorizedGroup().Items.Add(row);
        }
        else
        {
            var target = ExpenseCategoryGroups.FirstOrDefault(g => g.CategoryName == newKey);
            if (target is null)
            {
                target = new MonthlyExpenseGroupViewModel { CategoryName = newKey, CategoryColor = row.Item.Category?.Color ?? "" };
                InsertExpenseCategoryGroup(target);
            }
            target.Items.Add(row);
            target.RefreshTotal();
        }
        RefreshTotals();
    }

    private void MoveOneTimeExpenseRow(MonthlyEntryRowViewModel row)
    {
        var cur = ExpenseCategoryGroups.FirstOrDefault(g => g.OneTimeItems.Contains(row));
        if (cur is not null)
        {
            cur.OneTimeItems.Remove(row);
            cur.RefreshTotal();
            if (!cur.Items.Any() && !cur.OneTimeItems.Any())
                ExpenseCategoryGroups.Remove(cur);
        }

        var newKey = row.Entry.Category?.Name ?? "";
        if (string.IsNullOrEmpty(newKey))
        {
            EnsureUncategorizedGroup().OneTimeItems.Add(row);
        }
        else
        {
            var target = ExpenseCategoryGroups.FirstOrDefault(g => g.CategoryName == newKey);
            if (target is null)
            {
                target = new MonthlyExpenseGroupViewModel { CategoryName = newKey, CategoryColor = row.Entry.Category?.Color ?? "" };
                InsertExpenseCategoryGroup(target);
            }
            target.OneTimeItems.Add(row);
            target.RefreshTotal();
        }
        RefreshTotals();
    }

    // ── Group builders ───────────────────────────────────────────────


    // ── Insert-sorted helpers ────────────────────────────────────────

    private void InsertExpenseCategoryGroup(MonthlyExpenseGroupViewModel group)
    {
        // Named groups sorted alphabetically, always before the uncategorized group (empty name)
        var at = ExpenseCategoryGroups
            .TakeWhile(g => !string.IsNullOrEmpty(g.CategoryName) &&
                            string.Compare(g.CategoryName, group.CategoryName, StringComparison.Ordinal) < 0)
            .Count();
        ExpenseCategoryGroups.Insert(at, group);
    }

    private MonthlyExpenseGroupViewModel EnsureUncategorizedGroup()
    {
        var g = ExpenseCategoryGroups.FirstOrDefault(x => string.IsNullOrEmpty(x.CategoryName));
        if (g is null)
        {
            g = new MonthlyExpenseGroupViewModel { CategoryName = "", CategoryColor = "#B8B8B8" };
            ExpenseCategoryGroups.Add(g);
        }
        return g;
    }

    // ── Row factories ────────────────────────────────────────────────

    private MonthlyEntryRowViewModel MakeIncomeEntryRow(MonthlyEntry entry)
    {
        var row = new MonthlyEntryRowViewModel(entry, _entryRepo, AvailableCategoriesForPicker);
        row.OnDeleted = () =>
        {
            OneTimeIncomeRows.Remove(row);
            RefreshTotals();
        };
        row.OnActualChanged = RefreshTotals;
        return row;
    }

    private MonthlyEntryRowViewModel MakeOneTimeExpenseRow(MonthlyEntry entry)
    {
        var row = new MonthlyEntryRowViewModel(entry, _entryRepo, AvailableCategoriesForPicker);
        row.OnDeleted = () =>
        {
            var g = ExpenseCategoryGroups.FirstOrDefault(g => g.OneTimeItems.Contains(row));
            if (g is not null)
            {
                g.OneTimeItems.Remove(row);
                g.RefreshTotal();
                if (!g.Items.Any() && !g.OneTimeItems.Any())
                    ExpenseCategoryGroups.Remove(g);
            }
            RefreshTotals();
        };
        row.OnActualChanged = () =>
        {
            ExpenseCategoryGroups.FirstOrDefault(g => g.OneTimeItems.Contains(row))?.RefreshTotal();
            RefreshTotals();
        };
        row.OnCategoryChanged = () => MoveOneTimeExpenseRow(row);
        return row;
    }

    private void RefreshTotals()
    {
        OnPropertyChanged(nameof(TotalBudgetedIncome));
        OnPropertyChanged(nameof(TotalIncome));
        OnPropertyChanged(nameof(TotalBudgetedExpenses));
        OnPropertyChanged(nameof(TotalExpenses));
        OnPropertyChanged(nameof(Balance));
        OnPropertyChanged(nameof(IsBalancePositive));
        OnPropertyChanged(nameof(IsOverBudget));
        OnPropertyChanged(nameof(HasAnyExpenses));
        RefreshChartSlices();
    }

    private void RefreshChartSlices()
    {
        if (TotalIncome <= 0)
        {
            ChartSlices = [];
            ChartCenterLabel = "";
            OnPropertyChanged(nameof(ChartSlices));
            OnPropertyChanged(nameof(ChartCenterLabel));
            return;
        }

        var slices = new List<PieSlice>();

        foreach (var group in ExpenseCategoryGroups)
        {
            if (group.Total <= 0) continue;
            var fraction = Math.Min(1.0, (double)(group.Total / TotalIncome));
            slices.Add(new PieSlice(group.DisplayName, fraction,
                ColorHelper.ToBrush(group.CategoryColor), group.Total));
        }

        slices = slices.OrderByDescending(s => s.Amount).ToList();

        if (Balance > 0)
            slices.Add(new PieSlice("Kvar", (double)(Balance / TotalIncome),
                s_remainBrush, Balance, IsRemainder: true));

        ChartSlices = slices;
        ChartCenterLabel = ((double)(TotalExpenses / TotalIncome)).ToString("P0", CultureInfo.InvariantCulture);

        OnPropertyChanged(nameof(ChartSlices));
        OnPropertyChanged(nameof(ChartCenterLabel));
    }

    [RelayCommand]
    private async Task OpenChart()
    {
        var title = Swedish.TextInfo.ToTitleCase(
            new DateTime(SelectedYear, SelectedMonth, 1).ToString("MMMM yyyy", Swedish));
        var vm = new BudgetChartDialogViewModel(title, ChartSlices, ChartCenterLabel, IsOverBudget);
        await DialogHost.Show(new BudgetChartDialog(vm), "RootDialog");
    }
}
