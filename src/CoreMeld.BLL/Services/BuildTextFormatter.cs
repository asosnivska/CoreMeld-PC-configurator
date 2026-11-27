using System.Globalization;
using System.Text;
using CoreMeld.BLL.DTO;

namespace CoreMeld.BLL.Services;

public static class BuildTextFormatter
{
    private static readonly CultureInfo Ua = new("uk-UA");

    public static string Format(IReadOnlyList<BuildTextLineDto> lines, decimal total, decimal budget)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var text = new StringBuilder();
        text.AppendLine("Конфігурація CoreMeld");
        text.AppendLine();

        foreach (var line in lines)
            text.AppendLine($"{line.CategoryName}: {line.Name} - {FormatPrice(line.Price)}");

        text.AppendLine();
        text.AppendLine($"Разом: {FormatPrice(total)}");
        text.Append($"Бюджет: {FormatPrice(budget)}");

        return text.ToString();
    }

    private static string FormatPrice(decimal value)
        => value.ToString("N0", Ua).Replace('\u00A0', ' ').Replace('\u202F', ' ') + " грн";
}