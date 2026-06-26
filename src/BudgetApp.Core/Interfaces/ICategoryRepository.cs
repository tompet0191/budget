using BudgetApp.Core.Models;

namespace BudgetApp.Core.Interfaces;

public interface ICategoryRepository
{
    Task<IReadOnlyList<BudgetCategory>> GetByProjectAsync(int projectId, int? month = null, int? year = null);
    Task<BudgetCategory> AddAsync(BudgetCategory category);
    Task UpdateAsync(BudgetCategory category);
    Task DeleteAsync(int id);
}
