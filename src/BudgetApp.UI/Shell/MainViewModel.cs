using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.UI.Dialogs;
using BudgetApp.UI.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MaterialDesignThemes.Wpf;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;

namespace BudgetApp.UI.Shell;

public enum SidebarTab { Months, Projects }

public partial class MainViewModel : ObservableObject
{
    private readonly IServiceProvider _services;
    private readonly IProjectRepository _projectRepo;
    private IServiceScope? _viewScope;

    [ObservableProperty] private ObservableObject? _currentView;
    [ObservableProperty] private ObservableCollection<BudgetProject> _monthlyProjects = [];
    [ObservableProperty] private ObservableCollection<BudgetProject> _oneTimeProjects = [];
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsMonthsTab), nameof(IsProjectsTab))]
    private SidebarTab _activeSidebarTab = SidebarTab.Months;
    [ObservableProperty] private BudgetProject? _selectedProject;

    public bool IsMonthsTab => ActiveSidebarTab == SidebarTab.Months;
    public bool IsProjectsTab => ActiveSidebarTab == SidebarTab.Projects;

    public MainViewModel(IServiceProvider services, IProjectRepository projectRepo)
    {
        _services = services;
        _projectRepo = projectRepo;
    }

    public async Task InitializeAsync()
    {
        await RefreshProjectListAsync();
        NavigateToDashboard();
    }

    public async Task RefreshProjectListAsync()
    {
        var projects = await _projectRepo.GetAllAsync();
        MonthlyProjects.Clear();
        OneTimeProjects.Clear();

        foreach (var p in projects)
        {
            if (p.Type == ProjectType.Monthly)
                MonthlyProjects.Add(p);
            else
                OneTimeProjects.Add(p);
        }
    }

    [RelayCommand]
    private void NavigateToDashboard()
    {
        var scope = NewScope();
        var vm = scope.ServiceProvider.GetRequiredService<DashboardViewModel>();
        _ = vm.LoadAsync();
        CurrentView = vm;
        SelectedProject = null;
    }

    [RelayCommand]
    private void NavigateToProject(BudgetProject project)
    {
        SelectedProject = project;
        var scope = NewScope();

        if (project.Type == ProjectType.Monthly)
        {
            var vm = scope.ServiceProvider.GetRequiredService<MonthlyBudgetViewModel>();
            vm.SetProject(project);
            _ = vm.LoadAsync();
            CurrentView = vm;
        }
        else
        {
            var vm = scope.ServiceProvider.GetRequiredService<ProjectBudgetViewModel>();
            vm.SetProject(project);
            vm.OnProjectStatusChanged = RefreshProjectListAsync;
            _ = vm.LoadAsync();
            CurrentView = vm;
        }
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
