namespace CoreMeld.BLL.Logging;

/// <summary>Remembers the last thing the user did, so an error record can show it.</summary>
public static class UserActions
{
    private static volatile string? _last;

    public static string? Last => _last;

    public static void Record(string action) => _last = action;
}
