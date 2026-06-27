using BudgetApp.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Persistence.Data;

public class AppDbContext : DbContext
{
    public DbSet<BudgetProject> Projects => Set<BudgetProject>();
    public DbSet<BudgetCategory> Categories => Set<BudgetCategory>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<BudgetItem> BudgetItems => Set<BudgetItem>();
    public DbSet<RecurringItem> RecurringItems => Set<RecurringItem>();
    public DbSet<MonthlyActual> MonthlyActuals => Set<MonthlyActual>();
    public DbSet<MonthlyEntry> MonthlyEntries => Set<MonthlyEntry>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<MonthlySkip> MonthlySkips => Set<MonthlySkip>();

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

        modelBuilder.Entity<RecurringItem>()
            .HasMany(r => r.Actuals).WithOne(a => a.RecurringItem)
            .HasForeignKey(a => a.RecurringItemId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RecurringItem>()
            .HasMany(r => r.Skips).WithOne(s => s.RecurringItem)
            .HasForeignKey(s => s.RecurringItemId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ExpenseCategory>()
            .HasMany(c => c.RecurringItems).WithOne(r => r.Category)
            .HasForeignKey(r => r.CategoryId).OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ExpenseCategory>()
            .HasMany(c => c.MonthlyEntries).WithOne(e => e.Category)
            .HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.SetNull);
    }
}
