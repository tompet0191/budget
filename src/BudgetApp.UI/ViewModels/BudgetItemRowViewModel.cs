using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Globalization;

namespace BudgetApp.UI.ViewModels;

public partial class BudgetItemRowViewModel : ObservableObject
{
    private readonly IBudgetItemRepository _repo;

    public BudgetItem Item { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditPlannedAmountCommand))]
    private bool _isCompleted;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingAmount))]
    private bool _isEditingActual;

    [ObservableProperty] private string _actualEditText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingAmount))]
    private bool _isEditingPlanned;

    [ObservableProperty] private string _plannedEditText = "";
    [ObservableProperty] private bool _isEditingNote;
    [ObservableProperty] private string _noteEditText = "";
    [ObservableProperty] private System.Windows.Media.Brush? _sliceBrush;

    public bool IsShowingAmount => !IsEditingActual && !IsEditingPlanned;

    public bool HasNote => !string.IsNullOrWhiteSpace(Item.Notes);
    public string NotePreview => Item.Notes ?? "";

    public BudgetItemRowViewModel(BudgetItem item, IBudgetItemRepository repo)
    {
        Item = item;
        _repo = repo;
        _isCompleted = item.IsCompleted;
    }

    public string Name => Item.Name;
    public decimal PlannedAmount => Item.PlannedAmount;
    public string StatusLabel => IsCompleted ? "Spenderat" : "Planerad";

    // What the item actually cost: ActualAmount when spent, PlannedAmount when still planned
    public decimal EffectiveAmount => IsCompleted ? (Item.ActualAmount ?? Item.PlannedAmount) : Item.PlannedAmount;
    public string AmountDisplay => FormatKr(EffectiveAmount);

    // Variance vs original estimate (only shown when completed with a different actual amount)
    public bool HasVariance => IsCompleted && Item.ActualAmount.HasValue && Item.ActualAmount.Value != Item.PlannedAmount;
    public decimal Variance => (Item.ActualAmount ?? Item.PlannedAmount) - Item.PlannedAmount;
    public string VarianceLabel => HasVariance ? FormatVariance(Variance) : "";
    public bool VarianceSaved => HasVariance && Variance < 0; // under budget = green

    // Clicking "Planerad" → open inline actual-amount editor
    // Clicking "Spenderat" → revert to planned (clears actual amount)
    [RelayCommand]
    private void ToggleBadge()
    {
        if (IsCompleted)
        {
            Item.IsCompleted = false;
            Item.ActualAmount = null;
            IsCompleted = false;
            RefreshDisplay();
            _ = _repo.UpdateAsync(Item);
        }
        else
        {
            ActualEditText = Item.PlannedAmount.ToString("F0", CultureInfo.InvariantCulture);
            IsEditingActual = true;
        }
    }

    [RelayCommand]
    private void ConfirmActual()
    {
        decimal actual = Item.PlannedAmount;
        if (decimal.TryParse(
            ActualEditText.Replace(" ", "").Replace(",", "."),
            NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) && parsed >= 0)
            actual = parsed;

        Item.ActualAmount = actual;
        Item.IsCompleted = true;
        IsCompleted = true;
        IsEditingActual = false;

        RefreshDisplay();
        _ = _repo.UpdateAsync(Item);
    }

    [RelayCommand]
    private void CancelActual() => IsEditingActual = false;

    private bool CanEditPlanned => !IsCompleted;

    [RelayCommand(CanExecute = nameof(CanEditPlanned))]
    private void EditPlannedAmount()
    {
        PlannedEditText = Item.PlannedAmount.ToString("F0", CultureInfo.InvariantCulture);
        IsEditingPlanned = true;
    }

    [RelayCommand]
    private void ConfirmPlannedAmount()
    {
        if (decimal.TryParse(
            PlannedEditText.Replace(" ", "").Replace(",", "."),
            NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) && parsed >= 0)
            Item.PlannedAmount = parsed;

        IsEditingPlanned = false;
        RefreshDisplay();
        OnPropertyChanged(nameof(PlannedAmount));
        _ = _repo.UpdateAsync(Item);
    }

    [RelayCommand]
    private void CancelPlannedAmount() => IsEditingPlanned = false;

    [RelayCommand]
    private void EditNote()
    {
        NoteEditText = Item.Notes ?? "";
        IsEditingNote = true;
    }

    [RelayCommand]
    private void SaveNote()
    {
        var trimmed = NoteEditText.Trim();
        Item.Notes = trimmed.Length > 0 ? trimmed : null;
        IsEditingNote = false;
        OnPropertyChanged(nameof(HasNote));
        OnPropertyChanged(nameof(NotePreview));
        _ = _repo.UpdateAsync(Item);
    }

    [RelayCommand]
    private void CancelNote() => IsEditingNote = false;

    private void RefreshDisplay()
    {
        OnPropertyChanged(nameof(StatusLabel));
        OnPropertyChanged(nameof(EffectiveAmount));
        OnPropertyChanged(nameof(AmountDisplay));
        OnPropertyChanged(nameof(HasVariance));
        OnPropertyChanged(nameof(Variance));
        OnPropertyChanged(nameof(VarianceLabel));
        OnPropertyChanged(nameof(VarianceSaved));
    }

    private static string FormatKr(decimal value)
        => value.ToString("N0", new CultureInfo("sv-SE")) + " kr";

    private static string FormatVariance(decimal diff)
    {
        string sign = diff < 0 ? "−" : "+";
        return sign + Math.Abs(diff).ToString("N0", new CultureInfo("sv-SE")) + " kr";
    }
}
