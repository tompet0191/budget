using BudgetApp.Core.Models;

namespace BudgetApp.Core.Interfaces;

public interface IBudgetItemRepository
{
    Task<IReadOnlyList<BudgetItem>> GetByProjectAsync(int projectId);
    Task<BudgetItem> AddAsync(BudgetItem item);
    Task UpdateAsync(BudgetItem item);
    Task DeleteAsync(int id);
}
