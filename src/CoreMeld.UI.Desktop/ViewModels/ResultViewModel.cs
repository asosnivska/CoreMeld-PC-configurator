using CoreMeld.BLL.DTO;
using CoreMeld.BLL.Services;
using CoreMeld.Domain.Enums;
using CoreMeld.Domain.Models;
using CoreMeld.UI.Desktop.Commands;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace CoreMeld.UI.Desktop.ViewModels;

public class ResultViewModel : ViewModelBase
{
    private const double BarInnerWidth = 583;
    private const string UnusedColor = "#E3E3E3";

    private static readonly CultureInfo Ua = new("uk-UA");

    private readonly DispatcherTimer _copyTimer;
    private bool _isCopyNotificationVisible;
    private string _copyNotificationText = string.Empty;

    public ResultViewModel(
        PCBuildDto build,
        decimal budget,
        Action onBack,
        Action<ComponentCategory> onReplace)
    {
        Budget = budget;
        TotalPrice = build.TotalPrice;

        Items = build.Components
            .OrderBy(c => c.Category)
            .Select(c => new ResultItemViewModel(c.Category, c.Name, c.Price))
            .ToList();

        BudgetSegments = BuildSegments(Items, budget);


        _copyTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _copyTimer.Tick += (_, _) =>
        {
            _copyTimer.Stop();
            IsCopyNotificationVisible = false;
        };

        CopyCommand = new RelayCommand(_ => CopyToClipboard());

        BackCommand = new RelayCommand(_ => onBack());
        ReplaceCommand = new RelayCommand(
            parameter =>
            {
                if (parameter is ComponentCategory category)
                    onReplace(category);
            });

        HighlightCommand = new RelayCommand(
            parameter =>
            {
                if (parameter is not ComponentCategory category)
                    return;

                foreach (var item in Items)
                    item.IsHighlighted = item.Category == category && !item.IsHighlighted;

                SyncSegments();
            });
    }

    public IReadOnlyList<ResultItemViewModel> Items { get; }
    public IReadOnlyList<BudgetSegmentViewModel> BudgetSegments { get; }
    public decimal TotalPrice { get; }
    public decimal Budget { get; }

    public string BudgetCaption =>
        $"{TotalPrice.ToString("N0", Ua)} / {Budget.ToString("N0", Ua)} UAH";

    public RelayCommand BackCommand { get; }
    public RelayCommand ReplaceCommand { get; }
    public RelayCommand HighlightCommand { get; }
    public RelayCommand CopyCommand { get; }

    public bool IsCopyNotificationVisible
    {
        get => _isCopyNotificationVisible;
        private set => SetProperty(ref _isCopyNotificationVisible, value);
    }

    public string CopyNotificationText
    {
        get => _copyNotificationText;
        private set => SetProperty(ref _copyNotificationText, value);
    }

    private void CopyToClipboard()
    {
        var lines = Items
            .Select(i => new BuildTextLineDto(i.CategoryName, i.Name, i.Price))
            .ToList();

        var text = BuildTextFormatter.Format(lines, TotalPrice, Budget);

        try
        {
            Clipboard.SetDataObject(text, true);
            CopyNotificationText = "Текст скопійовано!";
        }
        catch (ExternalException)
        {
            CopyNotificationText = "Не вдалося скопіювати";
        }

        IsCopyNotificationVisible = true;
        _copyTimer.Stop();
        _copyTimer.Start();
    }

    public void ClearHighlight()
    {
        foreach (var item in Items)
            item.IsHighlighted = false;

        SyncSegments();
    }

    private void SyncSegments()
    {
        foreach (var segment in BudgetSegments)
        {
            segment.IsHighlighted = segment.Category is { } category
                && Items.Any(i => i.IsHighlighted && i.Category == category);
        }
    }

    private static string BuildTip(ResultItemViewModel item, decimal budget)
    {
        var tip = $"{item.CategoryName}\n{item.Price.ToString("N0", Ua)} грн ({Percent(item.Price, budget)}% бюджету)";
        return string.IsNullOrWhiteSpace(item.Name) ? tip : $"{tip}\n{item.Name}";
    }

    private static string Percent(decimal value, decimal budget)
        => budget <= 0 ? "0" : Math.Round(value / budget * 100, 1).ToString("0.#", Ua);

    private static List<BudgetSegmentViewModel> BuildSegments(
        IReadOnlyList<ResultItemViewModel> items, decimal budget)
    {
        var total = items.Sum(i => i.Price);
        var scale = Math.Max(budget, total);
        if (scale <= 0)
            return [];

        var parts = items
            .Select(i => (Category: (ComponentCategory?)i.Category,
                          Color: i.Color,
                          Width: (double)(i.Price / scale) * BarInnerWidth,
                          Tip: BuildTip(i, budget)))
            .ToList();

        var unused = budget - total;
        if (unused > 0)
        {
            parts.Add((null, UnusedColor,
                (double)(unused / scale) * BarInnerWidth,
                $"Невикористаний бюджет\n{unused.ToString("N0", Ua)} грн ({Percent(unused, budget)}% бюджету)"));
        }

        parts = parts.Where(p => p.Width > 0).ToList();

        const double r = 5;
        var result = new List<BudgetSegmentViewModel>();
        for (var i = 0; i < parts.Count; i++)
        {
            var isFirst = i == 0;
            var isLast = i == parts.Count - 1;
            var radius = new CornerRadius(
                isFirst ? r : 0,
                isLast ? r : 0,
                isLast ? r : 0,
                isFirst ? r : 0);

            result.Add(new BudgetSegmentViewModel(
                parts[i].Category, parts[i].Color, parts[i].Width, parts[i].Tip, radius));
        }

        return result;
    }
}