using BayrakAvi.Models;

namespace BayrakAvi.Services;

/// <summary>
/// All-time best score for each game mode, saved on the device. Unlike the results
/// list, it survives "Reset" and closing the app.
/// </summary>
public static class BestScore
{
    public record Entry(int Score, string Name, TimeSpan? Time);

    public static Entry? Get(string mode)
    {
        if (!Preferences.Default.ContainsKey(ScoreKey(mode))) return null;
        TimeSpan? time = Preferences.Default.ContainsKey(TimeKey(mode))
            ? TimeSpan.FromSeconds(Preferences.Default.Get(TimeKey(mode), 0.0))
            : null;   // records saved before times were kept
        return new Entry(Preferences.Default.Get(ScoreKey(mode), 0), Preferences.Default.Get(NameKey(mode), ""), time);
    }

    /// <summary>Saves the result if it is a new record of its mode (see <see cref="RecordRules"/>). Returns true if so.</summary>
    public static bool TrySave(string mode, PlayerResult result)
    {
        var best = Get(mode);
        if (!RecordRules.IsNewRecord(result.Score, result.Duration, best?.Score, best?.Time)) return false;
        Preferences.Default.Set(ScoreKey(mode), result.Score);
        Preferences.Default.Set(NameKey(mode), result.Name);
        Preferences.Default.Set(TimeKey(mode), result.Duration.TotalSeconds);
        return true;
    }

    /// <summary>Removes every record, also those of game modes that no longer exist.</summary>
    public static void ClearAll()
    {
        foreach (int holes in GameEngine.HoleCounts)
        {
            foreach (int rounds in GameSettings.RoundOptions)
            {
                Remove($"{holes}x{rounds}");
                Remove($"m{holes}x{rounds}");   // old Memory mode
            }
            Remove($"t{holes}");                // old Time Attack mode
        }
    }

    static void Remove(string mode)
    {
        Preferences.Default.Remove(ScoreKey(mode));
        Preferences.Default.Remove(NameKey(mode));
        Preferences.Default.Remove(TimeKey(mode));
    }

    static string ScoreKey(string mode) => $"best_score_{mode}";
    static string NameKey(string mode) => $"best_name_{mode}";
    static string TimeKey(string mode) => $"best_time_{mode}";
}
