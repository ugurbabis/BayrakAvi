using BayrakAvi.Services;

namespace BayrakAvi.WinUI;

/// <summary>
/// WinUI paints focus lines (e.g. under a text box) and switches in the Windows accent colour, which differs on
/// every PC. Inside the app it is set to the accent of this run's <see cref="ColorTheme"/>, before any page loads.
/// </summary>
static class WinAccent
{
    public static void Apply(Microsoft.UI.Xaml.ResourceDictionary resources, ColorTheme theme)
    {
        Color c = theme.Accent;
        resources["SystemAccentColor"] = ToWin(c);
        resources["SystemAccentColorLight1"] = ToWin(ColorTheme.Mix(c, Colors.White, 0.2f));
        resources["SystemAccentColorLight2"] = ToWin(c);   // the focus line of a text box uses this one
        resources["SystemAccentColorLight3"] = ToWin(ColorTheme.Mix(c, Colors.White, 0.5f));
        resources["SystemAccentColorDark1"] = ToWin(ColorTheme.Mix(c, Colors.Black, 0.15f));
        resources["SystemAccentColorDark2"] = ToWin(ColorTheme.Mix(c, Colors.Black, 0.3f));
        resources["SystemAccentColorDark3"] = ToWin(ColorTheme.Mix(c, Colors.Black, 0.45f));
    }

    static Windows.UI.Color ToWin(Color c)
    {
        c.ToRgba(out byte r, out byte g, out byte b, out byte a);
        return Windows.UI.Color.FromArgb(a, r, g, b);
    }
}
