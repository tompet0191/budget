using System.Globalization;
using System.Windows.Media;

namespace BudgetApp.UI.Controls;

public record PieSlice(string Label, double Fraction, Brush Brush, decimal Amount, bool IsRemainder = false)
{
    public string FractionLabel => Fraction.ToString("P0", CultureInfo.InvariantCulture);
    public string AmountLabel => Amount.ToString("N0", new CultureInfo("sv-SE")) + " kr";
}
