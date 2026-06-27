using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.UI.Dialogs;
using BudgetApp.UI.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MaterialDesignThemes.Wpf;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Globalization;

namespace BudgetApp.UI.Shell;

public enum SidebarTab { Months, Projects }

public partial class MainViewModel : ObservableObject
{
    private readonly IServiceProvider _services;
    private readonly IProjectRepository _projectRepo;
    private IServiceScope? _viewScope;
    private static readonly CultureInfo Swedish = new("sv-SE");

    [ObservableProperty] private ObservableObject? _currentView;
    [ObservableProperty] private ObservableCollection<MonthLinkViewModel> _recentMonths = [];
    [ObservableProperty] private ObservableCollection<BudgetProject> _oneTimeProjects = [];
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsMonthsTab), nameof(IsProjectsTab))]
    private SidebarTab _activeSidebarTab = SidebarTab.Months;
    [ObservableProperty] private BudgetProject? _selectedProject;
    [ObservableProperty] private MonthLinkViewModel? _selectedMonth;

    public bool IsMonthsTab => ActiveSidebarTab == SidebarTab.Months;
    public bool IsProjectsTab => ActiveSidebarTab == SidebarTab.Projects;

    public MainViewModel(IServiceProvider services, IProjectRepository projectRepo)
    {
        _services = services;
        _projectRepo = projectRepo;
    }

    public async Task InitializeAsync()
    {
        BuildRecentMonths();
        await RefreshProjectListAsync();
        NavigateToDashboard();
    }

    private void BuildRecentMonths()
    {
        RecentMonths.Clear();
        var now = DateTime.Now;
        var start = new DateTime(2026, 5, 1);
        var dt = new DateTime(now.Year, now.Month, 1);
        while (dt >= start)
        {
            RecentMonths.Add(new MonthLinkViewModel
            {
                Year = dt.Year,
                Month = dt.Month,
                Label = Swedish.TextInfo.ToTitleCase(dt.ToString("MMMM yyyy", Swedish)),
                IsCurrent = dt.Year == now.Year && dt.Month == now.Month,
            });
            dt = dt.AddMonths(-1);
        }
        SelectedMonth = RecentMonths.FirstOrDefault(m => m.IsCurrent) ?? RecentMonths[0];
    }

    private void AddPinnedMonthInList(int year, int month)
    {
        if (RecentMonths.Any(r => r.Year == year && r.Month == month)) return;
        var label = Swedish.TextInfo.ToTitleCase(
            new DateTime(year, month, 1).ToString("MMMM yyyy", Swedish));
        var link = new MonthLinkViewModel { Year = year, Month = month, Label = label, IsPinned = true };
        // Insert newest-first
        int at = 0;
        while (at < RecentMonths.Count)
        {
            var r = RecentMonths[at];
            if (r.Year < year || (r.Year == year && r.Month < month)) break;
            at++;
        }
        RecentMonths.Insert(at, link);
        SelectedMonth = link;
    }

    [RelayCommand]
    private void RemovePinnedMonth(MonthLinkViewModel link)
    {
        RecentMonths.Remove(link);
        if (SelectedMonth == link)
            SelectedMonth = RecentMonths.FirstOrDefault(m => m.IsCurrent);
        if (CurrentView is MonthlyBudgetViewModel vm
            && vm.SelectedYear == link.Year && vm.SelectedMonth == link.Month)
            vm.IsPinned = false;
    }

    public async Task RefreshProjectListAsync()
    {
        var projects = await _projectRepo.GetAllAsync();
        OneTimeProjects.Clear();
        foreach (var p in projects.Where(p => p.Type == ProjectType.OneTime))
            OneTimeProjects.Add(p);
    }

    [RelayCommand]
    private void NavigateToDashboard()
    {
        var scope = NewScope();
        var vm = scope.ServiceProvider.GetRequiredService<DashboardViewModel>();
        _ = vm.LoadAsync();
        CurrentView = vm;
        SelectedProject = null;
        SelectedMonth = null;
    }

    [RelayCommand]
    private void NavigateToMonth(MonthLinkViewModel link)
    {
        SelectedMonth = link;
        SelectedProject = null;
        var scope = NewScope();
        var vm = scope.ServiceProvider.GetRequiredService<MonthlyBudgetViewModel>();
        vm.SetMonth(link.Year, link.Month);
        vm.IsPinned = link.IsPinned;
        vm.GetIsPinned = (y, m) => RecentMonths.Any(r => r.Year == y && r.Month == m && r.IsPinned);
        vm.OnMonthNavigated = (y, m) =>
            SelectedMonth = RecentMonths.FirstOrDefault(r => r.Year == y && r.Month == m);
        vm.OnPinChanged = (y, m, pinned) =>
        {
            if (pinned) AddPinnedMonthInList(y, m);
            else
            {
                var existing = RecentMonths.FirstOrDefault(r => r.Year == y && r.Month == m);
                if (existing is not null) RecentMonths.Remove(existing);
            }
        };
        _ = vm.LoadAsync();
        CurrentView = vm;
    }

    [RelayCommand]
    private void NavigateToProject(BudgetProject project)
    {
        SelectedProject = project;
        SelectedMonth = null;
        var scope = NewScope();
        var vm = scope.ServiceProvider.GetRequiredService<ProjectBudgetViewModel>();
        vm.SetProject(project);
        vm.OnProjectStatusChanged = RefreshProjectListAsync;
        _ = vm.LoadAsync();
        CurrentView = vm;
    }

    [RelayCommand]
    private void NavigateToCurrentMonth()
    {
        var now = DateTime.Now;
        var link = RecentMonths.FirstOrDefault(m => m.Year == now.Year && m.Month == now.Month)
                   ?? new MonthLinkViewModel { Year = now.Year, Month = now.Month,
                       Label = Swedish.TextInfo.ToTitleCase(now.ToString("MMMM yyyy", Swedish)),
                       IsCurrent = true };
        NavigateToMonth(link);
    }

    [RelayCommand]
    private void NavigateToRecurring()
    {
        var scope = NewScope();
        var vm = scope.ServiceProvider.GetRequiredService<RecurringItemsViewModel>();
        _ = vm.LoadAsync();
        CurrentView = vm;
        SelectedProject = null;
        SelectedMonth = null;
    }

    [RelayCommand]
    private void NavigateToArchived()
    {
        var scope = NewScope();
        var vm = scope.ServiceProvider.GetRequiredService<ArchivedProjectsViewModel>();
        vm.OnProjectListChanged = RefreshProjectListAsync;
        _ = vm.LoadAsync();
        CurrentView = vm;
        SelectedProject = null;
        SelectedMonth = null;
    }

    [RelayCommand]
    private async Task ArchiveProject(BudgetProject project)
    {
        project.IsArchived = true;
        await _projectRepo.UpdateAsync(project);

        if (SelectedProject?.Id == project.Id)
            NavigateToDashboard();

        await RefreshProjectListAsync();

        if (CurrentView is DashboardViewModel dashVm)
            await dashVm.LoadAsync();

        if (CurrentView is ArchivedProjectsViewModel archivedVm)
            await archivedVm.LoadAsync();
    }

    [RelayCommand]
    private void SetSidebarTab(string tab)
    {
        ActiveSidebarTab = tab == "Projects" ? SidebarTab.Projects : SidebarTab.Months;
    }

    [RelayCommand]
    private async Task CreateProject()
    {
        var dialog = new NewProjectDialog();
        var result = await DialogHost.Show(dialog, "RootDialog");

        if (result is BudgetProject project)
        {
            var scope = NewScope();
            var repo = scope.ServiceProvider.GetRequiredService<IProjectRepository>();
            var created = await repo.AddAsync(project);
            await RefreshProjectListAsync();
            NavigateToProject(created);
        }
    }

    // Replaces the previous view scope so its DbContext is properly disposed on navigation.
    private IServiceScope NewScope()
    {
        _viewScope?.Dispose();
        _viewScope = _services.CreateScope();
        return _viewScope;
    }
}
