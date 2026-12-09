using BayrakAvi.Localization;

namespace BayrakAvi.Models;

/// <summary>One finished game: total points of all its rounds and the time it took.</summary>
public record PlayerResult(string Name, int Score, TimeSpan Duration);

/// <summary>
/// A row of the results list: one row per player (same name = same player),
/// showing their best game. Ranked by score, ties broken by time.
/// </summary>
public record ResultRow(int Rank, string Name, int Score, string Detail, Color Medal)
{
    static readonly Color[] Medals = [Color.FromArgb("#F2C14E"), Color.FromArgb("#C9D1CE"), Color.FromArgb("#C98B5B")];

    public static List<ResultRow> From(IEnumerable<PlayerResult> results)
    {
        var T = Loc.Instance;
        return results
            .GroupBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(games => (Best: games.OrderByDescending(r => r.Score).ThenBy(r => r.Duration).First(), Count: games.Count()))
            .OrderByDescending(p => p.Best.Score)
            .ThenBy(p => p.Best.Duration)
            .Select((p, i) => new ResultRow(
                i + 1,
                p.Best.Name,
                p.Best.Score,
                $"{T.Format("Games", p.Count)} · {p.Best.Duration.TotalSeconds:0.0} {T["Seconds"]}",
                i < Medals.Length ? Medals[i] : (Color)Application.Current!.Resources["CardBorder"]))
            .ToList();
    }
}
