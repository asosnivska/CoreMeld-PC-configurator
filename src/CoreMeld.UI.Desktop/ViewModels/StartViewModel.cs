using System.Globalization;
using CoreMeld.BLL.DTO;
using CoreMeld.BLL.Exceptions;
using CoreMeld.BLL.Logging;
using CoreMeld.BLL.Services;
using CoreMeld.BLL.Validation;
using CoreMeld.Domain.Enums;
using CoreMeld.Domain.Models;
using CoreMeld.UI.Desktop.Commands;
using Microsoft.Extensions.Logging;

namespace CoreMeld.UI.Desktop.ViewModels;

public class StartViewModel : ViewModelBase
{
    private static readonly CultureInfo Ua = new("uk-UA");
    private static ILogger Logger => AppLog.For<StartViewModel>();

    private static readonly string BudgetRangeMessage =
        $"Введіть суму від {BuildRequestLimits.MinBudget.ToString("N0", Ua)} до {BuildRequestLimits.MaxBudget.ToString("N0", Ua)} грн";
    private readonly IConfiguratorEngine _engine;
    private readonly Action<PCBuildDto, decimal> _showResult;

    private string _budgetText = string.Empty;
    private OptionItem<Category?> _selectedCategory;
    private OptionItem<StorageType?> _selectedStorageType;
    private OptionItem<int?> _selectedStorageCapacity;
    private OptionItem<CoolingType?> _selectedCooling;
    private OptionItem<string?> _selectedColor;
    private bool _requireWifi = false;
    private OptionItem<int?> _selectedRam;

    private string? _errorMessage;
    private string? _budgetError;
    private bool _isBusy;

    public StartViewModel(IConfiguratorEngine engine, Action<PCBuildDto, decimal> showResult)
    {
        _engine = engine;
        _showResult = showResult;

        CategoryOptions =
        [
            new(null, "Не обрано"),
            new(Category.HomeFullHd, "Домашній ПК (Full HD)"),
            new(Category.Home2K, "Домашній ПК (2K)"),
            new(Category.Office, "Офісні ПК"),
            new(Category.GamingFullHd, "Ігрові ПК Full HD (1080p)"),
            new(Category.Gaming2K, "Ігрові ПК Quad HD / 2K (1440p)"),
            new(Category.Gaming4K, "Ігрові ПК 4K (2160p)"),
            new(Category.Design3D, "3D-моделювання та монтаж 4K-відео"),
            new(Category.Rendering, "Складний рендеринг, VFX, Data Science та симуляції"),
            new(Category.Design2D, "2D-графіка та UI/UX дизайн"),
        ];

        StorageTypeOptions =
        [
            new(null, "Не обрано"),
            new(StorageType.SSD, "SSD (швидкий накопичувач)"),
            new(StorageType.HDD, "HDD (жорсткий диск)"),
        ];

        StorageCapacityOptions =
        [
            new(null, "Не обрано"),
            new(256, "256 ГБ"),
            new(500, "500 ГБ"),
            new(1000, "1 ТБ"),
            new(2000, "2 ТБ"),
        ];

        CoolingOptions =
        [
            new(null, "Не обрано"),
            new(CoolingType.Air, "Повітряне (кулер)"),
            new(CoolingType.Liquid, "Рідинне (СРО)"),
        ];

        ColorOptions =
        [
            new(null, "Не обрано"),
            new("Black", "Чорний"),
            new("White", "Білий"),
        ];

        RamOptions =
        [
            new(null, "Не обрано"),
            new(8, "8 ГБ"),
            new(16, "16 ГБ"),
            new(32, "32 ГБ"),
            new(64, "64 ГБ"),
        ];

        TaskGroups =
        [
            new("Щоденні задачі",
            [
                new(UserTask.WebBrowsing, "Пошук інформації в інтернеті та робота в браузері"),
                new(UserTask.MediaConsumption, "Перегляд відео та фільмів у високій якості"),
                new(UserTask.FileStorage, "Зберігання великої кількості файлів"),
                new(UserTask.VideoConferencing, "Відеоконференції та месенджери", "Zoom, Teams, Slack, Discord"),
            ]),
            new("Робота та навчання",
            [
                new(UserTask.OfficeWork, "Робота з офісними програмами", "Word, Excel, PowerPoint"),
                new(UserTask.HeavyMultitasking, "Робота з великою кількістю вкладок та інтерактивними дошками", "Miro"),
                new(UserTask.Programming, "Програмування"),
                new(UserTask.EconomicsAndAnalytics, "Економіка, облік та аналітика", "BAS, 1С, Power BI"),
                new(UserTask.EngineeringAndCad, "Інженерне проєктування та архітектура", "AutoCAD, ArchiCAD, Revit"),
                new(UserTask.MathModeling, "Математичні розрахунки та моделювання"),
                new(UserTask.AiAndBigData, "Аналіз великих масивів інформації та робота зі штучним інтелектом"),
            ]),
            new("Ігри",
            [
                new(UserTask.Gaming1080p, "Гра в сучасні ігри на стандартних моніторах", "Full HD"),
                new(UserTask.Gaming1440p, "Гра з високою деталізацією картинки на великих екранах", "2K"),
                new(UserTask.Gaming4K, "Запуск найновіших ігор на максимальних налаштуваннях", "4K"),
            ]),
            new("Творчість",
            [
                new(UserTask.UiDesign, "Створення UI дизайну", "Figma"),
                new(UserTask.PhotoEditing, "Малювання ілюстрацій та обробка фото", "Photoshop, Illustrator"),
                new(UserTask.VideoEditing, "Монтаж відео у високій роздільній здатності", "Premiere Pro, DaVinci Resolve"),
                new(UserTask.ThreeDModeling, "Створення 3D-моделей та прорахунок їх фізики", "Blender, Maya"),
                new(UserTask.AudioProduction, "Робота зі звуком та створення музики", "FL Studio, Ableton Live, Cubase"),
            ]),
        ];

        _selectedCategory = CategoryOptions[0];
        _selectedStorageType = StorageTypeOptions[0];
        _selectedStorageCapacity = StorageCapacityOptions[0];
        _selectedCooling = CoolingOptions[0];
        _selectedColor = ColorOptions[0];
        _selectedRam = RamOptions[0];

        BuildCommand = new AsyncRelayCommand(BuildAsync);
    }

    public IReadOnlyList<TaskGroupViewModel> TaskGroups { get; }
    public IReadOnlyList<OptionItem<Category?>> CategoryOptions { get; }
    public IReadOnlyList<OptionItem<StorageType?>> StorageTypeOptions { get; }
    public IReadOnlyList<OptionItem<int?>> StorageCapacityOptions { get; }
    public IReadOnlyList<OptionItem<CoolingType?>> CoolingOptions { get; }
    public IReadOnlyList<OptionItem<string?>> ColorOptions { get; }
    public IReadOnlyList<OptionItem<int?>> RamOptions { get; }

    public OptionItem<string?> SelectedColor
    {
        get => _selectedColor;
        set => SetProperty(ref _selectedColor, value);
    }

    public bool RequireWifi
    {
        get => _requireWifi;
        set => SetProperty(ref _requireWifi, value);
    }

    public OptionItem<int?> SelectedRam
    {
        get => _selectedRam;
        set => SetProperty(ref _selectedRam, value);
    }

    public string BudgetText
    {
        get => _budgetText;
        set
        {
            if (SetProperty(ref _budgetText, value))
            {
                ErrorMessage = null;
                BudgetError = string.IsNullOrWhiteSpace(value) || TryParseBudget(value, out _)
                    ? null
                    : BudgetRangeMessage;
            }
        }
    }

    public string? BudgetError
    {
        get => _budgetError;
        private set
        {
            if (SetProperty(ref _budgetError, value))
                OnPropertyChanged(nameof(HasBudgetError));
        }
    }

    public bool HasBudgetError => !string.IsNullOrEmpty(BudgetError);
    public OptionItem<Category?> SelectedCategory
    {
        get => _selectedCategory;
        set => SetProperty(ref _selectedCategory, value);
    }

    public OptionItem<StorageType?> SelectedStorageType
    {
        get => _selectedStorageType;
        set => SetProperty(ref _selectedStorageType, value);
    }

    public OptionItem<int?> SelectedStorageCapacity
    {
        get => _selectedStorageCapacity;
        set => SetProperty(ref _selectedStorageCapacity, value);
    }

    public OptionItem<CoolingType?> SelectedCooling
    {
        get => _selectedCooling;
        set => SetProperty(ref _selectedCooling, value);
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

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public AsyncRelayCommand BuildCommand { get; }

    private async Task BuildAsync()
    {
        ErrorMessage = null;

        if (!TryParseBudget(BudgetText, out var budget))
        {
            BudgetError = string.IsNullOrWhiteSpace(BudgetText)
                ? "Вкажіть бюджет"
                : BudgetRangeMessage;

            ErrorMessage = BudgetError;
            return;
        }

        var tasks = TaskGroups
           .SelectMany(g => g.Cards)
           .Where(c => c.IsSelected)
           .Select(c => c.Task)
           .ToList();

        if (SelectedCategory.Value is null && tasks.Count == 0)
        {
            ErrorMessage = "Оберіть категорію або хоча б одну задачу";
            return;
        }

        var request = new BuildRequestDto(
            Budget: budget,
            PreferredColor: SelectedColor.Value,
            RequireWifi: RequireWifi ? true : null,
            StorageType: SelectedStorageType.Value,
            CoolingType: SelectedCooling.Value,
            Category: SelectedCategory.Value,
            Priorities: tasks.Count > 0 ? tasks : null,
            RequestedRamGb: SelectedRam.Value,
            RequestedStorageGb: SelectedStorageCapacity.Value);

        UserActions.Record(
            $"Підбір збірки: категорія={SelectedCategory.Value}, задач={tasks.Count}, бюджет={budget}");
        IsBusy = true;
        try
        {
            var build = await Task.Run(() => _engine.GenerateBuildAsync(request));
            _showResult(build, budget);
        }
        catch (InsufficientBudgetException ex)
        {
            ErrorMessage =
                $"Бюджету недостатньо. Мінімум для цього ПК: {ex.Result.MinimumBudget.ToString("N0", Ua)} грн, " +
                $"не вистачає ще {ex.Result.Shortfall.ToString("N0", Ua)} грн";
        }
        catch (InvalidOperationException ex)
        {
            Logger.LogWarning(ex, "Build was not found");
            ErrorMessage = ErrorMessages.For(ex, "Не вдалося підібрати збірку");
        }
        catch (ArgumentException ex)
        {
            Logger.LogWarning(ex, "Build request was rejected");
            ErrorMessage = "Перевірте введені дані й спробуйте ще раз";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Build generation failed");
            ErrorMessage = ErrorMessages.For(ex, "Щось пішло не так. Спробуйте ще раз");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static Category? PickCategory(IReadOnlyCollection<UserTask> tasks)
    {
        if (tasks.Count == 0)
            return null;

        return UserTaskCategoryMapper.ToCategories(tasks).Max();
    }

    private static bool TryParseBudget(string input, out decimal budget)
    {
        var text = input.Replace(" ", "").Replace(" ", "").Replace(',', '.');

        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out budget)
               && budget is >= BuildRequestLimits.MinBudget and <= BuildRequestLimits.MaxBudget;
    }
}