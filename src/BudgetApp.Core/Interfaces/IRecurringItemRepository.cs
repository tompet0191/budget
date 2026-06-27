using BudgetApp.Core.Models;

namespace BudgetApp.Core.Interfaces;

public interface IRecurringItemRepository
{
    Task<IReadOnlyList<RecurringItem>> GetAllAsync();
    Task<RecurringItem> AddAsync(RecurringItem item);
    Task UpdateAsync(RecurringItem item);
    Task DeleteAsync(int id);
}
