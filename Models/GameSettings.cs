namespace BayrakAvi.Models;

/// <summary>Player choices from the Settings card, saved on the device.</summary>
public static class GameSettings
{
    public static readonly int[] RoundOptions = [1, 3];

    public static int HoleCount
    {
        get => Preferences.Default.Get("hole_count", GameEngine.HoleCounts[0]);
        set => Preferences.Default.Set("hole_count", value);
    }

    /// <summary>Rounds each player plays; their points are added up.</summary>
    public static int Rounds
    {
        get => Preferences.Default.Get("rounds", RoundOptions[0]);
        set => Preferences.Default.Set("rounds", value);
    }

    public static bool SoundOn
    {
        get => Preferences.Default.Get("sound_on", true);
        set => Preferences.Default.Set("sound_on", value);
    }

    /// <summary>Records are kept per mode, e.g. "4x1" = 4 holes, 1 round.</summary>
    public static string Mode => $"{HoleCount}x{Rounds}";
}
