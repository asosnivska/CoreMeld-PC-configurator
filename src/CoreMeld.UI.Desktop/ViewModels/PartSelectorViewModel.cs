using System.Globalization;
using CoreMeld.BLL.DTO;
using CoreMeld.BLL.Logging;
using CoreMeld.BLL.Services;
using CoreMeld.Domain.Enums;
using CoreMeld.Domain.Interfaces.Repositories;
using CoreMeld.Domain.Models;
using CoreMeld.UI.Desktop.Commands;
using Microsoft.Extensions.Logging;

namespace CoreMeld.UI.Desktop.ViewModels;

public class PartSelectorViewModel : ViewModelBase
{
    private static ILogger Logger => AppLog.For<PartSelectorViewModel>();

    private readonly IConfiguratorEngine _engine;
    private readonly IComponentRepository _components;
    private readonly PCBuildDto _build;
    private readonly ComponentCategory _category;
    private readonly Action<PCBuildDto> _onSelected;

    private static readonly CultureInfo Ua = new("uk-UA");

    private static readonly IReadOnlyDictionary<int, string> SocketNames = new Dictionary<int, string>
    {
        [1] = "AM4",
        [2] = "AM5",
        [3] = "LGA1700"
    };
    private readonly decimal _budget;
    private readonly Func<string, bool> _confirmOverBudget;

    private IReadOnlyList<PartItemViewModel> _items = [];
    private IReadOnlyList<PartItemViewModel> _pool = [];
    private IReadOnlyList<FilterOptionViewModel> _manufacturers = [];
    private IReadOnlyList<FilterOptionViewModel> _sockets = [];
    private IReadOnlyList<FilterOptionViewModel> _chipsets = [];
    private string _priceFrom = string.Empty;
    private string _priceTo = string.Empty;
    private int _selectedSortIndex;
    private bool _isLoading = true;
    private string? _errorMessage;
    private string _searchText = string.Empty;
    private int _loadVersion;
    private bool _isSidebarCollapsed;
    private CancellationTokenSource? _searchCts;

    public PartSelectorViewModel(
        IConfiguratorEngine engine,
        IComponentRepository components,
        PCBuildDto build,
        ComponentCategory category,
        Action<PCBuildDto> onSelected,
        Action onBack,
        decimal budget,
        Func<string, bool> confirmOverBudget)
    {
        _budget = budget;
        _confirmOverBudget = confirmOverBudget;
        _engine = engine;
        _components = components;
        _build = build;
        _category = category;
        _onSelected = onSelected;

        Title = new ResultItemViewModel(category, string.Empty, 0m).CategoryName;

        BackCommand = new RelayCommand(_ => onBack());
        ToggleSidebarCommand = new RelayCommand(_ => IsSidebarCollapsed = !IsSidebarCollapsed);
        ApplyCommand = new RelayCommand(_ => ApplyFilters(true));
        SelectCommand = new RelayCommand(
            parameter =>
            {
                if (parameter is PartItemViewModel item)
                    _ = SelectAsync(item);
            },
            parameter => !IsLoading && parameter is PartItemViewModel { IsCurrent: false });

        UserActions.Record($"Відкрито вибір деталі: {category}");
        _ = LoadAsync();
    }

    public string Title { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _ = ReloadAfterDelayAsync();
        }
    }

    public IReadOnlyList<PartItemViewModel> Items
    {
        get => _items;
        private set => SetProperty(ref _items, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public bool IsSidebarCollapsed
    {
        get => _isSidebarCollapsed;
        set => SetProperty(ref _isSidebarCollapsed, value);
    }

    public string PriceFrom
    {
        get => _priceFrom;
        set => SetProperty(ref _priceFrom, value);
    }

    public string PriceTo
    {
        get => _priceTo;
        set => SetProperty(ref _priceTo, value);
    }

    public int SelectedSortIndex
    {
        get => _selectedSortIndex;
        set => SetProperty(ref _selectedSortIndex, value);
    }

    public IReadOnlyList<FilterOptionViewModel> Manufacturers
    {
        get => _manufacturers;
        private set
        {
            if (SetProperty(ref _manufacturers, value))
                OnPropertyChanged(nameof(HasManufacturers));
        }
    }

    public IReadOnlyList<FilterOptionViewModel> Sockets
    {
        get => _sockets;
        private set
        {
            if (SetProperty(ref _sockets, value))
                OnPropertyChanged(nameof(HasSockets));
        }
    }

    public IReadOnlyList<FilterOptionViewModel> Chipsets
    {
        get => _chipsets;
        private set
        {
            if (SetProperty(ref _chipsets, value))
                OnPropertyChanged(nameof(HasChipsets));
        }
    }

    public bool HasManufacturers => Manufacturers.Count > 0;
    public bool HasSockets => Sockets.Count > 0;
    public bool HasChipsets => Chipsets.Count > 0;

    public RelayCommand ApplyCommand { get; }
    public RelayCommand ToggleSidebarCommand { get; }
    public RelayCommand BackCommand { get; }
    public RelayCommand SelectCommand { get; }

    private async Task ReloadAfterDelayAsync()
    {
        _searchCts?.Cancel();
        var cts = new CancellationTokenSource();
        _searchCts = cts;

        try
        {
            await Task.Delay(300, cts.Token);
            await LoadAsync();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task LoadAsync()
    {
        var version = ++_loadVersion;
        var search = SearchText.Trim();
        if (search.Length > 0)
            UserActions.Record($"Пошук деталі в категорії {_category}");

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            IEnumerable<Component> pool = search.Length == 0
                ? (await _components.GetAllAsync()).Where(c => c.CategoryId == (int)_category)
                : await _components.SearchByNameAsync(search, (int)_category);

            var compatible = await _engine.FilterCompatibleComponentsAsync(pool.ToList(), _build);

            if (version != _loadVersion)
                return;

            var currentId = _build.Components.FirstOrDefault(c => c.Category == _category)?.Id;

            _pool = compatible
                .Select(c => new PartItemViewModel(c, ComponentDtoMapper.ToDto(c), c.Id == currentId))
                .ToList();

            RebuildFilterOptions();
            ApplyFilters(false);

            if (_pool.Count == 0)
            {
                ErrorMessage = search.Length == 0
                    ? "Немає сумісних деталей для цієї категорії"
                    : "Компонент не знайдено";
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Part list loading failed for {Category}", _category);
            if (version == _loadVersion)
                ErrorMessage = ErrorMessages.For(ex, "Не вдалося завантажити список деталей");
        }
        finally
        {
            if (version == _loadVersion)
                IsLoading = false;
        }
    }

    private void RebuildFilterOptions()
    {
        Manufacturers = BuildOptions(_pool.Select(i => i.Component.Brand), Manufacturers);
        Sockets = BuildOptions(_pool.SelectMany(i => GetSockets(i.Component)), Sockets);
        Chipsets = BuildOptions(_pool.Select(i => GetChipset(i.Component)), Chipsets);
    }

    private static IReadOnlyList<FilterOptionViewModel> BuildOptions(
        IEnumerable<string?> values,
        IReadOnlyList<FilterOptionViewModel> previous)
    {
        var checkedBefore = previous
            .Where(o => o.IsChecked)
            .Select(o => o.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return values
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .GroupBy(v => v!, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => new FilterOptionViewModel(g.Key, g.Count()) { IsChecked = checkedBefore.Contains(g.Key) })
            .ToList();
    }

    private void ApplyFilters(bool reportPriceErrors)
    {
        var validMin = TryParsePrice(PriceFrom, out var minPrice);
        var validMax = TryParsePrice(PriceTo, out var maxPrice);

        if (!validMin || !validMax)
        {
            if (reportPriceErrors)
            {
                ErrorMessage = "Введіть ціну числом, наприклад 5000";
                return;
            }

            if (!validMin) minPrice = null;
            if (!validMax) maxPrice = null;
        }
        else if (minPrice > maxPrice)
        {
            if (reportPriceErrors)
            {
                ErrorMessage = "Ціна «від» більша за ціну «до»";
                return;
            }

            minPrice = null;
            maxPrice = null;
        }

        var brands = SelectedValues(Manufacturers);
        var sockets = SelectedValues(Sockets);
        var chipsets = SelectedValues(Chipsets);

        var matches = _pool.Where(i => i.IsCurrent || Matches(i, minPrice, maxPrice, brands, sockets, chipsets));
        var ordered = SelectedSortIndex == 1
            ? matches.OrderByDescending(i => i.IsCurrent).ThenByDescending(i => i.Price)
            : matches.OrderByDescending(i => i.IsCurrent).ThenBy(i => i.Price);

        Items = ordered.ToList();
        ErrorMessage = null;

        if (Items.All(i => i.IsCurrent) && _pool.Any(i => !i.IsCurrent))
            ErrorMessage = "За обраними фільтрами нічого не знайдено";
    }

    private static bool TryParsePrice(string text, out decimal? price)
    {
        price = null;
        var clean = new string(text.Where(ch => !char.IsWhiteSpace(ch)).ToArray());
        if (clean.Length == 0)
            return true;

        if (!decimal.TryParse(clean, NumberStyles.Number, Ua, out var value)
            && !decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
            return false;

        if (value < 0)
            return false;

        price = value;
        return true;
    }

    private static HashSet<string> SelectedValues(IEnumerable<FilterOptionViewModel> options)
        => options.Where(o => o.IsChecked).Select(o => o.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static bool Matches(
        PartItemViewModel item,
        decimal? minPrice,
        decimal? maxPrice,
        HashSet<string> brands,
        HashSet<string> sockets,
        HashSet<string> chipsets)
    {
        if (minPrice is not null && item.Price < minPrice)
            return false;

        if (maxPrice is not null && item.Price > maxPrice)
            return false;

        if (brands.Count > 0 && !brands.Contains(item.Component.Brand))
            return false;

        if (sockets.Count > 0 && !GetSockets(item.Component).Any(sockets.Contains))
            return false;

        if (chipsets.Count > 0 && (GetChipset(item.Component) is not { } chipset || !chipsets.Contains(chipset)))
            return false;

        return true;
    }

    // A cooler fits several sockets, a CPU or a motherboard only one.
    private static IEnumerable<string> GetSockets(Component component)
    {
        IEnumerable<int> ids = component switch
        {
            Cpu cpu => [cpu.SocketId],
            Motherboard board => [board.SocketId],
            CpuCooler { SocketIds.Count: > 0 } cooler => cooler.SocketIds,
            CpuCooler cooler => [cooler.SocketId],
            _ => []
        };

        return ids.Select(id => SocketNames.TryGetValue(id, out var name) ? name : $"Сокет {id}");
    }

    private static string? GetChipset(Component component)
        => component is Motherboard board && !string.IsNullOrWhiteSpace(board.Chipset) ? board.Chipset : null;

    private string? BuildOverBudgetWarning(PartItemViewModel item)
    {
        var currentPrice = _build.Components.FirstOrDefault(c => c.Category == _category)?.Price ?? 0m;
        if (item.Price <= currentPrice)
            return null;

        var newTotal = _build.TotalPrice - currentPrice + item.Price;
        if (newTotal <= _budget)
            return null;

        var over = newTotal - _budget;
        return $"Бюджет: {_budget.ToString("N0", Ua)} грн.\n"
             + $"Після заміни збірка коштуватиме {newTotal.ToString("N0", Ua)} грн, "
             + $"це на {over.ToString("N0", Ua)} грн більше за бюджет.\n\n"
             + "Все одно обрати цю деталь?";
    }

    private async Task SelectAsync(PartItemViewModel item)
    {
        if (IsLoading) return;

        var warning = BuildOverBudgetWarning(item);
        if (warning is not null && !_confirmOverBudget(warning))
            return;

        UserActions.Record($"Заміна деталі: {_category}, id={item.Component.Id}");
        ErrorMessage = null;
        IsLoading = true;

        try
        {
            var newBuild = await _engine.ReplaceComponentAsync(_build, _category, item.Component);
            _onSelected(newBuild);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Part replacement failed for {Category}", _category);
            ErrorMessage = ErrorMessages.For(ex, "Не вдалося замінити деталь. Спробуйте іншу");
            IsLoading = false;
        }
    }
}