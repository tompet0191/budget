using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Services;
using BudgetApp.Persistence.Data;
using BudgetApp.Persistence.Repositories;
using BudgetApp.UI.ViewModels;
using MaterialDesignThemes.Wpf;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace BudgetApp.UI;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ApplyBrandTheme();

        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();
        // Add InitialCapAmount column to existing DBs (fresh DBs already have it via EnsureCreated).
        // TEXT without NULL is valid SQLite — the column is implicitly nullable.
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Projects ADD COLUMN InitialCapAmount TEXT"); }
        catch { /* duplicate column in fresh DBs — safe to ignore */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE BudgetItems ADD COLUMN ActualAmount TEXT"); }
        catch { /* duplicate column in fresh DBs — safe to ignore */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE BudgetItems ADD COLUMN Notes TEXT"); }
        catch { /* duplicate column in fresh DBs — safe to ignore */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Projects ADD COLUMN IsCompleted INTEGER DEFAULT 0"); }
        catch { /* duplicate column in fresh DBs — safe to ignore */ }
    }

    private static void ApplyBrandTheme()
    {
        var helper = new PaletteHelper();
        var theme = helper.GetTheme();
        // Forest green primary, copper secondary — matches the mockup palette
        theme.SetPrimaryColor(Color.FromRgb(0x2D, 0x6E, 0x47));
        theme.SetSecondaryColor(Color.FromRgb(0xC0, 0x7A, 0x2E));
        theme.SetBaseTheme(BaseTheme.Light);
        helper.SetTheme(theme);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        var dbPath = AppDbContextFactory.GetDbPath();
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

        services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));

        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IBudgetItemRepository, BudgetItemRepository>();

        services.AddSingleton<ExportService>();

        services.AddTransient<Shell.MainViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<MonthlyBudgetViewModel>();
        services.AddTransient<ProjectBudgetViewModel>();
        services.AddTransient<ArchivedProjectsViewModel>();
    }
}
