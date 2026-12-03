using System.Text.RegularExpressions;

namespace CoreMeld.BLL.Logging;

/// <summary>Removes passwords and the user's profile folder before a text is stored.</summary>
public static partial class LogSanitizer
{
    [GeneratedRegex("(password|pwd)\\s*=\\s*(\"[^\"]*\"|'[^']*'|[^;\\s\"']*)", RegexOptions.IgnoreCase)]
    private static partial Regex PasswordPattern();

    public static string Clean(string text, int maxLength)
    {
        var result = PasswordPattern().Replace(text, "$1=***");

        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (profile.Length > 0)
            result = result.Replace(profile, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);

        return result.Length <= maxLength ? result : result[..maxLength];
    }
}
