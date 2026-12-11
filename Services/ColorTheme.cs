namespace BayrakAvi.Services;

/// <summary>One colour scheme: the same design, another accent colour.</summary>
/// <remarks><see cref="Key"/> also names the celebration frames of this colour (celebrate_{Key}_00.png ...).</remarks>
public record ColorTheme(string Key, Color Accent)
{
    /// <summary>The five schemes. Bright enough to carry black text (OnAccent) on a black page.</summary>
    public static readonly ColorTheme[] All =
    [
        new("green", Color.FromArgb("#4CC44C")),
        new("blue", Color.FromArgb("#3B9CFF")),
        new("purple", Color.FromArgb("#B77CFF")),
        new("pink", Color.FromArgb("#FF5C8A")),
        new("teal", Color.FromArgb("#2FD0C4")),
    ];

    const string LastKey = "last_theme";

    static ColorTheme? current;

    /// <summary>
    /// The scheme of this run: picked at random when the app starts, never the same as last time,
    /// so every start looks a little different.
    /// </summary>
    public static ColorTheme Current => current ??= PickNew();

    static ColorTheme PickNew()
    {
        string last = Preferences.Default.Get(LastKey, "");
        var choices = All.Where(t => t.Key != last).ToArray();
        var picked = choices[Random.Shared.Next(choices.Length)];
        Preferences.Default.Set(LastKey, picked.Key);
        return picked;
    }

    /// <summary>The accent over the black page at low strength: badges, unlocked achievements.</summary>
    public Color Soft => Mix(Colors.Black, Accent, 0.16f);

    /// <summary>Puts this scheme into the app's resources. XAML reads them as DynamicResource Accent, AccentSoft.</summary>
    public void Apply(ResourceDictionary resources)
    {
        resources["Accent"] = Accent;
        resources["AccentSoft"] = Soft;
        resources["OnAccent"] = Colors.Black;
    }

    /// <summary>a, moved t of the way towards b (0: a, 1: b).</summary>
    public static Color Mix(Color a, Color b, float t) =>
        new(a.Red + (b.Red - a.Red) * t, a.Green + (b.Green - a.Green) * t, a.Blue + (b.Blue - a.Blue) * t);
}
