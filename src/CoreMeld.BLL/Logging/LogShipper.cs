using System.Data.Common;
using CoreMeld.Domain.Interfaces.Repositories;

namespace CoreMeld.BLL.Logging;

/// <summary>Sends the queued entries to the database and removes the delivered ones.</summary>
public class LogShipper
{
    private const int BatchSize = 50;

    private readonly LogFile _file;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public LogShipper(LogFile file)
    {
        _file = file;
    }

    /// <summary>Null while there is no database (demo mode): entries stay in the file.</summary>
    public ILogRepository? Repository { get; set; }

    /// <summary>Never throws: a failure to log must not break the application.</summary>
    public async Task FlushAsync()
    {
        if (Repository is not { } repository || !await _gate.WaitAsync(0))
            return;

        try
        {
            while (_file.Read(BatchSize) is { Count: > 0 } batch)
            {
                var done = new List<Guid>();
                try
                {
                    foreach (var entry in batch)
                    {
                        try
                        {
                            await repository.AddAsync(entry);
                        }
                        catch (DbException ex) when (IsRejectedData(ex))
                        {
                            // The database will never accept this entry: drop it.
                        }

                        done.Add(entry.Id);
                    }
                }
                finally
                {
                    if (done.Count > 0)
                        _file.Remove(done);
                }
            }
        }
        catch (Exception ex)
        {
            // No connection, no table or no rights yet: try again next time.
            System.Diagnostics.Trace.WriteLine($"Log delivery failed: {ex.Message}");
        }
        finally
        {
            _gate.Release();
        }
    }

    // SQLSTATE classes 22 (data exception) and 23 (constraint violation).
    private static bool IsRejectedData(DbException ex)
        => ex.SqlState is { } state && (state.StartsWith("22") || state.StartsWith("23"));
}
