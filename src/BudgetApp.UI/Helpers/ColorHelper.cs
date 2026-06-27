using System.Windows.Media;

namespace BudgetApp.UI.Helpers;

public static class ColorHelper
{
    public static readonly string[] Palette =
    [
        "#4A90D9", "#E07B39", "#C94B4B", "#8B6BAE", "#3A9B8F",
        "#D4A428", "#D1627E", "#6B8E6B", "#8B7355", "#5B7FA6"
    ];

    private static readonly SolidColorBrush DefaultIconBrush =
        new(Color.FromRgb(0x6E, 0x70, 0x67)); // B.Text2

    private static readonly SolidColorBrush DefaultHeaderBrush =
        new(Color.FromRgb(0xF5, 0xF2, 0xEC));

    public static string GetPaletteColor(int index) => Palette[index % Palette.Length];

    public static SolidColorBrush ToBrush(string hex)
    {
        if (string.IsNullOrEmpty(hex)) return DefaultIconBrush;
        var c = ParseHex(hex);
        return new SolidColorBrush(c);
    }

    // 22% base color + 78% white — visible pastel tint for card headers
    public static SolidColorBrush ToHeaderBrush(string hex)
    {
        if (string.IsNullOrEmpty(hex)) return DefaultHeaderBrush;
        var c = ParseHex(hex);
        var r = (byte)(c.R * 0.22 + 255 * 0.78);
        var g = (byte)(c.G * 0.22 + 255 * 0.78);
        var b = (byte)(c.B * 0.22 + 255 * 0.78);
        return new SolidColorBrush(Color.FromRgb(r, g, b));
    }

    private static Color ParseHex(string hex)
    {
        var h = hex.TrimStart('#');
        var r = Convert.ToByte(h[..2], 16);
        var g = Convert.ToByte(h[2..4], 16);
        var b = Convert.ToByte(h[4..6], 16);
        return Color.FromRgb(r, g, b);
    }
}
