namespace BudgetApp.Core.Models;

public class RecurringItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public CategoryKind Kind { get; set; }
    public decimal DefaultAmount { get; set; }
    public int FrequencyMonths { get; set; } = 1;
    public int StartYear { get; set; }
    public int StartMonth { get; set; }
    public int? EndYear { get; set; }
    public int? EndMonth { get; set; }

    public int? CategoryId { get; set; }
    public ExpenseCategory? Category { get; set; }

    public ICollection<MonthlyActual> Actuals { get; set; } = new List<MonthlyActual>();
    public ICollection<MonthlySkip> Skips { get; set; } = new List<MonthlySkip>();

    public bool AppliesTo(int year, int month)
    {
        int monthsSinceStart = (year - StartYear) * 12 + (month - StartMonth);
        if (monthsSinceStart < 0 || monthsSinceStart % FrequencyMonths != 0) return false;
        if (EndYear.HasValue && (year > EndYear.Value || (year == EndYear.Value && month > EndMonth!.Value))) return false;
        return true;
    }

    public string FrequencyLabel => FrequencyMonths switch
    {
        1  => "Varje månad",
        2  => "Varannan månad",
        3  => "Var 3:e månad",
        4  => "Var 4:e månad",
        6  => "Var 6:e månad",
        12 => "Varje år",
        _  => $"Var {FrequencyMonths}:e månad"
    };
}
