using BudgetApp.Core.Interfaces;
using BudgetApp.Core.Models;
using BudgetApp.UI.Dialogs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MaterialDesignThemes.Wpf;
using System.Collections.ObjectModel;

namespace BudgetApp.UI.ViewModels;

public partial class ArchivedProjectsViewModel : ObservableObject
{
    private readonly IProjectRepository _repo;

    [ObservableProperty] private ObservableCollection<BudgetProject> _projects = [];
    [ObservableProperty] private bool _isLoading;

    public bool HasNoProjects => Projects.Count == 0 && !IsLoading;

    // Set by MainViewModel after DI resolution so the sidebar refreshes on restore/delete.
    public Func<Task>? OnProjectListChanged { get; set; }

    public ArchivedProjectsViewModel(IProjectRepository repo) => _repo = repo;

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var list = await _repo.GetArchivedAsync();
            Projects.Clear();
            foreach (var p in list)
                Projects.Add(p);
        }
        finally
        {
            IsLoading = false;
            OnPropertyChanged(nameof(HasNoProjects));
        }
    }

    partial void OnIsLoadingChanged(bool value) => OnPropertyChanged(nameof(HasNoProjects));

    [RelayCommand]
    private async Task RestoreProject(BudgetProject project)
    {
        project.IsArchived = false;
        await _repo.UpdateAsync(project);
        Projects.Remove(project);
        OnPropertyChanged(nameof(HasNoProjects));
        if (OnProjectListChanged is not null)
            await OnProjectListChanged();
    }

    [RelayCommand]
    private async Task DeleteProject(BudgetProject project)
    {
        var result = await DialogHost.Show(new ConfirmDeleteDialog(project.Name), "RootDialog");
        if (result as string != "confirmed") return;

        await _repo.DeleteAsync(project.Id);
        Projects.Remove(project);
        OnPropertyChanged(nameof(HasNoProjects));
    }
}
