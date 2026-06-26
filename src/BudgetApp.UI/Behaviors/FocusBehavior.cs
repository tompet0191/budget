using System.Windows;
using System.Windows.Threading;

namespace BudgetApp.UI.Behaviors;

public static class FocusBehavior
{
    public static readonly DependencyProperty FocusOnVisibleProperty =
        DependencyProperty.RegisterAttached("FocusOnVisible", typeof(bool), typeof(FocusBehavior),
            new PropertyMetadata(false, OnFocusOnVisibleChanged));

    public static bool GetFocusOnVisible(DependencyObject obj) => (bool)obj.GetValue(FocusOnVisibleProperty);
    public static void SetFocusOnVisible(DependencyObject obj, bool value) => obj.SetValue(FocusOnVisibleProperty, value);

    private static void OnFocusOnVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is UIElement element && (bool)e.NewValue)
            element.IsVisibleChanged += OnIsVisibleChanged;
    }

    private static void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if ((bool)e.NewValue && sender is UIElement element)
            element.Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                element.Focus();
                if (element is System.Windows.Controls.TextBox tb)
                    tb.CaretIndex = tb.Text.Length;
            });
    }
}
