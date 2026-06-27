namespace BudgetApp.Core.Models;

public class MonthlyEntry
{
    public int Id { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public string Description { get; set; } = string.Empty;
    public CategoryKind Kind { get; set; }
    public decimal Amount { get; set; }
    public decimal? ActualAmount { get; set; }
    public int SortOrder { get; set; }
    public int? CategoryId { get; set; }
    public ExpenseCategory? Category { get; set; }
}
