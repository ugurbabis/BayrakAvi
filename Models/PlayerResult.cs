using System.Globalization;

namespace BayrakAvi.Models;

/// <summary>
/// One finished game: total points of all its rounds, the time it took, its mode
/// (e.g. "6x3" = 6 holes, 3 rounds) and the flag that was searched for (a <c>FlagDesign</c> code).
/// <paramref name="PlayedAt"/> is <see cref="DateTime.MinValue"/> for records kept from before the
/// leaderboard existed; <paramref name="Flag"/> is null for games saved before the flag was kept.
/// </summary>
public record PlayerResult(string Name, int Score, TimeSpan Duration, string Mode, DateTime PlayedAt, string? Flag = null);

/// <summary>Leaderboard rules. Pure C# (no MAUI), so they are unit tested.</summary>
public static class Ranking
{
    /// <summary>Best first: higher score, and on equal score the shorter time (the same rule as <see cref="RecordRules"/>).</summary>
    public static List<PlayerResult> Sort(IEnumerable<PlayerResult> results) =>
        [.. results.OrderByDescending(r => r.Score).ThenBy(r => r.Duration)];

    /// <summary>The record of a mode: its best game with more than 0 points, or null.</summary>
    public static PlayerResult? Best(IEnumerable<PlayerResult> results, string mode) =>
        Sort(results.Where(r => r.Mode == mode && r.Score > 0)).FirstOrDefault();

    static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>
    /// A name is an account: the same name always means the same player, whatever the case or the spaces.
    /// "Ismail", "ISMAIL", "İsmail" and "ismail" are one player (I, ı, İ and i count as the same letter,
    /// so it works whether the name is typed with a Turkish or an English keyboard).
    /// </summary>
    public static string NameKey(string name) =>
        string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToLower(Turkish).Replace('ı', 'i');

    public static bool SamePlayer(string a, string b) => NameKey(a) == NameKey(b);

    /// <summary>One row per player: each player's best game, best first.</summary>
    public static List<PlayerResult> BestPerPlayer(IEnumerable<PlayerResult> results) =>
        Sort(results.GroupBy(r => NameKey(r.Name)).Select(games => Sort(games)[0]));

    /// <summary>"6x3" -> (6, 3). Used to show and filter the leaderboard by difficulty and rounds.</summary>
    public static (int Holes, int Rounds) ParseMode(string mode)
    {
        var parts = mode.Split('x');
        return (int.Parse(parts[0]), int.Parse(parts[1]));
    }
}
