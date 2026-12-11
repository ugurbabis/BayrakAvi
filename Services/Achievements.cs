using BayrakAvi.Models;

namespace BayrakAvi.Services;

/// <summary>
/// Badges each player (account = name, see <see cref="Ranking.NameKey"/>) has unlocked, saved on the device.
/// Which badge a round earns is decided in <see cref="AchievementRules"/>; this class only remembers.
/// </summary>
public static class Achievements
{
    public static string[] All => AchievementRules.All;

    public static bool IsUnlocked(string player, string id) => Unlocked(player).Contains(id);

    public static int UnlockedCount(string player) => All.Count(id => IsUnlocked(player, id));

    /// <summary>Records a finished round. Returns the badges unlocked just now.</summary>
    public static List<string> AfterRound(string player, GameEngine round, string flagCode)
    {
        int streak = AchievementRules.NextGuessStreak(Preferences.Default.Get(Key("guess_streak", player), 0), round.GuessPoints);
        Preferences.Default.Set(Key("guess_streak", player), streak);

        var flags = ReadSet(Key("flags_found", player));
        flags.Add(flagCode);
        WriteSet(Key("flags_found", player), flags);
        bool allFlags = FlagDesign.All.All(f => flags.Contains(f.Code));

        return Unlock(player, AchievementRules.ForRound(round, streak, allFlags));
    }

    /// <summary>Records a finished game (all its rounds). Returns the badges unlocked just now.</summary>
    public static List<string> AfterGame(string player, int rounds, bool newRecord, bool jokersUsed) =>
        Unlock(player, AchievementRules.ForGame(rounds, newRecord, jokersUsed));

    /// <summary>Deletes the progress of one player (deleted from the leaderboard).</summary>
    public static void ForgetPlayer(string player)
    {
        string name = Ranking.NameKey(player);
        foreach (string what in new[] { "achievements", "flags_found", "guess_streak" })
            Preferences.Default.Remove($"{what}_{name}");
        var players = ReadSet("players");
        if (players.Remove(name)) WriteSet("players", players);
    }

    /// <summary>Deletes the progress of every player (with Reset).</summary>
    public static void ForgetAllPlayers()
    {
        foreach (string player in ReadSet("players"))
            foreach (string what in new[] { "achievements", "flags_found", "guess_streak" })
                Preferences.Default.Remove($"{what}_{player}");
        Preferences.Default.Remove("players");
    }

    static List<string> Unlock(string player, IEnumerable<string> ids)
    {
        var unlocked = Unlocked(player);
        var fresh = ids.Distinct().Where(id => !unlocked.Contains(id)).ToList();
        if (fresh.Count == 0) return fresh;
        unlocked.UnionWith(fresh);
        WriteSet(Key("achievements", player), unlocked);
        return fresh;
    }

    static HashSet<string> Unlocked(string player) => ReadSet(Key("achievements", player));

    // e.g. "achievements_ismail". Every player who gets a key is listed under "players", so Reset can find them.
    static string Key(string what, string player)
    {
        string name = Ranking.NameKey(player);
        var players = ReadSet("players");
        if (players.Add(name)) WriteSet("players", players);
        return $"{what}_{name}";
    }

    static HashSet<string> ReadSet(string key) =>
        [.. Preferences.Default.Get(key, "").Split(',', StringSplitOptions.RemoveEmptyEntries)];

    static void WriteSet(string key, HashSet<string> value) => Preferences.Default.Set(key, string.Join(',', value));
}
