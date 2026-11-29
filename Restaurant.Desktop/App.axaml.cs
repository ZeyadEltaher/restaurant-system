using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Restaurant.DAL.Context;
using Restaurant.DAL.Database;
using Restaurant.Desktop.Infrastructure;
using Restaurant.Desktop.ViewModels;
using Restaurant.Desktop.Views;

namespace Restaurant.Desktop;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;
    private IServiceScope? _appScope;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = new ServiceCollection();

            services.AddRestaurantServices();
            services.AddTransient<MainViewModel>();

            _serviceProvider = services.BuildServiceProvider();
            _appScope = _serviceProvider.CreateScope();

            var mainViewModel = _appScope.ServiceProvider
                .GetRequiredService<MainViewModel>();

            var mainWindow = new MainWindow
            {
                DataContext = mainViewModel
            };

            mainWindow.Opened += async (_, _) =>
            {
                try
                {
                    var database = _appScope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    var databasePath = RestaurantDatabasePath.GetPath();
                    RestaurantDatabaseBackup.CreateStartupBackup(databasePath);
                    await database.Database.MigrateAsync();

                    await mainViewModel.Ingredients.LoadAsync();
                    await mainViewModel.Units.LoadAsync();
                    await mainViewModel.Inventory.LoadAsync();
                }
                catch (Exception ex)
                {
                    mainViewModel.StartupError =
                        $"The local database could not be initialized. {ex.Message}";
                }
            };

            desktop.MainWindow = mainWindow;

            desktop.Exit += (_, _) =>
            {
                mainViewModel.Dispose();
                _appScope.Dispose();
                _serviceProvider.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
