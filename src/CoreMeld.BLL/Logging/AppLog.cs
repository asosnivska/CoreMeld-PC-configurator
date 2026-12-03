using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CoreMeld.BLL.Logging;

/// <summary>Entry point for classes that are not created by the DI container (view models).</summary>
public static class AppLog
{
    private static ILoggerProvider? _provider;

    public static void Initialize(ILoggerProvider provider) => _provider = provider;

    public static ILogger For<T>()
        => _provider?.CreateLogger(typeof(T).FullName ?? typeof(T).Name) ?? NullLogger.Instance;
}
