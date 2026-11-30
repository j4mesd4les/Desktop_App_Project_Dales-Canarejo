using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Desktop.ViewModels;
using EquipmentBorrowing.Desktop.Views;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Desktop;

public partial class App : Avalonia.Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Check the setting BEFORE building anything that needs the
            // database. EF Core reads the connection string while the first
            // repository is created, so a missing setting would otherwise
            // crash the app before any window can explain the problem.
            if (!DatabaseLocation.IsConfigured)
            {
                desktop.MainWindow = new ConfigurationErrorWindow();
                base.OnFrameworkInitializationCompleted();
                return;
            }

            var services = new ServiceCollection();

            services.AddPersistence();

            services.AddTransient<BorrowEquipmentService>();
            services.AddTransient<ReturnEquipmentService>();
            services.AddTransient<BorrowingQueryService>();
            services.AddTransient<StudentManagementService>();
            services.AddTransient<EquipmentManagementService>();

            services.AddTransient<EquipmentViewModel>();
            services.AddTransient<BorrowingsViewModel>();
            services.AddTransient<StudentManagementViewModel>();
            services.AddTransient<EquipmentManagementViewModel>();
            services.AddTransient<MainViewModel>();

            var serviceProvider = services.BuildServiceProvider();
            var mainViewModel = serviceProvider.GetRequiredService<MainViewModel>();

            // Create the window first so it always appears,
            // then load the database in the background.
            desktop.MainWindow = new MainWindow
            {
                DataContext = mainViewModel
            };

            _ = StartDatabaseAsync(serviceProvider, mainViewModel);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static async Task StartDatabaseAsync(
        IServiceProvider serviceProvider,
        MainViewModel mainViewModel)
    {
        try
        {
            await serviceProvider.InitializeDatabaseAsync();
            await mainViewModel.EquipmentView.LoadEquipmentAsync();
            await mainViewModel.EquipmentView.LoadStudentsAsync();
            await mainViewModel.BorrowingsView.LoadBorrowingsAsync();
        }
        catch (Exception)
        {
            mainViewModel.EquipmentView.Message =
                "Could not connect to the database. Check that PostgreSQL is running, then press Refresh. If that does not work, check the connection string and restart the app.";
            mainViewModel.EquipmentView.IsError = true;
        }
    }
}