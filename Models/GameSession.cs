namespace BayrakAvi.Models;

/// <summary>
/// One player's game: their name, the points of each round and the two jokers.
/// A round itself (holes, flag, guess) is <see cref="GameEngine"/>; this class strings the rounds together.
/// Pure C# (no MAUI), so it is unit tested in BayrakAvi.Tests.
/// </summary>
public sealed class GameSession
{
    readonly List<int> roundScores = [];

    public string Player { get; private set; } = "";

    /// <summary>Rounds this game has (1 or 3), fixed when the game starts.</summary>
    public int Rounds { get; private set; } = 1;

    public IReadOnlyList<int> RoundScores => roundScores;

    public int RoundsPlayed => roundScores.Count;

    /// <summary>The round being played now, counted from 1.</summary>
    public int CurrentRound => RoundsPlayed + 1;

    public int Total => roundScores.Sum();

    /// <summary>All rounds are played: the game's total can be saved.</summary>
    public bool IsFinished => RoundsPlayed >= Rounds;

    // Each joker can be used once per game (not once per round).
    public bool RemoveJokerLeft { get; private set; }
    public bool HintJokerLeft { get; private set; }
    public bool JokersUsed => !RemoveJokerLeft || !HintJokerLeft;

    /// <summary>The hint joker's answer in the current round (is the flag under an odd number?), or null.</summary>
    public bool? HintOdd { get; private set; }

    public void Start(string player, int rounds)
    {
        if (rounds < 1) throw new ArgumentOutOfRangeException(nameof(rounds));
        Player = player;
        Rounds = rounds;
        roundScores.Clear();
        RemoveJokerLeft = HintJokerLeft = true;
        HintOdd = null;
    }

    /// <summary>Called when a new round starts: the last round's hint no longer applies.</summary>
    public void BeginRound() => HintOdd = null;

    public void EndRound(int score)
    {
        if (IsFinished) throw new InvalidOperationException("The game is already over.");
        roundScores.Add(score);
    }

    public void UseRemoveJoker() => RemoveJokerLeft = false;

    public void UseHintJoker(bool flagIsOdd)
    {
        HintJokerLeft = false;
        HintOdd = flagIsOdd;
    }
}
