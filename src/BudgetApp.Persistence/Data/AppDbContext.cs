using BudgetApp.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Persistence.Data;

public class AppDbContext : DbContext
{
    public DbSet<BudgetProject> Projects => Set<BudgetProject>();
    public DbSet<BudgetCategory> Categories => Set<BudgetCategory>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<BudgetItem> BudgetItems => Set<BudgetItem>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SQLite maps decimal to REAL by default — use TEXT to avoid floating-point drift in financial sums
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?))
                    property.SetColumnType("TEXT");
            }
        }

        modelBuilder.Entity<BudgetProject>()
            .HasMany(p => p.Categories).WithOne(c => c.Project)
            .HasForeignKey(c => c.ProjectId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BudgetProject>()
            .HasMany(p => p.Transactions).WithOne(t => t.Project)
            .HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BudgetProject>()
            .HasMany(p => p.BudgetItems).WithOne(i => i.Project)
            .HasForeignKey(i => i.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}
