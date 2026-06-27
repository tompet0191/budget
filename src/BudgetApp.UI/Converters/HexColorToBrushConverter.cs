using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace BudgetApp.UI.Converters;

[ValueConversion(typeof(string), typeof(SolidColorBrush))]
public class HexColorToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string hex && hex.Length >= 7)
        {
            try
            {
                var h = hex.TrimStart('#');
                var r = System.Convert.ToByte(h[..2], 16);
                var g = System.Convert.ToByte(h[2..4], 16);
                var b = System.Convert.ToByte(h[4..6], 16);
                return new SolidColorBrush(Color.FromRgb(r, g, b));
            }
            catch { }
        }
        return new SolidColorBrush(Color.FromRgb(0x6E, 0x70, 0x67));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
