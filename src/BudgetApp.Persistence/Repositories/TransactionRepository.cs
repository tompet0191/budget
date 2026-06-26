using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Persistence.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly AppDbContext _db;

    public TransactionRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<Transaction>> GetByProjectAsync(int projectId, int? month = null, int? year = null)
    {
        var query = _db.Transactions.Where(t => t.ProjectId == projectId);

        if (month.HasValue && year.HasValue)
            query = query.Where(t => t.Date.Month == month.Value && t.Date.Year == year.Value);

        return await query.OrderByDescending(t => t.Date).ToListAsync();
    }

    public async Task<Transaction> AddAsync(Transaction transaction)
    {
        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();
        return transaction;
    }

    public async Task UpdateAsync(Transaction transaction)
    {
        _db.Transactions.Update(transaction);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var transaction = await _db.Transactions.FindAsync(id);
        if (transaction is not null)
        {
            _db.Transactions.Remove(transaction);
            await _db.SaveChangesAsync();
        }
    }
}
