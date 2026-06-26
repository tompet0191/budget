using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Persistence.Repositories;

public class BudgetItemRepository : IBudgetItemRepository
{
    private readonly AppDbContext _db;

    public BudgetItemRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<BudgetItem>> GetByProjectAsync(int projectId)
        => await _db.BudgetItems
            .Where(i => i.ProjectId == projectId)
            .OrderBy(i => i.SortOrder).ThenBy(i => i.Name)
            .ToListAsync();

    public async Task<BudgetItem> AddAsync(BudgetItem item)
    {
        _db.BudgetItems.Add(item);
        await _db.SaveChangesAsync();
        return item;
    }

    public async Task UpdateAsync(BudgetItem item)
    {
        _db.BudgetItems.Update(item);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var item = await _db.BudgetItems.FindAsync(id);
        if (item is not null)
        {
            _db.BudgetItems.Remove(item);
            await _db.SaveChangesAsync();
        }
    }
}
