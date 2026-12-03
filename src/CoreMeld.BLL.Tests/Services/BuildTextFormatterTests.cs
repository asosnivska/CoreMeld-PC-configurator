using CoreMeld.BLL.DTO;
using CoreMeld.BLL.Services;
using Xunit;

namespace CoreMeld.BLL.Tests.Services;

public class BuildTextFormatterTests
{
    private static readonly string NewLine = Environment.NewLine;

    private static List<BuildTextLineDto> SampleLines() =>
    [
        new("Процесор", "Intel Core i3-12100", 4600m),
        new("Відеокарта", "GeForce RTX 4060", 25000m)
    ];

    [Fact]
    public void Format_BuildsExpectedText()
    {
        var text = BuildTextFormatter.Format(SampleLines(), 29600m, 35000m);

        var expected = string.Join(NewLine,
            "Конфігурація CoreMeld",
            "",
            "Процесор: Intel Core i3-12100 - 4 600 грн",
            "Відеокарта: GeForce RTX 4060 - 25 000 грн",
            "",
            "Разом: 29 600 грн",
            "Бюджет: 35 000 грн");

        Assert.Equal(expected, text);
    }

    [Fact]
    public void Format_ContainsEveryLine()
    {
        var text = BuildTextFormatter.Format(SampleLines(), 29600m, 35000m);

        Assert.Contains("Intel Core i3-12100", text);
        Assert.Contains("GeForce RTX 4060", text);
    }

    [Fact]
    public void Format_UsesRegularSpaceAsThousandsSeparator()
    {
        var text = BuildTextFormatter.Format(SampleLines(), 29600m, 35000m);

        Assert.DoesNotContain('\u00A0', text);
        Assert.DoesNotContain('\u202F', text);
    }

    [Fact]
    public void Format_EmptyLines_StillContainsTotalAndBudget()
    {
        var text = BuildTextFormatter.Format([], 0m, 10000m);

        Assert.Contains("Разом: 0 грн", text);
        Assert.Contains("Бюджет: 10 000 грн", text);
    }

    [Fact]
    public void Format_NullLines_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => BuildTextFormatter.Format(null!, 0m, 0m));
    }
}