using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Persistence.Repositories;

public class MonthlyEntryRepository : IMonthlyEntryRepository
{
    private readonly AppDbContext _db;

    public MonthlyEntryRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<MonthlyEntry>> GetByMonthAsync(int year, int month)
        => await _db.MonthlyEntries
            .Include(e => e.Category)
            .Where(e => e.Year == year && e.Month == month)
            .OrderBy(e => e.SortOrder).ThenBy(e => e.Id)
            .ToListAsync();

    public async Task<MonthlyEntry> AddAsync(MonthlyEntry entry)
    {
        _db.MonthlyEntries.Add(entry);
        await _db.SaveChangesAsync();
        return entry;
    }

    public async Task UpdateAsync(MonthlyEntry entry)
    {
        _db.MonthlyEntries.Update(entry);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entry = await _db.MonthlyEntries.FindAsync(id);
        if (entry is not null)
        {
            _db.MonthlyEntries.Remove(entry);
            await _db.SaveChangesAsync();
        }
    }
}
