using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using CoreMeld.UI.Desktop.ViewModels;

namespace CoreMeld.UI.Desktop.Views
{
    public partial class ResultView : UserControl
    {
        public ResultView()
        {
            InitializeComponent();
        }

        private void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is not ResultViewModel viewModel)
                return;

            if (IsInsideTagged(e.OriginalSource as DependencyObject))
                return;

            viewModel.ClearHighlight();
        }

        private void OnRowPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is not ResultViewModel viewModel)
                return;

            if (sender is not FrameworkElement { DataContext: ResultItemViewModel item })
                return;

            var source = e.OriginalSource as DependencyObject;

            if (IsInsideButton(source) || (e.ClickCount > 1 && IsInsideTextBox(source)))
                return;

            viewModel.HighlightCommand.Execute(item.Category);
        }

        private static bool IsInsideTagged(DependencyObject? element)
        {
            while (element is not null)
            {
                if (element is FrameworkElement { Tag: "BarSegment" or "PartRow" })
                    return true;

                element = GetParent(element);
            }

            return false;
        }

        private static bool IsInsideTextBox(DependencyObject? element)
        {
            while (element is not null)
            {
                if (element is TextBox)
                    return true;

                element = GetParent(element);
            }

            return false;
        }

        private static bool IsInsideButton(DependencyObject? element)
        {
            while (element is not null)
            {
                if (element is Button)
                    return true;

                element = GetParent(element);
            }

            return false;
        }

        private static DependencyObject? GetParent(DependencyObject element)
            => element is Visual or Visual3D
                ? VisualTreeHelper.GetParent(element)
                : LogicalTreeHelper.GetParent(element);
    }
}