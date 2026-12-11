using BayrakAvi.Models;

namespace BayrakAvi.Services;

/// <summary>
/// Badges the player has unlocked, saved on the device (Preferences).
/// Which badge a round earns is decided in <see cref="AchievementRules"/>; this class only remembers.
/// </summary>
public static class Achievements
{
    public static string[] All => AchievementRules.All;

    public static bool IsUnlocked(string id) => Unlocked.Contains(id);

    public static int UnlockedCount => All.Count(IsUnlocked);

    /// <summary>Records a finished round. Returns the badges unlocked just now.</summary>
    public static List<string> AfterRound(GameEngine round, string flagCode, string player)
    {
        int streak = AchievementRules.NextGuessStreak(GetGuessStreak(player), round.GuessPoints);
        SetGuessStreak(player, streak);

        var flags = FlagsFound;
        flags.Add(flagCode);
        FlagsFound = flags;
        bool allFlags = FlagDesign.All.All(f => flags.Contains(f.Code));

        return Unlock(AchievementRules.ForRound(round, streak, allFlags));
    }

    /// <summary>Records a finished game (all its rounds). Returns the badges unlocked just now.</summary>
    public static List<string> AfterGame(int rounds, bool newRecord, bool jokersUsed) =>
        Unlock(AchievementRules.ForGame(rounds, newRecord, jokersUsed));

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
        get => ReadSet("achievements");
        set => WriteSet("achievements", value);
    }

    static HashSet<string> FlagsFound
    {
        get => ReadSet("flags_found");
        set => WriteSet("flags_found", value);
    }

    static HashSet<string> ReadSet(string key) =>
        [.. Preferences.Default.Get(key, "").Split(',', StringSplitOptions.RemoveEmptyEntries)];

    static void WriteSet(string key, HashSet<string> value) => Preferences.Default.Set(key, string.Join(',', value));

    // Correct guesses in a row by one player (same name = same player), across rounds and games.
    // Kept per player: several people take turns on one device.
    static int GetGuessStreak(string player) => Preferences.Default.Get(StreakKey(player), 0);

    static void SetGuessStreak(string player, int value) => Preferences.Default.Set(StreakKey(player), value);

    static string StreakKey(string player) => $"guess_streak_{player.Trim().ToLowerInvariant()}";
}
