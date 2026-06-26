using BudgetApp.UI.Controls;
using System.Collections.Generic;
using System.Linq;

namespace BudgetApp.UI.Dialogs;

public class BudgetChartDialogViewModel
{
    public string Title { get; }
    public IReadOnlyList<PieSlice> Slices { get; }
    public IReadOnlyList<PieSlice> LegendSlices { get; }
    public string CenterLabel { get; }
    public bool IsOverBudget { get; }

    public BudgetChartDialogViewModel(string title, IReadOnlyList<PieSlice> slices, string centerLabel, bool isOverBudget)
    {
        Title = title;
        Slices = slices;
        LegendSlices = slices.Where(s => !s.IsRemainder).ToList();
        CenterLabel = centerLabel;
        IsOverBudget = isOverBudget;
    }
}
