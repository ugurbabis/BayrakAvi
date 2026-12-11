using BayrakAvi.Localization;

namespace BayrakAvi.Models;

/// <summary>A row of the leaderboard as it is shown: rank, medal colour, name, score and details.</summary>
/// <remarks><see cref="FlagCode"/>: the flag of that best game (Turkey for games saved before flags were kept).</remarks>
public record LeaderboardRow(int Rank, string Name, int Score, string Detail, Color Medal, bool IsFirst, string FlagCode)
{
    static readonly Color[] Medals = [Color.FromArgb("#F2C14E"), Color.FromArgb("#C9D1CE"), Color.FromArgb("#C98B5B")];

    // Games saved before flags were kept, or with a flag no longer offered, count as Turkey.
    static string FlagOf(PlayerResult r) => FlagDesign.All.FirstOrDefault(f => f.Code == r.Flag)?.Code ?? FlagDesign.All[0].Code;

    /// <summary>Rows for one mode: one per player (their best game), best first.</summary>
    public static List<LeaderboardRow> From(IEnumerable<PlayerResult> results, string mode)
    {
        var T = Loc.Instance;
        var games = results.Where(r => r.Mode == mode).ToList();
        return Ranking.BestPerPlayer(games)
            .Select((r, i) => new LeaderboardRow(
                i + 1,
                r.Name,
                r.Score,
                $"{T[$"Flag_{FlagOf(r)}"]} · {T.Format("Games", games.Count(g => Ranking.SamePlayer(g.Name, r.Name)))} · {r.Duration.TotalSeconds:0.0} {T["Seconds"]}",
                i < Medals.Length ? Medals[i] : (Color)Application.Current!.Resources["CardBorder"],
                i == 0,
                FlagOf(r)))
            .ToList();
    }
}
