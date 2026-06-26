namespace BudgetApp.Core.Models;

public enum CategoryKind { Income = 0, Expense = 1 }

public class BudgetCategory
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public CategoryKind Kind { get; set; }
    public decimal BudgetedAmount { get; set; }
    public int SortOrder { get; set; }
    public string? IconGlyph { get; set; }
    public string? Color { get; set; }

    // null = applies to all months (monthly budget template)
    public int? Month { get; set; }
    public int? Year { get; set; }

    public BudgetProject Project { get; set; } = null!;
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<BudgetItem> BudgetItems { get; set; } = new List<BudgetItem>();
}
