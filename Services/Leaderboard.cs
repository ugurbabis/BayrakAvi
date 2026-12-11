using System.Text.Json;
using BayrakAvi.Models;

namespace BayrakAvi.Services;

/// <summary>
/// Every finished game, saved on the device as JSON (Preferences), so it survives closing the app.
/// The record of a mode is simply the top of its list. Ordering and name rules are in <see cref="Ranking"/>.
/// </summary>
public static class Leaderboard
{
    const string Key = "leaderboard";

    static List<PlayerResult>? cache;

    public static IReadOnlyList<PlayerResult> All => cache ??= Load();

    public static PlayerResult? Best(string mode) => Ranking.Best(All, mode);

    /// <summary>Every game of one player (any mode), oldest first.</summary>
    public static List<PlayerResult> GamesOf(string name) => [.. All.Where(r => Ranking.SamePlayer(r.Name, name))];

    /// <summary>Saves a finished game. Returns true if it is a new record of its mode.</summary>
    public static bool Add(PlayerResult result)
    {
        var best = Best(result.Mode);
        bool newRecord = RecordRules.IsNewRecord(result.Score, result.Duration, best?.Score, best?.Duration);
        cache = [.. All, result];
        Save();
        return newRecord;
    }

    /// <summary>Deletes every game of one player, in every mode (name rules: <see cref="Ranking.SamePlayer"/>).</summary>
    public static void RemovePlayer(string name)
    {
        cache = [.. All.Where(r => !Ranking.SamePlayer(r.Name, name))];
        Save();
    }

    /// <summary>Deletes every game and record (also those kept from older versions).</summary>
    public static void Clear()
    {
        cache = [];
        Save();
        RemoveOldRecords();
    }

    static void Save() => Preferences.Default.Set(Key, JsonSerializer.Serialize(cache));

    static List<PlayerResult> Load()
    {
        string json = Preferences.Default.Get(Key, "");
        if (json.Length > 0)
        {
            try { return JsonSerializer.Deserialize<List<PlayerResult>>(json) ?? []; }
            catch (JsonException) { return []; }   // a damaged file: start a new list rather than crash
        }

        // First start after an update: the old version kept only one record per mode. Move them over.
        var imported = new List<PlayerResult>();
        foreach (int holes in GameEngine.HoleCounts)
            foreach (int rounds in new[] { 1, 3 })
            {
                string mode = $"{holes}x{rounds}";
                if (!Preferences.Default.ContainsKey($"best_score_{mode}")) continue;
                imported.Add(new PlayerResult(
                    Preferences.Default.Get($"best_name_{mode}", ""),
                    Preferences.Default.Get($"best_score_{mode}", 0),
                    TimeSpan.FromSeconds(Preferences.Default.Get($"best_time_{mode}", 0.0)),
                    mode,
                    DateTime.MinValue));
            }
        cache = imported;
        Save();
        RemoveOldRecords();
        return imported;
    }

    // Keys of older versions: one record per mode, and the removed Memory and Time Attack modes.
    static void RemoveOldRecords()
    {
        foreach (int holes in GameEngine.HoleCounts)
        {
            foreach (int rounds in new[] { 1, 3 })
                foreach (string mode in new[] { $"{holes}x{rounds}", $"m{holes}x{rounds}" })
                    foreach (string prefix in new[] { "best_score_", "best_name_", "best_time_" })
                        Preferences.Default.Remove(prefix + mode);
            foreach (string prefix in new[] { "best_score_", "best_name_", "best_time_" })
                Preferences.Default.Remove($"{prefix}t{holes}");
        }
        Preferences.Default.Remove("achievements");   // before accounts, badges were kept for the whole device
        Preferences.Default.Remove("flags_found");
    }
}
