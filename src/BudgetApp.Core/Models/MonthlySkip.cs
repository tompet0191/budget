namespace BudgetApp.Core.Models;

public class MonthlySkip
{
    public int Id { get; set; }
    public int RecurringItemId { get; set; }
    public RecurringItem? RecurringItem { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
}
