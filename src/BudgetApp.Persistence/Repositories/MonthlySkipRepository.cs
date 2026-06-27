using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Persistence.Repositories;

public class MonthlySkipRepository : IMonthlySkipRepository
{
    private readonly AppDbContext _db;
    public MonthlySkipRepository(AppDbContext db) => _db = db;

    public async Task<HashSet<int>> GetSkippedIdsAsync(int year, int month)
    {
        var ids = await _db.MonthlySkips
            .Where(s => s.Year == year && s.Month == month)
            .Select(s => s.RecurringItemId)
            .ToListAsync();
        return [.. ids];
    }

    public async Task SkipAsync(int recurringItemId, int year, int month)
    {
        var exists = await _db.MonthlySkips.AnyAsync(s =>
            s.RecurringItemId == recurringItemId && s.Year == year && s.Month == month);
        if (!exists)
        {
            _db.MonthlySkips.Add(new MonthlySkip
            {
                RecurringItemId = recurringItemId,
                Year = year,
                Month = month
            });
            await _db.SaveChangesAsync();
        }
    }

    public async Task UnskipAsync(int recurringItemId, int year, int month)
    {
        var existing = await _db.MonthlySkips.FirstOrDefaultAsync(s =>
            s.RecurringItemId == recurringItemId && s.Year == year && s.Month == month);
        if (existing is not null)
        {
            _db.MonthlySkips.Remove(existing);
            await _db.SaveChangesAsync();
        }
    }
}
