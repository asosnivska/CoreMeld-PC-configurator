using CoreMeld.Domain.Models;

namespace CoreMeld.Domain.Interfaces.Repositories;

/// <summary>Write-only access to the log table: the application never reads logs.</summary>
public interface ILogRepository
{
    /// <summary>Saves the entry. Saving the same id twice is not an error.</summary>
    Task AddAsync(LogEntry entry);
}
