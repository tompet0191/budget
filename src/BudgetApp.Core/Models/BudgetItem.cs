namespace BudgetApp.Core.Models;

public class BudgetItem
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int? CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal PlannedAmount { get; set; }
    public decimal? ActualAmount { get; set; }
    public bool IsCompleted { get; set; }
    public int SortOrder { get; set; }
    public string? Notes { get; set; }

    public BudgetProject Project { get; set; } = null!;
    public BudgetCategory? Category { get; set; }
}
