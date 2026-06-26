using BudgetApp.UI.Shell;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace BudgetApp.UI.Shell;

public partial class MainWindow : Window
{
    private readonly IServiceScope _rootScope;

    public MainWindow()
    {
        InitializeComponent();
        _rootScope = App.Services.CreateScope();
        var vm = _rootScope.ServiceProvider.GetRequiredService<MainViewModel>();
        DataContext = vm;
        _ = vm.InitializeAsync();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _rootScope.Dispose();
    }
}
