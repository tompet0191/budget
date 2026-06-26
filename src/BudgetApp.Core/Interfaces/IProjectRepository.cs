using BudgetApp.Core.Models;

namespace BudgetApp.Core.Interfaces;

public interface IProjectRepository
{
    Task<IReadOnlyList<BudgetProject>> GetAllAsync();
    Task<IReadOnlyList<BudgetProject>> GetArchivedAsync();
    Task<BudgetProject?> GetByIdAsync(int id);
    Task<BudgetProject> AddAsync(BudgetProject project);
    Task UpdateAsync(BudgetProject project);
    Task DeleteAsync(int id);
}
