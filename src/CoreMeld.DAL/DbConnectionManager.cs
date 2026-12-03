using CoreMeld.Domain.Exceptions;
using Npgsql;

namespace CoreMeld.DAL;

public class DbConnectionManager
{
    private readonly string _connectionString;

    public DbConnectionManager(string connectionString)
    {
        _connectionString = connectionString;
    }

    public NpgsqlConnection CreateConnection()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
            throw new DatabaseNotConfiguredException();

        return new NpgsqlConnection(_connectionString);
    }
}
