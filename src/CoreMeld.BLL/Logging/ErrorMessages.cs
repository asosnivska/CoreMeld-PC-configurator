using System.Data.Common;
using System.Net.Sockets;
using CoreMeld.Domain.Exceptions;

namespace CoreMeld.BLL.Logging;

/// <summary>Text for the user. Technical details go only to the log.</summary>
public static class ErrorMessages
{
    public const string NoConnection = "Немає зв'язку з базою даних. Перевірте інтернет і спробуйте ще раз";
    public const string NotConfigured =
        "Не налаштоване підключення до бази даних: заповніть DB_CONNECTION_STRING у файлі .env";
    public const string Database = "Помилка бази даних. Спробуйте пізніше";
    public const string BadCatalogData = "У каталозі деталей є помилка в даних. Ми записали її в журнал";

    public static string For(Exception exception, string fallback)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            switch (current)
            {
                case DatabaseNotConfiguredException:
                    return NotConfigured;
                case SocketException or TimeoutException:
                    return NoConnection;
                // Without SQLSTATE the server did not answer at all.
                case DbException { SqlState: null }:
                    return NoConnection;
                case DbException:
                    return Database;
                case InvalidDataException:
                    return BadCatalogData;
            }
        }

        return fallback;
    }
}
