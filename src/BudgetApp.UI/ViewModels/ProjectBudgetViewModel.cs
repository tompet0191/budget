using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.Core.Services;
using BudgetApp.UI.Controls;
using BudgetApp.UI.Dialogs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Media;

namespace BudgetApp.UI.ViewModels;

public partial class ProjectBudgetViewModel : ObservableObject
{
    private readonly IBudgetItemRepository _itemRepo;
    private readonly ITransactionRepository _transactionRepo;
    private readonly IProjectRepository _projectRepo;
    private readonly ExportService _exportService;

    [ObservableProperty] private BudgetProject _project = null!;
    [ObservableProperty] private ObservableCollection<BudgetItemRowViewModel> _items = [];
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _isEditingCap;
    [ObservableProperty] private string _capEditText = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddItemCommand))]
    private string _newItemName = "";

    [ObservableProperty] private string _newItemAmountText = "";

    public ProjectBudgetViewModel(IBudgetItemRepository itemRepo, ITransactionRepository transactionRepo,
        IProjectRepository projectRepo, ExportService exportService)
    {
        _itemRepo = itemRepo;
        _transactionRepo = transactionRepo;
        _projectRepo = projectRepo;
        _exportService = exportService;
    }

    public Func<Task>? OnProjectStatusChanged { get; set; }

    public void SetProject(BudgetProject project) => Project = project;

    public decimal Cap => Project?.TotalCapAmount ?? 0;
    public bool IsProjectCompleted => Project?.IsCompleted ?? false;
    public decimal AmountSpent => Items.Where(i => i.IsCompleted).Sum(i => i.EffectiveAmount);
    public decimal TotalPlanned => Items.Where(i => !i.IsCompleted).Sum(i => i.PlannedAmount);
    public decimal Remaining => Cap - AmountSpent;
    public decimal RemainingAfterPlanned => Remaining - TotalPlanned;
    public string RemainingAfterPlannedLabel => $"({FormatKr(RemainingAfterPlanned)} efter planerat)";
    public double ProgressPercent => Cap > 0 ? Math.Min(1.0, (double)(AmountSpent / Cap)) : 0;
    public double TotalProgressPercent => Cap > 0 ? Math.Min(1.0, (double)((AmountSpent + TotalPlanned) / Cap)) : 0;
    public double PlannedPercent => Cap > 0 ? (double)(TotalPlanned / Cap) : 0;
    // Uncapped — used only for text labels so they show e.g. "200% spenderat" when over budget
    public double ProgressPercentDisplay => Cap > 0 ? (double)(AmountSpent / Cap) : 0;
    public double TotalProgressPercentDisplay => Cap > 0 ? (double)((AmountSpent + TotalPlanned) / Cap) : 0;
    public bool IsOverBudget => Cap > 0 && AmountSpent > Cap;
    public bool IsOverPlanned => Cap > 0 && AmountSpent + TotalPlanned > Cap;
    public bool HasPlanned => TotalPlanned > 0;

    public IReadOnlyList<PieSlice> ChartSlices { get; private set; } = [];
    public IReadOnlyList<PieSlice> AllChartSlices { get; private set; } = [];
    public string ChartCenterLabel { get; private set; } = "";

    private const int ChartSliceCap = 6;

    private static readonly Brush[] s_palette = CreatePalette();
    private static readonly Brush s_ovrigaBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x9A, 0x9D, 0x98)));
    private static readonly Brush s_remainBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xEA, 0xF3, 0xEE)));

    private static Brush[] CreatePalette()
    {
        Brush[] p = [
            new SolidColorBrush(Color.FromRgb(0x2D, 0x6E, 0x47)),
            new SolidColorBrush(Color.FromRgb(0xC0, 0x7A, 0x2E)),
            new SolidColorBrush(Color.FromRgb(0x4A, 0x9E, 0x7F)),
            new SolidColorBrush(Color.FromRgb(0x5B, 0x8D, 0xC8)),
            new SolidColorBrush(Color.FromRgb(0x7B, 0x6F, 0xAB)),
            new SolidColorBrush(Color.FromRgb(0xD4, 0x86, 0x3A)),
            new SolidColorBrush(Color.FromRgb(0x8B, 0xAD, 0x5E)),
            new SolidColorBrush(Color.FromRgb(0xA6, 0x5A, 0x6A)),
        ];
        foreach (var b in p) ((SolidColorBrush)b).Freeze();
        return p;
    }

    private static Brush Freeze(SolidColorBrush b) { b.Freeze(); return b; }

    // Cap increase indicator
    public bool HasCapIncrease => Project?.InitialCapAmount is not null && Cap > Project.InitialCapAmount;
    public string CapIncreaseLabel => HasCapIncrease
        ? $"+{FormatKr(Cap - Project!.InitialCapAmount!.Value)}"
        : "";

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var items = await _itemRepo.GetByProjectAsync(Project.Id);
            Items.Clear();
            foreach (var item in items)
            {
                var row = new BudgetItemRowViewModel(item, _itemRepo);
                SubscribeToRow(row);
                Items.Add(row);
            }
            RefreshDerivedProps();
        }
        finally { IsLoading = false; }
    }

    private void SubscribeToRow(BudgetItemRowViewModel row)
    {
        row.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(BudgetItemRowViewModel.IsCompleted)
                                or nameof(BudgetItemRowViewModel.PlannedAmount))
                RefreshDerivedProps();
        };
    }

    // ── Add item ───────────────────────────────────────────────────────────────

    private bool CanAddItem => !string.IsNullOrWhiteSpace(NewItemName);

    [RelayCommand(CanExecute = nameof(CanAddItem))]
    private async Task AddItem()
    {
        decimal.TryParse(
            NewItemAmountText.Replace(" ", "").Replace(",", "."),
            NumberStyles.Any, CultureInfo.InvariantCulture,
            out var amount);

        var item = new BudgetItem
        {
            ProjectId = Project.Id,
            Name = NewItemName.Trim(),
            PlannedAmount = amount,
            IsCompleted = false,
            SortOrder = Items.Count
        };

        var created = await _itemRepo.AddAsync(item);
        var row = new BudgetItemRowViewModel(created, _itemRepo);
        SubscribeToRow(row);
        Items.Add(row);

        NewItemName = "";
        NewItemAmountText = "";
        RefreshDerivedProps();
    }

    // ── Delete item ────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task DeleteItem(BudgetItemRowViewModel row)
    {
        await _itemRepo.DeleteAsync(row.Item.Id);
        Items.Remove(row);
        RefreshDerivedProps();
    }

    // ── Edit cap ───────────────────────────────────────────────────────────────

    [RelayCommand]
    private void StartEditCap()
    {
        CapEditText = (Project?.TotalCapAmount ?? 0).ToString("F0", CultureInfo.InvariantCulture);
        IsEditingCap = true;
    }

    [RelayCommand]
    private void CancelEditCap() => IsEditingCap = false;

    [RelayCommand]
    private async Task SaveCapAsync()
    {
        if (!decimal.TryParse(
            CapEditText.Replace(" ", "").Replace(",", "."),
            NumberStyles.Any, CultureInfo.InvariantCulture, out var newCap))
        {
            IsEditingCap = false;
            return;
        }

        // Stamp initial cap if this is the first update
        if (Project.InitialCapAmount is null)
            Project.InitialCapAmount = Project.TotalCapAmount;

        Project.TotalCapAmount = newCap;
        await _projectRepo.UpdateAsync(Project);

        IsEditingCap = false;
        RefreshDerivedProps();
    }

    // ── Complete / reopen ──────────────────────────────────────────────────────

    [RelayCommand]
    private async Task ToggleCompleted()
    {
        Project.IsCompleted = !Project.IsCompleted;
        await _projectRepo.UpdateAsync(Project);
        OnPropertyChanged(nameof(IsProjectCompleted));
        if (OnProjectStatusChanged is not null)
            await OnProjectStatusChanged();
    }

    // ── Chart ──────────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task OpenChart()
    {
        var vm = new BudgetChartDialogViewModel(Project.Name, AllChartSlices, ChartCenterLabel, IsOverBudget);
        await DialogHost.Show(new BudgetChartDialog(vm), "RootDialog");
    }

    private void RefreshChartSlices()
    {
        if (Cap <= 0) { ChartSlices = []; AllChartSlices = []; ChartCenterLabel = ""; return; }

        var ordered = Items
            .Where(i => i.EffectiveAmount > 0)
            .OrderByDescending(i => i.EffectiveAmount)
            .ToList();

        var all = new List<PieSlice>(ordered.Count + 1);
        for (int i = 0; i < ordered.Count; i++)
        {
            var item = ordered[i];
            var fraction = Math.Min(1.0, (double)(item.EffectiveAmount / Cap));
            all.Add(new PieSlice(item.Name, fraction, s_palette[i % s_palette.Length], item.EffectiveAmount));
        }

        var totalUsed = Items.Sum(i => i.EffectiveAmount);
        var remaining = Cap - totalUsed;
        if (remaining > 0)
            all.Add(new PieSlice("Kvar", (double)(remaining / Cap), s_remainBrush, remaining, IsRemainder: true));

        AllChartSlices = all;

        // Push colors back to rows so the DataTemplate can show a matching swatch
        for (int i = 0; i < ordered.Count; i++)
            ordered[i].SliceBrush = s_palette[i % s_palette.Length];
        foreach (var row in Items.Where(i => i.EffectiveAmount <= 0))
            row.SliceBrush = null;

        if (ordered.Count <= ChartSliceCap)
        {
            ChartSlices = AllChartSlices;
        }
        else
        {
            var capped = new List<PieSlice>(ChartSliceCap + 2);
            for (int i = 0; i < ChartSliceCap; i++)
                capped.Add(all[i]);

            var ovrigaAmount = ordered.Skip(ChartSliceCap).Sum(i => i.EffectiveAmount);
            var ovrigaFraction = Math.Min(1.0, (double)(ovrigaAmount / Cap));
            if (ovrigaAmount > 0)
                capped.Add(new PieSlice("Övriga", ovrigaFraction, s_ovrigaBrush, ovrigaAmount));

            if (remaining > 0)
                capped.Add(new PieSlice("Kvar", (double)(remaining / Cap), s_remainBrush, remaining, IsRemainder: true));

            ChartSlices = capped;
        }

        double totalFraction = Cap > 0 ? (double)(totalUsed / Cap) : 0;
        ChartCenterLabel = totalFraction.ToString("P0", CultureInfo.InvariantCulture);
    }

    // ── Export ─────────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task ExportAsync()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "Excel-fil (*.xlsx)|*.xlsx",
            FileName = $"{Project.Name}.xlsx"
        };

        if (dlg.ShowDialog() != true) return;

        var items = await _itemRepo.GetByProjectAsync(Project.Id);
        var transactions = await _transactionRepo.GetByProjectAsync(Project.Id);
        _exportService.ExportOneTime(Project, items, transactions, dlg.FileName);
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    private void RefreshDerivedProps()
    {
        OnPropertyChanged(nameof(Cap));
        OnPropertyChanged(nameof(AmountSpent));
        OnPropertyChanged(nameof(TotalPlanned));
        OnPropertyChanged(nameof(Remaining));
        OnPropertyChanged(nameof(RemainingAfterPlanned));
        OnPropertyChanged(nameof(RemainingAfterPlannedLabel));
        OnPropertyChanged(nameof(ProgressPercent));
        OnPropertyChanged(nameof(TotalProgressPercent));
        OnPropertyChanged(nameof(PlannedPercent));
        OnPropertyChanged(nameof(ProgressPercentDisplay));
        OnPropertyChanged(nameof(TotalProgressPercentDisplay));
        OnPropertyChanged(nameof(IsOverBudget));
        OnPropertyChanged(nameof(IsOverPlanned));
        OnPropertyChanged(nameof(HasPlanned));
        OnPropertyChanged(nameof(HasCapIncrease));
        OnPropertyChanged(nameof(CapIncreaseLabel));
        RefreshChartSlices();
        OnPropertyChanged(nameof(ChartSlices));
        OnPropertyChanged(nameof(AllChartSlices));
        OnPropertyChanged(nameof(ChartCenterLabel));
    }

    private static string FormatKr(decimal value)
        => value.ToString("N0", new CultureInfo("sv-SE")) + " kr";
}
