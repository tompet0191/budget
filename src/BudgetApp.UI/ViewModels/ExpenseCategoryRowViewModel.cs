using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.UI.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Media;

namespace BudgetApp.UI.ViewModels;

public partial class ExpenseCategoryRowViewModel : ObservableObject
{
    private readonly IExpenseCategoryRepository _repo;

    public ExpenseCategory Category { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingName))]
    private bool _isEditingName;

    [ObservableProperty] private string _nameEditText = "";
    [ObservableProperty] private bool _isColorPickerOpen;

    public bool IsShowingName => !IsEditingName;
    public string Name => Category.Name;
    public SolidColorBrush ColorSwatch => ColorHelper.ToBrush(Category.Color);
    public string[] PaletteColors => ColorHelper.Palette;

    public Action? OnDeleted { get; set; }

    public ExpenseCategoryRowViewModel(ExpenseCategory category, IExpenseCategoryRepository repo)
    {
        Category = category;
        _repo = repo;
    }

    [RelayCommand]
    private void ToggleColorPicker() => IsColorPickerOpen = !IsColorPickerOpen;

    [RelayCommand]
    private async Task SetColor(string hex)
    {
        Category.Color = hex;
        await _repo.UpdateAsync(Category);
        OnPropertyChanged(nameof(ColorSwatch));
        IsColorPickerOpen = false;
    }

    [RelayCommand]
    private void EditName()
    {
        NameEditText = Category.Name;
        IsEditingName = true;
    }

    [RelayCommand]
    private async Task ConfirmName()
    {
        var trimmed = NameEditText.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            Category.Name = trimmed;
            await _repo.UpdateAsync(Category);
            OnPropertyChanged(nameof(Name));
        }
        IsEditingName = false;
    }

    [RelayCommand]
    private void CancelName() => IsEditingName = false;

    [RelayCommand]
    private async Task Delete()
    {
        await _repo.DeleteAsync(Category.Id);
        OnDeleted?.Invoke();
    }
}
