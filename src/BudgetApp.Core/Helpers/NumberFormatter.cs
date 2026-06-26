using System.Text;

namespace BudgetApp.Core.Helpers;

public static class NumberFormatter
{
    /// <summary>
    /// Formats a string of digits with a space every three digits from the right.
    /// Input must contain only digit characters (no separators).
    /// "10000" → "10 000", "1000000" → "1 000 000"
    /// </summary>
    public static string FormatThousands(string digits)
    {
        if (digits.Length == 0) return "";
        var sb = new StringBuilder(digits.Length + digits.Length / 3);
        for (int i = 0; i < digits.Length; i++)
        {
            if (i > 0 && (digits.Length - i) % 3 == 0)
                sb.Append(' ');
            sb.Append(digits[i]);
        }
        return sb.ToString();
    }
}
