using BudgetApp.Core.Models;

namespace BudgetApp.Core.Interfaces;

public interface IExpenseCategoryRepository
{
    Task<IReadOnlyList<ExpenseCategory>> GetAllAsync();
    Task<ExpenseCategory> AddAsync(ExpenseCategory category);
    Task UpdateAsync(ExpenseCategory category);
    Task DeleteAsync(int id);
}
