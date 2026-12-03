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

    private IReadOnlyList<PartItemViewModel> _items = [];
    private bool _isLoading = true;
    private string? _errorMessage;
    private string _searchText = string.Empty;
    private int _loadVersion;
    private CancellationTokenSource? _searchCts;

    public PartSelectorViewModel(
        IConfiguratorEngine engine,
        IComponentRepository components,
        PCBuildDto build,
        ComponentCategory category,
        Action<PCBuildDto> onSelected,
        Action onBack)
    {
        _engine = engine;
        _components = components;
        _build = build;
        _category = category;
        _onSelected = onSelected;

        Title = new ResultItemViewModel(category, string.Empty, 0m).CategoryName;

        BackCommand = new RelayCommand(_ => onBack());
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

            Items = compatible
                .OrderByDescending(c => c.Id == currentId)
                .ThenBy(c => c.Price)
                .Select(c => new PartItemViewModel(c, ComponentDtoMapper.ToDto(c), c.Id == currentId))
                .ToList();

            if (Items.Count == 0)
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

    private async Task SelectAsync(PartItemViewModel item)
    {
        if (IsLoading) return;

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