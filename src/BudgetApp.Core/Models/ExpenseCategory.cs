namespace BudgetApp.Core.Models;

public class ExpenseCategory
{
    // Sentinel used in ComboBox pickers to represent "no category selected"
    public static readonly ExpenseCategory None = new() { Id = 0, Name = "— Ingen —" };

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;

    public ICollection<RecurringItem> RecurringItems { get; set; } = new List<RecurringItem>();
    public ICollection<MonthlyEntry> MonthlyEntries { get; set; } = new List<MonthlyEntry>();
}
