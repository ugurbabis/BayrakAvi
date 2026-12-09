namespace BayrakAvi.Models;

/// <summary>
/// Badges the player unlocks by playing, saved on the device. Each id has a name and a description
/// in the texts ("Ach_{id}", "AchDesc_{id}").
/// </summary>
public static class Achievements
{
    public const string FirstFlag = "first_flag", FirstTry = "first_try", Oracle = "oracle", OracleStreak = "streak3",
        SharpEye = "hard_first", Elephant = "memory", Lightning = "speed", WorldTour = "world", RecordBreaker = "record",
        NoJokers = "no_joker";

    public static readonly string[] All =
        [FirstFlag, FirstTry, Oracle, OracleStreak, SharpEye, Elephant, Lightning, WorldTour, RecordBreaker, NoJokers];

    public const int LightningScore = 300;   // Time Attack points for "Lightning"
    const int StreakLength = 3;

    public static bool IsUnlocked(string id) => Unlocked.Contains(id);

    public static int UnlockedCount => All.Count(IsUnlocked);

    /// <summary>Checks a finished round. Returns the badges unlocked just now.</summary>
    public static List<string> AfterRound(GameEngine game, GameMode mode, string flagCode)
    {
        var earned = new List<string> { FirstFlag };
        if (game.TriesUsed == 1)
        {
            earned.Add(FirstTry);
            if (game.HoleCount == GameEngine.HoleCounts[^1]) earned.Add(SharpEye);
            if (mode == GameMode.Attention) earned.Add(Elephant);
        }

        if (game.GuessPoints > 0)
        {
            earned.Add(Oracle);
            GuessStreak++;
            if (GuessStreak >= StreakLength) earned.Add(OracleStreak);
        }
        else if (game.GuessPoints < 0)
        {
            GuessStreak = 0;
        }

        var flags = FlagsFound;
        flags.Add(flagCode);
        FlagsFound = flags;
        if (FlagDesign.All.All(f => flags.Contains(f.Code))) earned.Add(WorldTour);

        return Unlock(earned);
    }

    /// <summary>Checks a finished game (all rounds, or the end of Time Attack).</summary>
    public static List<string> AfterGame(GameMode mode, int rounds, int total, bool newRecord, bool jokersUsed)
    {
        var earned = new List<string>();
        if (newRecord) earned.Add(RecordBreaker);
        if (mode == GameMode.TimeAttack && total >= LightningScore) earned.Add(Lightning);
        if (mode != GameMode.TimeAttack && rounds >= 3 && !jokersUsed) earned.Add(NoJokers);
        return Unlock(earned);
    }

    static List<string> Unlock(IEnumerable<string> ids)
    {
        var unlocked = Unlocked;
        var fresh = ids.Distinct().Where(id => !unlocked.Contains(id)).ToList();
        if (fresh.Count == 0) return fresh;
        unlocked.UnionWith(fresh);
        Unlocked = unlocked;
        return fresh;
    }

    static HashSet<string> Unlocked
    {
        get => [.. Preferences.Default.Get("achievements", "").Split(',', StringSplitOptions.RemoveEmptyEntries)];
        set => Preferences.Default.Set("achievements", string.Join(',', value));
    }

    static HashSet<string> FlagsFound
    {
        get => [.. Preferences.Default.Get("flags_found", "").Split(',', StringSplitOptions.RemoveEmptyEntries)];
        set => Preferences.Default.Set("flags_found", string.Join(',', value));
    }

    // Correct guesses in a row, across rounds and games. A round without a guess does not break it.
    static int GuessStreak
    {
        get => Preferences.Default.Get("guess_streak", 0);
        set => Preferences.Default.Set("guess_streak", value);
    }
}
