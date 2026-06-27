using BudgetApp.Core.Models;

namespace BudgetApp.Core.Interfaces;

public interface IMonthlyEntryRepository
{
    Task<IReadOnlyList<MonthlyEntry>> GetByMonthAsync(int year, int month);
    Task<MonthlyEntry> AddAsync(MonthlyEntry entry);
    Task UpdateAsync(MonthlyEntry entry);
    Task DeleteAsync(int id);
}
