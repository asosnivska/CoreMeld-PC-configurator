using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using CoreMeld.BLL.Logging;
using Microsoft.Extensions.Logging;

namespace CoreMeld.UI.Desktop;

/// <summary>Sets up the log and catches exceptions that nobody else handled.</summary>
internal static class ErrorHandling
{
    private const string UnexpectedError =
        "Сталася неочікувана помилка. Ми записали її в журнал";

    private static bool _isShowingMessage;

    private static ILogger Logger => AppLog.For<App>();

    /// <summary>Returns the shipper, so the database can be attached once DI is built.</summary>
    public static LogShipper Install(Application app)
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoreMeld", "logs");
        var file = new LogFile(Path.Combine(folder, "errors.log"));
        var shipper = new LogShipper(file);
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";

        AppLog.Initialize(new QueuedLoggerProvider(file, shipper, ReadInstallationId(folder), version));

        app.DispatcherUnhandledException += OnDispatcherException;
        AppDomain.CurrentDomain.UnhandledException += OnFatalException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        return shipper;
    }

    public static void ShowError(string message)
    {
        // A failing render loop must not open endless message boxes.
        if (_isShowingMessage)
            return;

        _isShowingMessage = true;
        try
        {
            MessageBox.Show(message, "CoreMeld", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _isShowingMessage = false;
        }
    }

    private static void OnDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Logger.LogCritical(e.Exception, "Unhandled exception in the UI thread");
        e.Handled = true;
        ShowError(ErrorMessages.For(e.Exception, UnexpectedError));
    }

    // The process ends after this handler. The entry is already in the file
    // and is sent at the next start.
    private static void OnFatalException(object sender, UnhandledExceptionEventArgs e)
    {
        Logger.LogCritical(e.ExceptionObject as Exception, "Fatal unhandled exception");
        ShowError("Сталася критична помилка, програму буде закрито. Ми записали її в журнал");
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Logger.LogError(e.Exception, "Unobserved task exception");
        e.SetObserved();
    }

    // Random id that tells installations apart in the log; no personal data.
    private static Guid ReadInstallationId(string folder)
    {
        try
        {
            var path = Path.Combine(folder, "installation-id");
            if (File.Exists(path) && Guid.TryParse(File.ReadAllText(path), out var saved))
                return saved;

            var id = Guid.NewGuid();
            Directory.CreateDirectory(folder);
            File.WriteAllText(path, id.ToString());
            return id;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Guid.NewGuid();
        }
    }
}
