using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Persistence.Repositories;

public class ProjectRepository : IProjectRepository
{
    private readonly AppDbContext _db;

    public ProjectRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<BudgetProject>> GetAllAsync()
        => await _db.Projects.AsNoTracking().Where(p => !p.IsArchived).OrderBy(p => p.Name).ToListAsync();

    public async Task<IReadOnlyList<BudgetProject>> GetArchivedAsync()
        => await _db.Projects.AsNoTracking().Where(p => p.IsArchived).OrderBy(p => p.Name).ToListAsync();

    public async Task<BudgetProject?> GetByIdAsync(int id)
        => await _db.Projects
            .Include(p => p.Categories)
            .Include(p => p.BudgetItems)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<BudgetProject> AddAsync(BudgetProject project)
    {
        _db.Projects.Add(project);
        await _db.SaveChangesAsync();
        return project;
    }

    public async Task UpdateAsync(BudgetProject project)
    {
        // Detach any stale tracked instance so FindAsync always goes to the DB.
        // Without this, a root-scope entity archived then externally restored would
        // still appear as IsArchived=true in the change tracker, causing SetValues
        // to detect no change and emit no UPDATE.
        var stale = _db.ChangeTracker.Entries<BudgetProject>()
            .FirstOrDefault(e => e.Entity.Id == project.Id);
        if (stale is not null)
            stale.State = EntityState.Detached;

        var existing = await _db.Projects.FindAsync(project.Id);
        if (existing is not null)
            _db.Entry(existing).CurrentValues.SetValues(project);
        else
            _db.Projects.Update(project);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var project = await _db.Projects.FindAsync(id);
        if (project is not null)
        {
            _db.Projects.Remove(project);
            await _db.SaveChangesAsync();
        }
    }
}
