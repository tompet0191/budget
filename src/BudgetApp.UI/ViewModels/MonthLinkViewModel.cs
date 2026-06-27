namespace BudgetApp.UI.ViewModels;

public class MonthLinkViewModel
{
    public int Year { get; init; }
    public int Month { get; init; }
    public string Label { get; init; } = "";
    public bool IsCurrent { get; init; }
    public bool IsPinned { get; init; }
}
