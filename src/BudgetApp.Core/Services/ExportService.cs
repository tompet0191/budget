using BudgetApp.Core.Models;
using ClosedXML.Excel;
using System.Globalization;

namespace BudgetApp.Core.Services;

public class ExportService
{
    private static readonly CultureInfo SwedishCulture = new("sv-SE");

    public void ExportMonthly(
        BudgetProject project,
        IReadOnlyList<BudgetCategory> categories,
        IReadOnlyList<Transaction> transactions,
        int month, int year,
        string outputPath)
    {
        using var wb = new XLWorkbook();

        var monthName = SwedishCulture.DateTimeFormat.GetMonthName(month);
        monthName = char.ToUpper(monthName[0]) + monthName[1..];

        AddMonthlySheet(wb, project, categories, transactions, $"{monthName} {year}");
        AddTransactionSheet(wb, categories, transactions, "#2D6E47");

        wb.SaveAs(outputPath);
    }

    public void ExportOneTime(
        BudgetProject project,
        IReadOnlyList<BudgetItem> items,
        IReadOnlyList<Transaction> transactions,
        string outputPath)
    {
        using var wb = new XLWorkbook();

        AddOneTimeSheet(wb, project, items);
        AddTransactionSheet(wb, Array.Empty<BudgetCategory>(), transactions, "#C07A2E");

        wb.SaveAs(outputPath);
    }

    private static void AddMonthlySheet(IXLWorkbook wb, BudgetProject project, IReadOnlyList<BudgetCategory> categories, IReadOnlyList<Transaction> transactions, string periodLabel)
    {
        var ws = wb.Worksheets.Add("Sammanfattning");

        ws.Cell(1, 1).Value = project.Name;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = periodLabel;
        ws.Cell(2, 1).Style.Font.FontColor = XLColor.FromHtml("#6E7067");

        int row = 4;
        SetHeaderRow(ws, row, ["Kategori", "Budget (kr)", "Utfall (kr)", "Diff (kr)"], "#2D6E47");
        ws.SheetView.FreezeRows(row);
        row++;

        foreach (var kind in new[] { CategoryKind.Income, CategoryKind.Expense })
        {
            var sectionLabel = kind == CategoryKind.Income ? "INTÄKTER" : "UTGIFTER";
            var sectionColor = kind == CategoryKind.Income ? "#E4F0E9" : "#F5EDE0";

            ws.Cell(row, 1).Value = sectionLabel;
            ws.Row(row).Style.Font.Bold = true;
            ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml(sectionColor);
            row++;

            var filtered = categories.Where(c => c.Kind == kind).ToList();
            decimal totalBudget = 0, totalActual = 0;

            foreach (var cat in filtered)
            {
                var actual = transactions.Where(t => t.CategoryId == cat.Id).Sum(t => t.Amount);
                var diff = cat.BudgetedAmount - actual;

                ws.Cell(row, 1).Value = cat.Name;
                ws.Cell(row, 2).Value = cat.BudgetedAmount;
                ws.Cell(row, 3).Value = actual;
                ws.Cell(row, 4).Value = diff;
                ApplyDiffColor(ws.Cell(row, 4), diff, kind);
                ApplyNumberFormat(ws.Row(row));

                totalBudget += cat.BudgetedAmount;
                totalActual += actual;
                row++;
            }

            var totalDiff = totalBudget - totalActual;
            ws.Cell(row, 1).Value = "Totalt";
            ws.Cell(row, 2).Value = totalBudget;
            ws.Cell(row, 3).Value = totalActual;
            ws.Cell(row, 4).Value = totalDiff;
            ws.Row(row).Style.Font.Bold = true;
            ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F0EA");
            ApplyDiffColor(ws.Cell(row, 4), totalDiff, kind);
            ApplyNumberFormat(ws.Row(row));
            row += 2;
        }

        ws.Columns().AdjustToContents();
    }

    private static void AddOneTimeSheet(IXLWorkbook wb, BudgetProject project, IReadOnlyList<BudgetItem> items)
    {
        var ws = wb.Worksheets.Add("Budgetposter");

        ws.Cell(1, 1).Value = project.Name;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;

        if (project.TotalCapAmount.HasValue)
        {
            ws.Cell(2, 1).Value = $"Budget: {project.TotalCapAmount:N0} kr";
            ws.Cell(2, 1).Style.Font.Bold = true;
        }

        int row = 4;
        SetHeaderRow(ws, row, ["Post", "Planerat (kr)", "Status"], "#C07A2E");
        ws.SheetView.FreezeRows(row);
        row++;

        decimal totalPlanned = 0;
        foreach (var item in items.OrderBy(i => i.SortOrder))
        {
            ws.Cell(row, 1).Value = item.Name;
            ws.Cell(row, 2).Value = item.PlannedAmount;
            ws.Cell(row, 3).Value = item.IsCompleted ? "Klar" : "Planerad";

            if (item.IsCompleted)
                ws.Row(row).Style.Font.FontColor = XLColor.FromHtml("#6E7067");

            ws.Cell(row, 2).Style.NumberFormat.Format = "# ##0";
            totalPlanned += item.PlannedAmount;
            row++;
        }

        ws.Cell(row, 1).Value = "Totalt planerat";
        ws.Cell(row, 2).Value = totalPlanned;
        ws.Cell(row, 2).Style.NumberFormat.Format = "# ##0";
        ws.Row(row).Style.Font.Bold = true;
        ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F0EA");

        ws.Columns().AdjustToContents();
    }

    private static void AddTransactionSheet(IXLWorkbook wb, IReadOnlyList<BudgetCategory> categories, IReadOnlyList<Transaction> transactions, string headerColor)
    {
        var ws = wb.Worksheets.Add("Transaktioner");

        SetHeaderRow(ws, 1, ["Datum", "Kategori", "Beskrivning", "Typ", "Belopp (kr)", "Anteckning"], headerColor);
        ws.SheetView.FreezeRows(1);

        int row = 2;
        foreach (var t in transactions.OrderByDescending(t => t.Date))
        {
            var cat = categories.FirstOrDefault(c => c.Id == t.CategoryId);
            ws.Cell(row, 1).Value = t.Date.ToString("yyyy-MM-dd");
            ws.Cell(row, 2).Value = cat?.Name ?? "-";
            ws.Cell(row, 3).Value = t.Description;
            ws.Cell(row, 4).Value = t.Kind == CategoryKind.Income ? "Intäkt" : "Utgift";
            ws.Cell(row, 5).Value = t.Amount;
            ws.Cell(row, 5).Style.NumberFormat.Format = "# ##0";
            ws.Cell(row, 6).Value = t.Note ?? "";
            row++;
        }

        ws.RangeUsed()?.SetAutoFilter();
        ws.Columns().AdjustToContents();
    }

    private static void SetHeaderRow(IXLWorksheet ws, int row, string[] headers, string bgColor)
    {
        for (int i = 0; i < headers.Length; i++)
            ws.Cell(row, i + 1).Value = headers[i];

        var range = ws.Range(row, 1, row, headers.Length);
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = XLColor.FromHtml(bgColor);
        range.Style.Font.FontColor = XLColor.White;
    }

    private static void ApplyDiffColor(IXLCell cell, decimal diff, CategoryKind kind)
    {
        // For expenses: positive diff (under budget) = green, negative = red
        // For income: negative diff (under budget) = red
        bool isGood = kind == CategoryKind.Expense ? diff >= 0 : diff >= 0;
        cell.Style.Font.FontColor = isGood
            ? XLColor.FromHtml("#2D6E47")
            : XLColor.FromHtml("#B94035");
    }

    private static void ApplyNumberFormat(IXLRow row)
    {
        foreach (var cell in row.CellsUsed())
        {
            if (cell.Value.IsNumber)
                cell.Style.NumberFormat.Format = "# ##0";
        }
    }
}
