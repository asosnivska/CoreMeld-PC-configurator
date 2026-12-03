using CoreMeld.BLL;
using CoreMeld.DAL;
using CoreMeld.DAL.Repositories;
using CoreMeld.UI.Desktop.ViewModels;
using CoreMeld.UI.Desktop.Views;
using DotNetEnv;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CoreMeld.UI.Desktop;

public partial class App : Application
{
    private readonly ServiceProvider _serviceProvider;
    private readonly bool _useFakeData;

    public App()
    {
        EventManager.RegisterClassHandler(
            typeof(TextBox),
            UIElement.PreviewMouseLeftButtonDownEvent,
            new MouseButtonEventHandler(OnTextBoxPreviewMouseDown));

        var services = new ServiceCollection();

        var envPath = FindEnvFile();
        if (envPath != null)
            Env.Load(envPath);

        _useFakeData = !string.Equals(
            Environment.GetEnvironmentVariable("USE_FAKE_DATA") ?? Environment.GetEnvironmentVariable("UseFakeData"),
            "false",
            StringComparison.OrdinalIgnoreCase);

        services.AddBusinessLogic(_useFakeData);

        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        _serviceProvider = services.BuildServiceProvider();
    }

    private static void OnTextBoxPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 3 && sender is TextBox { IsReadOnly: true } textBox)
        {
            textBox.SelectAll();
            e.Handled = true;
        }
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
#if DEBUG
        if (!_useFakeData)
            await CheckDatabaseAsync();
#endif
        _serviceProvider.GetRequiredService<MainWindow>().Show();
    }

#if DEBUG
    private static async Task CheckDatabaseAsync()
    {
        try
        {
            var cs = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING") ?? Environment.GetEnvironmentVariable("DbConnectionString");
            if (string.IsNullOrWhiteSpace(cs))
            {
                MessageBox.Show("DB_CONNECTION_STRING не задано (.env)");
                return;
            }

            var repo = new ComponentRepository(new DbConnectionManager(cs));
            var components = (await repo.GetAllAsync()).ToList();

            MessageBox.Show(
                $"Підключення до БД успішне.\nДеталей в базі: {components.Count}\n\n" +
                string.Join("\n", components.Select(c => $"{c.Name} : {c.Price} грн")));
        }
        catch (Exception ex)
        {
            MessageBox.Show("Помилка БД:\n" + ex.Message);
        }
    }
#endif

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