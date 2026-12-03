using CoreMeld.Domain.Models;
using Microsoft.Extensions.Logging;

namespace CoreMeld.BLL.Logging;

/// <summary>
/// ILogger implementation: warnings and errors go to the local queue and from there
/// to the database.
/// </summary>
public class QueuedLoggerProvider : ILoggerProvider
{
    private readonly LogFile _file;
    private readonly LogShipper _shipper;
    private readonly Guid _installationId;
    private readonly Guid _sessionId = Guid.NewGuid();
    private readonly string _appVersion;

    public QueuedLoggerProvider(LogFile file, LogShipper shipper, Guid installationId, string appVersion)
    {
        _file = file;
        _shipper = shipper;
        _installationId = installationId;
        _appVersion = appVersion;
    }

    public ILogger CreateLogger(string categoryName) => new QueuedLogger(this, categoryName);

    public void Dispose()
    {
    }

    private void Write(LogLevel level, string source, string message, Exception? exception)
    {
        try
        {
            _file.Append(new LogEntry(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                level.ToString(),
                LogSanitizer.Clean(source, 200),
                LogSanitizer.Clean(message, 4000),
                exception is null ? null : LogSanitizer.Clean(exception.GetType().FullName ?? "Exception", 300),
                exception is null ? null : LogSanitizer.Clean(exception.ToString(), 20000),
                UserActions.Last is { } action ? LogSanitizer.Clean(action, 300) : null,
                _installationId,
                _sessionId,
                _appVersion));

            _ = Task.Run(_shipper.FlushAsync);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine($"Logging failed: {ex.Message}");
        }
    }

    private sealed class QueuedLogger(QueuedLoggerProvider provider, string source) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel is >= LogLevel.Warning and < LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
                provider.Write(logLevel, source, formatter(state, exception), exception);
        }
    }
}
