using BudgetApp.Core.Helpers;
using System.Windows;
using System.Windows.Controls;

namespace BudgetApp.UI.Behaviors;

// Attached behavior: formats an amount TextBox with space thousands separators while typing.
// Apply with: behaviors:AmountInputBehavior.FormatThousands="True"
// Parsing code must already strip spaces (Replace(" ", "")), which all VM parsers do.
public static class AmountInputBehavior
{
    public static readonly DependencyProperty FormatThousandsProperty =
        DependencyProperty.RegisterAttached(
            "FormatThousands", typeof(bool), typeof(AmountInputBehavior),
            new PropertyMetadata(false, OnFormatThousandsChanged));

    public static bool GetFormatThousands(TextBox tb) => (bool)tb.GetValue(FormatThousandsProperty);
    public static void SetFormatThousands(TextBox tb, bool value) => tb.SetValue(FormatThousandsProperty, value);

    private static void OnFormatThousandsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox tb) return;
        if ((bool)e.NewValue)
            tb.TextChanged += OnTextChanged;
        else
            tb.TextChanged -= OnTextChanged;
    }

    private static bool _updating;

    private static void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_updating || sender is not TextBox tb) return;

        var raw = tb.Text;
        var caret = tb.CaretIndex;

        // Count digits strictly before the caret to restore cursor after reformatting
        int digitsBeforeCaret = 0;
        for (int i = 0; i < caret && i < raw.Length; i++)
            if (char.IsDigit(raw[i])) digitsBeforeCaret++;

        // Split on the first decimal separator (comma or period) so we don't add
        // thousands separators inside the decimal part
        int sepIdx = -1;
        for (int i = 0; i < raw.Length; i++)
        {
            if (raw[i] == ',' || raw[i] == '.')
            {
                sepIdx = i;
                break;
            }
        }

        string intPart = sepIdx >= 0 ? raw[..sepIdx] : raw;
        string? decPart = sepIdx >= 0 ? raw[(sepIdx + 1)..] : null;

        var intDigits = new string(intPart.Where(char.IsDigit).ToArray());
        var formatted = NumberFormatter.FormatThousands(intDigits);
        if (decPart is not null)
            formatted += "," + new string(decPart.Where(char.IsDigit).ToArray());

        if (formatted == raw) return;

        _updating = true;
        tb.Text = formatted;

        // Walk formatted string to place caret after exactly digitsBeforeCaret digits
        int newCaret = formatted.Length;
        int seen = 0;
        for (int i = 0; i <= formatted.Length; i++)
        {
            if (seen == digitsBeforeCaret) { newCaret = i; break; }
            if (i < formatted.Length && char.IsDigit(formatted[i])) seen++;
        }
        tb.CaretIndex = Math.Clamp(newCaret, 0, formatted.Length);

        _updating = false;
    }

}
