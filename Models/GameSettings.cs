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

    /// <summary>The flag hidden in the holes, a <see cref="FlagDesign"/> code. Turkey by default.</summary>
    public static string FlagCode
    {
        get => Preferences.Default.Get("flag", FlagDesign.All[0].Code);
        set
        {
            Preferences.Default.Set("flag", value);
            FlagChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    /// <summary>Raised when the player picks another flag, so every FlagView can redraw.</summary>
    public static event EventHandler? FlagChanged;

    public static GameMode GameMode
    {
        get => (GameMode)Preferences.Default.Get("game_mode", (int)GameMode.Classic);
        set => Preferences.Default.Set("game_mode", (int)value);
    }

    /// <summary>Seconds a Time Attack game lasts.</summary>
    public const int TimeAttackSeconds = 30;

    /// <summary>
    /// Records are kept per mode, e.g. "4x1" = classic, 4 holes, 1 round; "m4x1" = memory;
    /// "t4" = time attack with 4 holes (rounds do not apply there).
    /// </summary>
    public static string Mode => GameMode switch
    {
        GameMode.Attention => $"m{HoleCount}x{Rounds}",
        GameMode.TimeAttack => $"t{HoleCount}",
        _ => $"{HoleCount}x{Rounds}",
    };
}

/// <summary>Classic: as in the assignment. Attention: the flag is shown, then holes trade contents.
/// Time Attack: as many flags as possible in 30 seconds.</summary>
public enum GameMode { Classic, Attention, TimeAttack }
