using CoreMeld.Domain.Interfaces.Repositories;
using CoreMeld.Domain.Models;
using Npgsql;

namespace CoreMeld.DAL.Repositories;

public class LogRepository : ILogRepository
{
    private readonly DbConnectionManager _dbManager;

    public LogRepository(DbConnectionManager dbManager)
    {
        _dbManager = dbManager;
    }

    public async Task AddAsync(LogEntry entry)
    {
        await using var connection = _dbManager.CreateConnection();
        await connection.OpenAsync();

        // ON CONFLICT without a target needs only the INSERT privilege.
        await using var command = new NpgsqlCommand(@"
            INSERT INTO app_logs (id, created_at, level, source, message, exception_type, stack_trace,
                                  last_action, installation_id, session_id, app_version)
            VALUES (@id, @createdAt, @level, @source, @message, @exceptionType, @stackTrace,
                    @lastAction, @installationId, @sessionId, @appVersion)
            ON CONFLICT DO NOTHING", connection);

        command.Parameters.AddWithValue("id", entry.Id);
        command.Parameters.AddWithValue("createdAt", entry.CreatedAt.ToUniversalTime());
        command.Parameters.AddWithValue("level", entry.Level);
        command.Parameters.AddWithValue("source", entry.Source);
        command.Parameters.AddWithValue("message", entry.Message);
        command.Parameters.AddWithValue("exceptionType", (object?)entry.ExceptionType ?? DBNull.Value);
        command.Parameters.AddWithValue("stackTrace", (object?)entry.StackTrace ?? DBNull.Value);
        command.Parameters.AddWithValue("lastAction", (object?)entry.LastAction ?? DBNull.Value);
        command.Parameters.AddWithValue("installationId", entry.InstallationId);
        command.Parameters.AddWithValue("sessionId", entry.SessionId);
        command.Parameters.AddWithValue("appVersion", entry.AppVersion);

        await command.ExecuteNonQueryAsync();
    }
}
