using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Persistence.Repositories;

public class RecurringItemRepository : IRecurringItemRepository
{
    private readonly AppDbContext _db;

    public RecurringItemRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<RecurringItem>> GetAllAsync()
        => await _db.RecurringItems
            .Include(r => r.Category)
            .OrderBy(r => r.Kind).ThenBy(r => r.Name)
            .ToListAsync();

    public async Task<RecurringItem> AddAsync(RecurringItem item)
    {
        _db.RecurringItems.Add(item);
        await _db.SaveChangesAsync();
        return item;
    }

    public async Task UpdateAsync(RecurringItem item)
    {
        _db.RecurringItems.Update(item);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var item = await _db.RecurringItems.FindAsync(id);
        if (item is not null)
        {
            _db.RecurringItems.Remove(item);
            await _db.SaveChangesAsync();
        }
    }
}
