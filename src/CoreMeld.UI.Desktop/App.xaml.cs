using CoreMeld.BLL;
using CoreMeld.BLL.Logging;
using CoreMeld.Domain.Interfaces.Repositories;
using CoreMeld.UI.Desktop.ViewModels;
using CoreMeld.UI.Desktop.Views;
using DotNetEnv;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Windows;

namespace CoreMeld.UI.Desktop;

public partial class App : Application
{
    private readonly ServiceProvider _serviceProvider;
    private readonly LogShipper _logShipper;

    public App()
    {
        _logShipper = ErrorHandling.Install(this);

        var services = new ServiceCollection();

        var envPath = FindEnvFile();
        if (envPath != null)
            Env.Load(envPath);

        var useFakeData = !string.Equals(
            Environment.GetEnvironmentVariable("USE_FAKE_DATA") ?? Environment.GetEnvironmentVariable("UseFakeData"),
            "false",
            StringComparison.OrdinalIgnoreCase);

        services.AddBusinessLogic(useFakeData);

        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        _serviceProvider = services.BuildServiceProvider();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            // No log repository in demo mode: entries stay in the local file.
            _logShipper.Repository = _serviceProvider.GetService<ILogRepository>();
            _ = Task.Run(_logShipper.FlushAsync);

            _serviceProvider.GetRequiredService<MainWindow>().Show();
        }
        catch (Exception ex)
        {
            AppLog.For<App>().LogCritical(ex, "Application failed to start");
            ErrorHandling.ShowError("Не вдалося запустити програму. Подробиці записано в журнал");
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider.Dispose();
        base.OnExit(e);
    }

    private static string? FindEnvFile()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, ".env");
            if (File.Exists(candidate))
                return candidate;
            dir = dir.Parent;
        }
        return null;
    }
}
