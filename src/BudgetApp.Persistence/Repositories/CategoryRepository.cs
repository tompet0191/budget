using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Persistence.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _db;

    public CategoryRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<BudgetCategory>> GetByProjectAsync(int projectId, int? month = null, int? year = null)
    {
        var query = _db.Categories.Where(c => c.ProjectId == projectId);

        if (month.HasValue && year.HasValue)
            query = query.Where(c =>
                (c.Month == null && c.Year == null) ||
                (c.Month == month.Value && c.Year == year.Value));

        return await query.OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToListAsync();
    }

    public async Task<BudgetCategory> AddAsync(BudgetCategory category)
    {
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return category;
    }

    public async Task UpdateAsync(BudgetCategory category)
    {
        _db.Categories.Update(category);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is not null)
        {
            _db.Categories.Remove(category);
            await _db.SaveChangesAsync();
        }
    }
}
