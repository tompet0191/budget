using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.UI.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Media;

namespace BudgetApp.UI.ViewModels;

public partial class MonthlyEntryRowViewModel : ObservableObject
{
    private readonly IMonthlyEntryRepository _entryRepo;
    private static readonly CultureInfo Swedish = new("sv-SE");

    public MonthlyEntry Entry { get; }
    public ObservableCollection<ExpenseCategory> AvailableCategoriesForPicker { get; }

    public string Description => Entry.Description;
    public bool IsExpense => Entry.Kind == CategoryKind.Expense;

    // ── Budget / Actual / Diff ──────────────────────────────────────────

    public decimal BudgetedAmount => Entry.Amount;
    public string BudgetedLabel => Entry.Amount.ToString("N0", Swedish) + " kr";

    public string ActualLabel => Entry.ActualAmount.HasValue
        ? Entry.ActualAmount.Value.ToString("N0", Swedish) + " kr"
        : "—";

    public decimal Delta => Entry.ActualAmount.HasValue ? Entry.ActualAmount.Value - Entry.Amount : 0m;
    public string DeltaLabel
    {
        get
        {
            if (Delta == 0) return "—";
            var sign = Delta > 0 ? "+" : "";
            return sign + Delta.ToString("N0", Swedish) + " kr";
        }
    }
    public bool IsDeltaGood => Entry.Kind == CategoryKind.Income ? Delta >= 0 : Delta <= 0;
    public bool HasActual => Entry.ActualAmount.HasValue;
    public bool IsShowingActual => !IsEditingActual;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingActual))]
    private bool _isEditingActual;
    [ObservableProperty] private string _actualEditText = "";

    public Action? OnActualChanged { get; set; }

    // ── Description editing ─────────────────────────────────────────────

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingDescription))]
    private bool _isEditingDescription;
    [ObservableProperty] private string _descriptionEditText = "";
    public bool IsShowingDescription => !IsEditingDescription;

    // ── Category picker ─────────────────────────────────────────────────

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
                Entry.CategoryId = effective?.Id;
                Entry.Category = effective;
                _ = _entryRepo.UpdateAsync(Entry);
                OnPropertyChanged(nameof(HasSelectedCategory));
                OnPropertyChanged(nameof(CategoryIconBrush));
                OnCategoryChanged?.Invoke();
            }
        }
    }

    public bool HasSelectedCategory => !ReferenceEquals(_selectedCategoryDisplay, ExpenseCategory.None);
    public SolidColorBrush CategoryIconBrush => ColorHelper.ToBrush(_selectedCategoryDisplay.Color);
    public Action? OnDeleted { get; set; }
    public Action? OnCategoryChanged { get; set; }

    public MonthlyEntryRowViewModel(MonthlyEntry entry, IMonthlyEntryRepository entryRepo,
        ObservableCollection<ExpenseCategory> categoriesForPicker)
    {
        Entry = entry;
        _entryRepo = entryRepo;
        AvailableCategoriesForPicker = categoriesForPicker;
        _selectedCategoryDisplay = entry.Category ?? ExpenseCategory.None;
    }

    // ── Actual commands ─────────────────────────────────────────────────

    [RelayCommand]
    private void EditActual()
    {
        ActualEditText = (Entry.ActualAmount ?? Entry.Amount).ToString("F0", CultureInfo.InvariantCulture);
        IsEditingActual = true;
    }

    [RelayCommand]
    private async Task ConfirmActual()
    {
        if (string.IsNullOrWhiteSpace(ActualEditText))
        {
            Entry.ActualAmount = null;
            await _entryRepo.UpdateAsync(Entry);
            NotifyActualChanged();
        }
        else if (decimal.TryParse(ActualEditText.Replace(" ", "").Replace(",", "."),
            NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
        {
            Entry.ActualAmount = parsed;
            await _entryRepo.UpdateAsync(Entry);
            NotifyActualChanged();
        }
        IsEditingActual = false;
    }

    [RelayCommand]
    private void CancelActual() => IsEditingActual = false;

    private void NotifyActualChanged()
    {
        OnPropertyChanged(nameof(ActualLabel));
        OnPropertyChanged(nameof(Delta));
        OnPropertyChanged(nameof(DeltaLabel));
        OnPropertyChanged(nameof(IsDeltaGood));
        OnPropertyChanged(nameof(HasActual));
        OnActualChanged?.Invoke();
    }

    // ── Description commands ────────────────────────────────────────────

    [RelayCommand]
    private void EditDescription()
    {
        DescriptionEditText = Entry.Description;
        IsEditingDescription = true;
    }

    [RelayCommand]
    private async Task ConfirmDescription()
    {
        var trimmed = DescriptionEditText.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            Entry.Description = trimmed;
            await _entryRepo.UpdateAsync(Entry);
            OnPropertyChanged(nameof(Description));
        }
        IsEditingDescription = false;
    }

    [RelayCommand]
    private void CancelDescription() => IsEditingDescription = false;

    // ── Category commands ───────────────────────────────────────────────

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
        await _entryRepo.DeleteAsync(Entry.Id);
        OnDeleted?.Invoke();
    }
}
