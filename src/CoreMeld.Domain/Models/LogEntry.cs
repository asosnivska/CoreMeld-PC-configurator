namespace CoreMeld.Domain.Models;

/// <summary>One record of the application log (table app_logs).</summary>
public record LogEntry(
    Guid Id,
    DateTimeOffset CreatedAt,
    string Level,
    string Source,
    string Message,
    string? ExceptionType,
    string? StackTrace,
    string? LastAction,
    Guid InstallationId,
    Guid SessionId,
    string AppVersion);
