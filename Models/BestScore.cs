namespace BayrakAvi.Models;

/// <summary>
/// All-time best score for each game mode, saved on the device. Unlike the results
/// list, it survives "Reset" and closing the app.
/// </summary>
public static class BestScore
{
    public record Entry(int Score, string Name);

    public static Entry? Get(string mode) =>
        Preferences.Default.ContainsKey(ScoreKey(mode))
            ? new Entry(Preferences.Default.Get(ScoreKey(mode), 0), Preferences.Default.Get(NameKey(mode), ""))
            : null;

    /// <summary>Saves the result if it beats the record of its mode. Returns true for a new record.</summary>
    public static bool TrySave(string mode, PlayerResult result)
    {
        if (Get(mode) is { } best && result.Score <= best.Score) return false;
        Preferences.Default.Set(ScoreKey(mode), result.Score);
        Preferences.Default.Set(NameKey(mode), result.Name);
        return true;
    }

    public static void ClearAll()
    {
        foreach (int holes in GameEngine.HoleCounts)
            foreach (int rounds in GameSettings.RoundOptions)
            {
                Preferences.Default.Remove(ScoreKey($"{holes}x{rounds}"));
                Preferences.Default.Remove(NameKey($"{holes}x{rounds}"));
            }
    }

    static string ScoreKey(string mode) => $"best_score_{mode}";
    static string NameKey(string mode) => $"best_name_{mode}";
}
