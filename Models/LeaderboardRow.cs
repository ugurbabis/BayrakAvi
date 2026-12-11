using BayrakAvi.Localization;

namespace BayrakAvi.Models;

/// <summary>A row of the leaderboard as it is shown: rank, medal colour, name, score and details.</summary>
public record LeaderboardRow(int Rank, string Name, int Score, string Detail, Color Medal, bool IsFirst)
{
    static readonly Color[] Medals = [Color.FromArgb("#F2C14E"), Color.FromArgb("#C9D1CE"), Color.FromArgb("#C98B5B")];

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
                $"{T.Format("Games", games.Count(g => Ranking.SamePlayer(g.Name, r.Name)))} · {r.Duration.TotalSeconds:0.0} {T["Seconds"]}",
                i < Medals.Length ? Medals[i] : (Color)Application.Current!.Resources["CardBorder"],
                i == 0))
            .ToList();
    }
}
