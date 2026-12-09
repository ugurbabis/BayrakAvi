namespace BayrakAvi.Models;

/// <summary>When a finished game becomes the new record of its mode. No MAUI types, so it can be unit tested.</summary>
public static class RecordRules
{
    /// <summary>
    /// A record needs more than 0 points. It beats the old record with more points,
    /// or with the same points in less time (the results list ranks the same way).
    /// </summary>
    public static bool IsNewRecord(int score, TimeSpan time, int? bestScore, TimeSpan? bestTime) =>
        score > 0 && (bestScore is not int best || score > best || (score == best && bestTime is TimeSpan t && time < t));
}
