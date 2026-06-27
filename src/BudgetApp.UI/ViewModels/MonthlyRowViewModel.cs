using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.UI.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Media;

namespace BudgetApp.UI.ViewModels;

public partial class MonthlyRowViewModel : ObservableObject
{
    private readonly IMonthlyActualRepository _actualsRepo;
    private readonly IMonthlySkipRepository _skipRepo;
    private readonly IRecurringItemRepository _recurringRepo;
    private static readonly CultureInfo Swedish = new("sv-SE");

    public RecurringItem Item { get; }
    public int Year { get; }
    public int Month { get; }
    public ObservableCollection<ExpenseCategory> AvailableCategoriesForPicker { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingActual))]
    private bool _isEditingActual;
    [ObservableProperty] private string _actualEditText = "";
    [ObservableProperty] private bool _isCategoryPickerOpen;
    [ObservableProperty] private bool _isSkipped;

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
                _ = _recurringRepo.UpdateAsync(Item);
                OnPropertyChanged(nameof(HasSelectedCategory));
                OnPropertyChanged(nameof(CategoryIconBrush));
                OnCategoryChanged?.Invoke();
            }
        }
    }

    public bool HasSelectedCategory => !ReferenceEquals(_selectedCategoryDisplay, ExpenseCategory.None);
    public SolidColorBrush CategoryIconBrush => ColorHelper.ToBrush(_selectedCategoryDisplay.Color);
    public Action? OnCategoryChanged { get; set; }

    public decimal? ActualAmount { get; private set; }
    public decimal EffectiveBudgeted => IsSkipped ? 0m : Item.DefaultAmount;
    public decimal? EffectiveActual => IsSkipped ? (decimal?)0m : ActualAmount;
    public bool IsShowingActual => !IsEditingActual;
    public bool IsExpense => Item.Kind == CategoryKind.Expense;
    public string Name => Item.Name;
    public string FrequencyLabel => Item.FrequencyLabel;
    public decimal BudgetedAmount => Item.DefaultAmount;
    public string BudgetedLabel => Item.DefaultAmount.ToString("N0", Swedish) + " kr";
    public string ActualLabel => ActualAmount.HasValue
        ? ActualAmount.Value.ToString("N0", Swedish) + " kr"
        : "—";

    public decimal Delta => ActualAmount.HasValue ? ActualAmount.Value - Item.DefaultAmount : 0m;
    public string DeltaLabel
    {
        get
        {
            if (Delta == 0) return "—";
            var sign = Delta > 0 ? "+" : "";
            return sign + Delta.ToString("N0", Swedish) + " kr";
        }
    }
    public bool IsDeltaGood => Item.Kind == CategoryKind.Income ? Delta >= 0 : Delta <= 0;
    public bool HasActual => ActualAmount.HasValue;
    public Action? OnActualChanged { get; set; }

    public MonthlyRowViewModel(RecurringItem item, int year, int month,
        decimal? existingActual, bool isSkipped,
        IMonthlyActualRepository actualsRepo, IMonthlySkipRepository skipRepo,
        IRecurringItemRepository recurringRepo,
        ObservableCollection<ExpenseCategory> categoriesForPicker)
    {
        Item = item;
        Year = year;
        Month = month;
        ActualAmount = existingActual;
        _isSkipped = isSkipped;
        _actualsRepo = actualsRepo;
        _skipRepo = skipRepo;
        _recurringRepo = recurringRepo;
        AvailableCategoriesForPicker = categoriesForPicker;
        _selectedCategoryDisplay = item.Category ?? ExpenseCategory.None;
    }

    [RelayCommand]
    private void ToggleCategoryPicker() => IsCategoryPickerOpen = !IsCategoryPickerOpen;

    [RelayCommand]
    private void SetCategory(ExpenseCategory category)
    {
        SelectedCategoryDisplay = category;
        IsCategoryPickerOpen = false;
    }

    [RelayCommand]
    private void EditActual()
    {
        ActualEditText = (ActualAmount ?? Item.DefaultAmount).ToString("F0", CultureInfo.InvariantCulture);
        IsEditingActual = true;
    }

    [RelayCommand]
    private async Task ConfirmActual()
    {
        if (string.IsNullOrWhiteSpace(ActualEditText))
        {
            await _actualsRepo.ClearActualAsync(Item.Id, Year, Month);
            ActualAmount = null;
            OnPropertyChanged(nameof(ActualLabel));
            OnPropertyChanged(nameof(Delta));
            OnPropertyChanged(nameof(DeltaLabel));
            OnPropertyChanged(nameof(IsDeltaGood));
            OnPropertyChanged(nameof(HasActual));
            OnActualChanged?.Invoke();
        }
        else if (decimal.TryParse(ActualEditText.Replace(" ", "").Replace(",", "."),
            NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
        {
            await _actualsRepo.UpsertAsync(Item.Id, Year, Month, parsed);
            ActualAmount = parsed;
            OnPropertyChanged(nameof(ActualLabel));
            OnPropertyChanged(nameof(Delta));
            OnPropertyChanged(nameof(DeltaLabel));
            OnPropertyChanged(nameof(IsDeltaGood));
            OnPropertyChanged(nameof(HasActual));
            OnActualChanged?.Invoke();
        }
        IsEditingActual = false;
    }

    [RelayCommand]
    private void CancelActual() => IsEditingActual = false;

    [RelayCommand]
    private async Task ToggleSkip()
    {
        IsSkipped = !IsSkipped;
        if (IsSkipped)
            await _skipRepo.SkipAsync(Item.Id, Year, Month);
        else
            await _skipRepo.UnskipAsync(Item.Id, Year, Month);
        OnPropertyChanged(nameof(EffectiveBudgeted));
        OnPropertyChanged(nameof(EffectiveActual));
        OnActualChanged?.Invoke();
    }
}
