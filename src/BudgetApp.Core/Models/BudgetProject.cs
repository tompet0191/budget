namespace BudgetApp.Core.Models;

public enum ProjectType { Monthly = 0, OneTime = 1 }

public class BudgetProject
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ProjectType Type { get; set; }
    public bool IsArchived { get; set; }
    public bool IsCompleted { get; set; }

    public decimal? TotalCapAmount { get; set; }
    public decimal? InitialCapAmount { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    public ICollection<BudgetCategory> Categories { get; set; } = new List<BudgetCategory>();
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<BudgetItem> BudgetItems { get; set; } = new List<BudgetItem>();
}
