using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Persistence.Repositories;

public class ExpenseCategoryRepository : IExpenseCategoryRepository
{
    private readonly AppDbContext _db;

    public ExpenseCategoryRepository(AppDbContext db) => _db = db;

    private static readonly string[] Palette =
    [
        "#4A90D9", "#E07B39", "#C94B4B", "#8B6BAE", "#3A9B8F",
        "#D4A428", "#D1627E", "#6B8E6B", "#8B7355", "#5B7FA6"
    ];

    public async Task<IReadOnlyList<ExpenseCategory>> GetAllAsync()
    {
        var cats = await _db.ExpenseCategories.OrderBy(c => c.Name).ToListAsync();
        bool anyUpdated = false;
        for (int i = 0; i < cats.Count; i++)
        {
            if (string.IsNullOrEmpty(cats[i].Color))
            {
                cats[i].Color = Palette[i % Palette.Length];
                anyUpdated = true;
            }
        }
        if (anyUpdated) await _db.SaveChangesAsync();
        return cats;
    }

    public async Task<ExpenseCategory> AddAsync(ExpenseCategory category)
    {
        if (string.IsNullOrEmpty(category.Color))
        {
            var count = await _db.ExpenseCategories.CountAsync();
            category.Color = Palette[count % Palette.Length];
        }
        _db.ExpenseCategories.Add(category);
        await _db.SaveChangesAsync();
        return category;
    }

    public async Task UpdateAsync(ExpenseCategory category)
    {
        _db.ExpenseCategories.Update(category);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        // Null out FK on related items before removing so no orphaned references remain
        await _db.RecurringItems
            .Where(r => r.CategoryId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.CategoryId, (int?)null));
        await _db.MonthlyEntries
            .Where(e => e.CategoryId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.CategoryId, (int?)null));

        var cat = await _db.ExpenseCategories.FindAsync(id);
        if (cat is not null)
        {
            _db.ExpenseCategories.Remove(cat);
            await _db.SaveChangesAsync();
        }
    }
}
