namespace BudgetApp.Core.Models;

public class MonthlyActual
{
    public int Id { get; set; }
    public int RecurringItemId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal Amount { get; set; }

    public RecurringItem RecurringItem { get; set; } = null!;
}
