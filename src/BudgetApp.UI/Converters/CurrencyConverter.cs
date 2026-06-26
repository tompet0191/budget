using System.Globalization;
using System.Windows.Data;

namespace BudgetApp.UI.Converters;

[ValueConversion(typeof(decimal), typeof(string))]
public class CurrencyConverter : IValueConverter
{
    public static readonly CurrencyConverter Instance = new();
    private static readonly CultureInfo Swedish = new("sv-SE");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is decimal d ? d.ToString("N0", Swedish) + " kr" : "0 kr";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
