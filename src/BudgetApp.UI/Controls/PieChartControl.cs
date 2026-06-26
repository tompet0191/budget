using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace BudgetApp.UI.Controls;

public class PieChartControl : FrameworkElement
{
    public static readonly DependencyProperty SlicesProperty =
        DependencyProperty.Register(nameof(Slices), typeof(IReadOnlyList<PieSlice>), typeof(PieChartControl),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CenterLabelProperty =
        DependencyProperty.Register(nameof(CenterLabel), typeof(string), typeof(PieChartControl),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsOverBudgetProperty =
        DependencyProperty.Register(nameof(IsOverBudget), typeof(bool), typeof(PieChartControl),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<PieSlice>? Slices
    {
        get => (IReadOnlyList<PieSlice>?)GetValue(SlicesProperty);
        set => SetValue(SlicesProperty, value);
    }

    public string CenterLabel
    {
        get => (string)GetValue(CenterLabelProperty);
        set => SetValue(CenterLabelProperty, value);
    }

    public bool IsOverBudget
    {
        get => (bool)GetValue(IsOverBudgetProperty);
        set => SetValue(IsOverBudgetProperty, value);
    }

    private static readonly Brush s_border = Freeze(new SolidColorBrush(Color.FromRgb(0xE6, 0xE4, 0xDE)));
    private static readonly Brush s_red    = Freeze(new SolidColorBrush(Color.FromRgb(0xB9, 0x40, 0x35)));
    private static readonly Brush s_textDk = Freeze(new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x1A)));

    protected override void OnRender(DrawingContext dc)
    {
        var slices = Slices;
        if (slices == null || slices.Count == 0) return;

        double w = ActualWidth, h = ActualHeight;
        if (w < 10 || h < 10) return;

        double cx = w / 2, cy = h / 2;
        double outerR = Math.Min(cx, cy) - 2;
        double innerR = outerR * 0.60;
        if (outerR < 4) return;

        // Border-color background so any floating-point gap shows cleanly
        DrawFullDonut(dc, cx, cy, outerR, innerR, s_border);

        double angle = 0.0;
        double maxAngle = 2 * Math.PI;
        foreach (var slice in slices)
        {
            double remaining = maxAngle - angle;
            if (remaining < 0.001) break;
            double span = Math.Min(slice.Fraction * maxAngle, remaining);
            if (span < 0.001) continue;
            DrawSlice(dc, cx, cy, outerR, innerR, angle, angle + span, slice.Brush);
            angle += span;
        }

        // Center label
        string label = CenterLabel ?? "";
        if (label.Length > 0)
        {
            var labelBrush = IsOverBudget ? s_red : s_textDk;
            double dpi = GetDpi();
            var ft = new FormattedText(
                label,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Consolas,Courier New"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                outerR * 0.28,
                labelBrush,
                dpi);
            dc.DrawText(ft, new Point(cx - ft.Width / 2, cy - ft.Height / 2));
        }
    }

    private double GetDpi()
    {
        var src = PresentationSource.FromVisual(this);
        return src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
    }

    private static void DrawFullDonut(DrawingContext dc, double cx, double cy, double outerR, double innerR, Brush brush)
    {
        var geo = new CombinedGeometry(GeometryCombineMode.Exclude,
            new EllipseGeometry(new Point(cx, cy), outerR, outerR),
            new EllipseGeometry(new Point(cx, cy), innerR, innerR));
        dc.DrawGeometry(brush, null, geo);
    }

    private static void DrawSlice(DrawingContext dc, double cx, double cy,
        double outerR, double innerR, double startAngle, double endAngle, Brush brush)
    {
        double span = endAngle - startAngle;
        if (span < 0.001) return;

        if (span >= 2 * Math.PI - 0.001)
        {
            DrawFullDonut(dc, cx, cy, outerR, innerR, brush);
            return;
        }

        bool large = span > Math.PI;
        Point os  = Pt(cx, cy, outerR, startAngle);
        Point oe  = Pt(cx, cy, outerR, endAngle);
        Point ie  = Pt(cx, cy, innerR, endAngle);
        Point is_ = Pt(cx, cy, innerR, startAngle);

        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(os, isFilled: true, isClosed: true);
            ctx.ArcTo(oe,  new Size(outerR, outerR), 0, large, SweepDirection.Clockwise,        isStroked: false, isSmoothJoin: false);
            ctx.LineTo(ie,                                                                        isStroked: false, isSmoothJoin: false);
            ctx.ArcTo(is_, new Size(innerR, innerR), 0, large, SweepDirection.Counterclockwise, isStroked: false, isSmoothJoin: false);
        }
        dc.DrawGeometry(brush, null, geo);
    }

    private static Point Pt(double cx, double cy, double r, double a)
        => new(cx + r * Math.Sin(a), cy - r * Math.Cos(a));

    private static Brush Freeze(SolidColorBrush b) { b.Freeze(); return b; }
}
