namespace BudgetApp.Core.Models;

public class Transaction
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int? CategoryId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public CategoryKind Kind { get; set; }
    public DateTime Date { get; set; }
    public string? Note { get; set; }

    public BudgetProject Project { get; set; } = null!;
    public BudgetCategory? Category { get; set; }
}
