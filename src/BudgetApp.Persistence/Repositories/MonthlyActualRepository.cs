using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Persistence.Repositories;

public class MonthlyActualRepository : IMonthlyActualRepository
{
    private readonly AppDbContext _db;

    public MonthlyActualRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<MonthlyActual>> GetByMonthAsync(int year, int month)
        => await _db.MonthlyActuals
            .Where(a => a.Year == year && a.Month == month)
            .ToListAsync();

    public async Task ClearActualAsync(int recurringItemId, int year, int month)
    {
        var existing = await _db.MonthlyActuals.FirstOrDefaultAsync(a =>
            a.RecurringItemId == recurringItemId && a.Year == year && a.Month == month);
        if (existing is not null)
        {
            _db.MonthlyActuals.Remove(existing);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<MonthlyActual> UpsertAsync(int recurringItemId, int year, int month, decimal amount)
    {
        var existing = await _db.MonthlyActuals.FirstOrDefaultAsync(a =>
            a.RecurringItemId == recurringItemId && a.Year == year && a.Month == month);

        if (existing is not null)
        {
            existing.Amount = amount;
            await _db.SaveChangesAsync();
            return existing;
        }

        var actual = new MonthlyActual
        {
            RecurringItemId = recurringItemId,
            Year = year,
            Month = month,
            Amount = amount
        };
        _db.MonthlyActuals.Add(actual);
        await _db.SaveChangesAsync();
        return actual;
    }
}
