namespace CoreMeld.UI.Desktop.ViewModels;

public class FilterOptionViewModel : ViewModelBase
{
    private bool _isChecked;

    public FilterOptionViewModel(string value, int count)
    {
        Value = value;
        Count = count;
    }

    public string Value { get; }
    public int Count { get; }
    public string Title => $"{Value} ({Count})";

    public bool IsChecked
    {
        get => _isChecked;
        set => SetProperty(ref _isChecked, value);
    }
}
