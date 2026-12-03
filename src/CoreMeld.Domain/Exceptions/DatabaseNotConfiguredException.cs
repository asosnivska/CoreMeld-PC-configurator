namespace CoreMeld.Domain.Exceptions;

/// <summary>USE_FAKE_DATA is false, but there is no connection string.</summary>
public class DatabaseNotConfiguredException()
    : InvalidOperationException("DB_CONNECTION_STRING is not set (.env).");
