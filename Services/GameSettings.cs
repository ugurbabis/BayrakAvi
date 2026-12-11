using BayrakAvi.Models;

namespace BayrakAvi.Services;

/// <summary>Player choices from the Settings card, saved on the device.</summary>
public static class GameSettings
{
    /// <summary>Round counts offered as buttons. Any other count from 1 to <see cref="MaxRounds"/> can be typed in.</summary>
    public static readonly int[] RoundOptions = [1, 3, 5];

    public const int MaxRounds = 20;

    public static int HoleCount
    {
        get => Preferences.Default.Get("hole_count", GameEngine.HoleCounts[0]);
        set => Preferences.Default.Set("hole_count", value);
    }

    /// <summary>Rounds each player plays; their points are added up.</summary>
    public static int Rounds
    {
        get => Math.Clamp(Preferences.Default.Get("rounds", RoundOptions[0]), 1, MaxRounds);
        set => Preferences.Default.Set("rounds", Math.Clamp(value, 1, MaxRounds));
    }

    public static bool SoundOn
    {
        get => Preferences.Default.Get("sound_on", true);
        set => Preferences.Default.Set("sound_on", value);
    }

    /// <summary>The flag hidden in the holes, a <see cref="FlagDesign"/> code. Turkey by default.</summary>
    public static string FlagCode
    {
        // A flag no longer offered (Azerbaijan in older versions) falls back to Turkey.
        get
        {
            string code = Preferences.Default.Get("flag", "");
            return FlagDesign.All.Any(f => f.Code == code) ? code : FlagDesign.All[0].Code;
        }
        set
        {
            Preferences.Default.Set("flag", value);
            FlagChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    /// <summary>Raised when the player picks another flag, so every FlagView can redraw.</summary>
    public static event EventHandler? FlagChanged;

    /// <summary>The name that played last: the Achievements card shows this player's badges.</summary>
    public static string LastPlayer
    {
        get => Preferences.Default.Get("last_player", "");
        set => Preferences.Default.Set("last_player", value);
    }

    /// <summary>Records are kept per mode, e.g. "4x1" = 4 holes, 1 round.</summary>
    public static string Mode => $"{HoleCount}x{Rounds}";
}
