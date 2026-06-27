using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;

namespace BudgetApp.UI.ViewModels;

public record FrequencyOption(int Value, string Label);
public record MonthYearOption(int Year, int Month, string Label);

public partial class RecurringItemsViewModel : ObservableObject
{
    private readonly IRecurringItemRepository _repo;
    private readonly IExpenseCategoryRepository _catRepo;

    [ObservableProperty] private ObservableCollection<RecurringRowViewModel> _incomeItems = [];
    [ObservableProperty] private ObservableCollection<RecurringRowViewModel> _expenseItems = [];
    [ObservableProperty] private ObservableCollection<ExpenseCategoryRowViewModel> _categories = [];
    [ObservableProperty] private bool _isLoading;

    // Shared list for category-row management
    public ObservableCollection<ExpenseCategory> AvailableCategories { get; } = [];
    // For ComboBox pickers — starts with the None sentinel
    public ObservableCollection<ExpenseCategory> AvailableCategoriesForPicker { get; }
        = new ObservableCollection<ExpenseCategory> { ExpenseCategory.None };

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddIncomeCommand))]
    private string _newIncomeName = "";
    [ObservableProperty] private string _newIncomeAmountText = "";
    [ObservableProperty] private FrequencyOption _newIncomeFrequency = null!;
    [ObservableProperty] private MonthYearOption _newIncomeStartMonth = null!;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddExpenseCommand))]
    private string _newExpenseName = "";
    [ObservableProperty] private string _newExpenseAmountText = "";
    [ObservableProperty] private FrequencyOption _newExpenseFrequency = null!;
    [ObservableProperty] private MonthYearOption _newExpenseStartMonth = null!;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCategoryCommand))]
    private string _newCategoryName = "";

    public IReadOnlyList<FrequencyOption> FrequencyOptions { get; } = [
        new(1,  "Varje månad"),
        new(2,  "Varannan månad"),
        new(3,  "Var 3:e månad"),
        new(4,  "Var 4:e månad"),
        new(6,  "Var 6:e månad"),
        new(12, "Varje år"),
    ];

    public IReadOnlyList<MonthYearOption> MonthYearOptions { get; }

    public RecurringItemsViewModel(IRecurringItemRepository repo, IExpenseCategoryRepository catRepo)
    {
        _repo = repo;
        _catRepo = catRepo;
        _newIncomeFrequency = FrequencyOptions[0];
        _newExpenseFrequency = FrequencyOptions[0];

        var culture = new CultureInfo("sv-SE");
        var now = DateTime.Now;
        var options = new List<MonthYearOption>();
        for (int offset = -36; offset <= 12; offset++)
        {
            var dt = new DateTime(now.Year, now.Month, 1).AddMonths(offset);
            var label = culture.DateTimeFormat.GetAbbreviatedMonthName(dt.Month).ToUpper()
                        + " " + dt.Year;
            options.Add(new MonthYearOption(dt.Year, dt.Month, label));
        }
        MonthYearOptions = options;

        var currentOption = options.First(o => o.Year == now.Year && o.Month == now.Month);
        _newIncomeStartMonth = currentOption;
        _newExpenseStartMonth = currentOption;
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var allCats = await _catRepo.GetAllAsync();
            AvailableCategories.Clear();
            AvailableCategoriesForPicker.Clear();
            AvailableCategoriesForPicker.Add(ExpenseCategory.None);
            Categories.Clear();
            foreach (var cat in allCats)
            {
                AvailableCategories.Add(cat);
                AvailableCategoriesForPicker.Add(cat);
                Categories.Add(MakeCategoryRow(cat));
            }

            var all = await _repo.GetAllAsync();
            IncomeItems.Clear();
            ExpenseItems.Clear();
            foreach (var item in all)
            {
                var row = MakeRow(item);
                if (item.Kind == CategoryKind.Income)
                    IncomeItems.Add(row);
                else
                    ExpenseItems.Add(row);
            }
        }
        finally { IsLoading = false; }
    }

    private bool CanAddCategory => !string.IsNullOrWhiteSpace(NewCategoryName);

    [RelayCommand(CanExecute = nameof(CanAddCategory))]
    private async Task AddCategory()
    {
        var cat = await _catRepo.AddAsync(new ExpenseCategory { Name = NewCategoryName.Trim() });
        AvailableCategories.Add(cat);
        AvailableCategoriesForPicker.Add(cat);
        Categories.Add(MakeCategoryRow(cat));
        NewCategoryName = "";
    }

    private bool CanAddIncome => !string.IsNullOrWhiteSpace(NewIncomeName);

    [RelayCommand(CanExecute = nameof(CanAddIncome))]
    private async Task AddIncome()
    {
        decimal.TryParse(NewIncomeAmountText.Replace(" ", "").Replace(",", "."),
            NumberStyles.Any, CultureInfo.InvariantCulture, out var amount);

        var item = await _repo.AddAsync(new RecurringItem
        {
            Name = NewIncomeName.Trim(),
            Kind = CategoryKind.Income,
            DefaultAmount = amount,
            FrequencyMonths = NewIncomeFrequency.Value,
            StartYear = NewIncomeStartMonth.Year,
            StartMonth = NewIncomeStartMonth.Month,
        });

        IncomeItems.Add(MakeRow(item));
        NewIncomeName = "";
        NewIncomeAmountText = "";
        NewIncomeFrequency = FrequencyOptions[0];
    }

    private bool CanAddExpense => !string.IsNullOrWhiteSpace(NewExpenseName);

    [RelayCommand(CanExecute = nameof(CanAddExpense))]
    private async Task AddExpense()
    {
        decimal.TryParse(NewExpenseAmountText.Replace(" ", "").Replace(",", "."),
            NumberStyles.Any, CultureInfo.InvariantCulture, out var amount);

        var item = await _repo.AddAsync(new RecurringItem
        {
            Name = NewExpenseName.Trim(),
            Kind = CategoryKind.Expense,
            DefaultAmount = amount,
            FrequencyMonths = NewExpenseFrequency.Value,
            StartYear = NewExpenseStartMonth.Year,
            StartMonth = NewExpenseStartMonth.Month,
        });

        ExpenseItems.Add(MakeRow(item));
        NewExpenseName = "";
        NewExpenseAmountText = "";
        NewExpenseFrequency = FrequencyOptions[0];
    }

    private RecurringRowViewModel MakeRow(RecurringItem item)
    {
        var row = new RecurringRowViewModel(item, _repo, AvailableCategoriesForPicker, FrequencyOptions, MonthYearOptions);
        row.OnDeleted = () =>
        {
            if (item.Kind == CategoryKind.Income)
                IncomeItems.Remove(row);
            else
                ExpenseItems.Remove(row);
        };
        return row;
    }

    private ExpenseCategoryRowViewModel MakeCategoryRow(ExpenseCategory cat)
    {
        var row = new ExpenseCategoryRowViewModel(cat, _catRepo);
        row.OnDeleted = () =>
        {
            Categories.Remove(row);
            AvailableCategories.Remove(cat);
            AvailableCategoriesForPicker.Remove(cat);
            foreach (var expRow in ExpenseItems.Where(r => r.SelectedCategoryDisplay.Id == cat.Id))
                expRow.SelectedCategoryDisplay = ExpenseCategory.None;
        };
        return row;
    }
}
