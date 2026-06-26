using BudgetApp.Core.Models;

namespace BudgetApp.Core.Interfaces;

public interface ITransactionRepository
{
    Task<IReadOnlyList<Transaction>> GetByProjectAsync(int projectId, int? month = null, int? year = null);
    Task<Transaction> AddAsync(Transaction transaction);
    Task UpdateAsync(Transaction transaction);
    Task DeleteAsync(int id);
}
