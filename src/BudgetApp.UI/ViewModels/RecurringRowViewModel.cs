using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.UI.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Media;

namespace BudgetApp.UI.ViewModels;

public partial class RecurringRowViewModel : ObservableObject
{
    private readonly IRecurringItemRepository _repo;
    private static readonly CultureInfo Swedish = new("sv-SE");

    public RecurringItem Item { get; }
    public ObservableCollection<ExpenseCategory> AvailableCategoriesForPicker { get; }
    public IReadOnlyList<FrequencyOption> FrequencyOptions { get; }
    public IReadOnlyList<MonthYearOption> MonthYearOptions { get; }

    // ── Name ────────────────────────────────────────────────────────────

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingName))]
    private bool _isEditingName;
    [ObservableProperty] private string _nameEditText = "";
    public bool IsShowingName => !IsEditingName;
    public string Name => Item.Name;

    // ── Amount ──────────────────────────────────────────────────────────

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingAmount))]
    private bool _isEditingAmount;
    [ObservableProperty] private string _amountEditText = "";
    public bool IsShowingAmount => !IsEditingAmount;
    public string AmountLabel => Item.DefaultAmount.ToString("N0", Swedish) + " kr";

    // ── Frequency ────────────────────────────────────────────────────────

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingFrequency))]
    private bool _isEditingFrequency;
    public bool IsShowingFrequency => !IsEditingFrequency;
    public string FrequencyLabel => Item.FrequencyLabel;

    // ── Start date ───────────────────────────────────────────────────────

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingStartDate))]
    private bool _isEditingStartDate;
    public bool IsShowingStartDate => !IsEditingStartDate;
    public string StartDateLabel
    {
        get
        {
            var abbr = Swedish.DateTimeFormat.GetAbbreviatedMonthName(Item.StartMonth);
            return $"{abbr} {Item.StartYear % 100:D2}";
        }
    }

    // ── End date ─────────────────────────────────────────────────────────

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingEndDate))]
    private bool _isEditingEndDate;
    public bool IsShowingEndDate => !IsEditingEndDate;
    public string EndDateLabel
    {
        get
        {
            if (!Item.EndYear.HasValue) return "Inget slut";
            var abbr = Swedish.DateTimeFormat.GetAbbreviatedMonthName(Item.EndMonth!.Value);
            return $"Slut {abbr} {Item.EndYear.Value % 100:D2}";
        }
    }
    public bool HasEndDate => Item.EndYear.HasValue;

    // ── Category ─────────────────────────────────────────────────────────

    [ObservableProperty] private bool _isCategoryPickerOpen;

    private ExpenseCategory _selectedCategoryDisplay;
    public ExpenseCategory SelectedCategoryDisplay
    {
        get => _selectedCategoryDisplay;
        set
        {
            if (SetProperty(ref _selectedCategoryDisplay, value))
            {
                var effective = ReferenceEquals(value, ExpenseCategory.None) ? null : value;
                Item.CategoryId = effective?.Id;
                Item.Category = effective;
                _ = _repo.UpdateAsync(Item);
                OnPropertyChanged(nameof(HasSelectedCategory));
                OnPropertyChanged(nameof(CategoryIconBrush));
            }
        }
    }

    public bool HasSelectedCategory => !ReferenceEquals(_selectedCategoryDisplay, ExpenseCategory.None);
    public SolidColorBrush CategoryIconBrush => ColorHelper.ToBrush(_selectedCategoryDisplay.Color);
    public bool IsExpense => Item.Kind == CategoryKind.Expense;

    public Action? OnDeleted { get; set; }

    public RecurringRowViewModel(RecurringItem item, IRecurringItemRepository repo,
        ObservableCollection<ExpenseCategory> categoriesForPicker,
        IReadOnlyList<FrequencyOption> frequencyOptions,
        IReadOnlyList<MonthYearOption> monthYearOptions)
    {
        Item = item;
        _repo = repo;
        AvailableCategoriesForPicker = categoriesForPicker;
        FrequencyOptions = frequencyOptions;
        MonthYearOptions = monthYearOptions;
        _selectedCategoryDisplay = item.Category ?? ExpenseCategory.None;
    }

    // ── Name commands ────────────────────────────────────────────────────

    [RelayCommand]
    private void EditName() { NameEditText = Item.Name; IsEditingName = true; }

    [RelayCommand]
    private async Task ConfirmName()
    {
        var trimmed = NameEditText.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            Item.Name = trimmed;
            await _repo.UpdateAsync(Item);
            OnPropertyChanged(nameof(Name));
        }
        IsEditingName = false;
    }

    [RelayCommand]
    private void CancelName() => IsEditingName = false;

    // ── Amount commands ──────────────────────────────────────────────────

    [RelayCommand]
    private void EditAmount()
    {
        AmountEditText = Item.DefaultAmount.ToString("F0", CultureInfo.InvariantCulture);
        IsEditingAmount = true;
    }

    [RelayCommand]
    private async Task ConfirmAmount()
    {
        if (decimal.TryParse(AmountEditText.Replace(" ", "").Replace(",", "."),
            NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
        {
            Item.DefaultAmount = parsed;
            await _repo.UpdateAsync(Item);
            OnPropertyChanged(nameof(AmountLabel));
        }
        IsEditingAmount = false;
    }

    [RelayCommand]
    private void CancelAmount() => IsEditingAmount = false;

    // ── Frequency commands ───────────────────────────────────────────────

    [RelayCommand]
    private void EditFrequency() => IsEditingFrequency = true;

    [RelayCommand]
    private async Task SetFrequency(FrequencyOption option)
    {
        Item.FrequencyMonths = option.Value;
        await _repo.UpdateAsync(Item);
        OnPropertyChanged(nameof(FrequencyLabel));
        IsEditingFrequency = false;
    }

    // ── Start date commands ──────────────────────────────────────────────

    [RelayCommand]
    private void EditStartDate() => IsEditingStartDate = true;

    [RelayCommand]
    private async Task SetStartDate(MonthYearOption option)
    {
        Item.StartYear = option.Year;
        Item.StartMonth = option.Month;
        await _repo.UpdateAsync(Item);
        OnPropertyChanged(nameof(StartDateLabel));
        IsEditingStartDate = false;
    }

    // ── End date commands ────────────────────────────────────────────────

    [RelayCommand]
    private void EditEndDate() => IsEditingEndDate = true;

    [RelayCommand]
    private async Task SetEndDate(MonthYearOption option)
    {
        Item.EndYear = option.Year;
        Item.EndMonth = option.Month;
        await _repo.UpdateAsync(Item);
        OnPropertyChanged(nameof(EndDateLabel));
        OnPropertyChanged(nameof(HasEndDate));
        IsEditingEndDate = false;
    }

    [RelayCommand]
    private async Task ClearEndDate()
    {
        Item.EndYear = null;
        Item.EndMonth = null;
        await _repo.UpdateAsync(Item);
        OnPropertyChanged(nameof(EndDateLabel));
        OnPropertyChanged(nameof(HasEndDate));
        IsEditingEndDate = false;
    }

    // ── Category commands ────────────────────────────────────────────────

    [RelayCommand]
    private void ToggleCategoryPicker() => IsCategoryPickerOpen = !IsCategoryPickerOpen;

    [RelayCommand]
    private void SetCategory(ExpenseCategory category)
    {
        SelectedCategoryDisplay = category;
        IsCategoryPickerOpen = false;
    }

    [RelayCommand]
    private async Task Delete()
    {
        await _repo.DeleteAsync(Item.Id);
        OnDeleted?.Invoke();
    }
}
