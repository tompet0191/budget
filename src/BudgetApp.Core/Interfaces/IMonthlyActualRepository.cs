using BudgetApp.Core.Models;

namespace BudgetApp.Core.Interfaces;

public interface IMonthlyActualRepository
{
    Task<IReadOnlyList<MonthlyActual>> GetByMonthAsync(int year, int month);
    Task<MonthlyActual> UpsertAsync(int recurringItemId, int year, int month, decimal amount);
    Task ClearActualAsync(int recurringItemId, int year, int month);
}
