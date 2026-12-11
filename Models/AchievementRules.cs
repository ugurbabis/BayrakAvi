namespace BayrakAvi.Models;

/// <summary>
/// When each badge is earned. Only the rules, nothing is saved here: <c>Services/Achievements.cs</c>
/// keeps what is unlocked on the device. Pure C# (no MAUI), so it is unit tested.
/// Each id has a name and a description in the texts ("Ach_{id}", "AchDesc_{id}").
/// </summary>
public static class AchievementRules
{
    public const string FirstFlag = "first_flag", FirstTry = "first_try", Oracle = "oracle", OracleStreak = "streak3",
        SharpEye = "hard_first", WorldTour = "world", RecordBreaker = "record",
        NoJokers = "no_joker";

    public static readonly string[] All =
        [FirstFlag, FirstTry, Oracle, OracleStreak, SharpEye, WorldTour, RecordBreaker, NoJokers];

    public const int StreakLength = 3;

    /// <summary>
    /// Correct guesses in a row after this round: a right guess adds one, a wrong one starts over,
    /// a round without a guess leaves it as it was.
    /// </summary>
    public static int NextGuessStreak(int streak, int guessPoints) =>
        guessPoints > 0 ? streak + 1 : guessPoints < 0 ? 0 : streak;

    /// <summary>Badges a finished round earns (some may already be unlocked).</summary>
    public static List<string> ForRound(GameEngine round, int guessStreak, bool allFlagsFound)
    {
        var earned = new List<string> { FirstFlag };
        if (round.TriesUsed == 1)
        {
            earned.Add(FirstTry);
            if (round.HoleCount == GameEngine.HoleCounts[^1]) earned.Add(SharpEye);
        }
        if (round.GuessPoints > 0) earned.Add(Oracle);
        if (round.GuessPoints > 0 && guessStreak >= StreakLength) earned.Add(OracleStreak);
        if (allFlagsFound) earned.Add(WorldTour);
        return earned;
    }

    /// <summary>Badges a finished game (all its rounds) earns.</summary>
    public static List<string> ForGame(int rounds, bool newRecord, bool jokersUsed)
    {
        var earned = new List<string>();
        if (newRecord) earned.Add(RecordBreaker);
        if (rounds >= 3 && !jokersUsed) earned.Add(NoJokers);
        return earned;
    }
}
