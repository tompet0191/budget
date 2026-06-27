namespace BudgetApp.Core.Interfaces;

public interface IMonthlySkipRepository
{
    Task<HashSet<int>> GetSkippedIdsAsync(int year, int month);
    Task SkipAsync(int recurringItemId, int year, int month);
    Task UnskipAsync(int recurringItemId, int year, int month);
}
