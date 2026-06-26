using BudgetApp.Core.Models;
using System.Globalization;
using System.Windows.Data;

namespace BudgetApp.UI.Converters;

public class ProjectTypeToLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is ProjectType t ? (t == ProjectType.Monthly ? "Månadsbudget" : "Projektbudget") : "";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
