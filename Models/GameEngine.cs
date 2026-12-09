namespace BayrakAvi.Models;

/// <summary>
/// One round of the game: a flag is hidden under one of the holes.
/// With 4 holes, finding it on try 1/2/3/4 gives 100/75/50/25 points; with more
/// holes the points drop evenly from 100 to 25. An optional guess, made before the
/// first hole is opened, adds +50 if right and -50 if wrong.
/// </summary>
public sealed class GameEngine
{
    public const int GuessBonus = 50;
    public static readonly int[] HoleCounts = [4, 6, 9];

    readonly Random random;
    readonly HashSet<int> opened = [];

    public GameEngine(Random? random = null)
    {
        this.random = random ?? Random.Shared;
        NewRound(HoleCounts[0]);
    }

    public int HoleCount { get; private set; }
    public int FlagHole { get; private set; }
    public int? Guess { get; private set; }
    public bool IsOver { get; private set; }

    public int TriesUsed => opened.Count;
    public bool CanGuess => TriesUsed == 0;
    public int NextTryPoints => PointsForTry(Math.Min(TriesUsed + 1, HoleCount), HoleCount);

    public int BasePoints => IsOver ? PointsForTry(TriesUsed, HoleCount) : 0;
    public int GuessPoints => Guess is null ? 0 : Guess == FlagHole ? GuessBonus : -GuessBonus;
    public int Score => BasePoints + GuessPoints;

    /// <summary>The last closed hole, once only one is left. The flag must be under it.</summary>
    public int? OnlyClosedHole =>
        !IsOver && TriesUsed == HoleCount - 1
            ? Enumerable.Range(1, HoleCount).First(hole => !opened.Contains(hole))
            : null;

    /// <summary>Points for finding the flag on the given try: 100 on the first, 25 on the last, rounded to 5.</summary>
    public static int PointsForTry(int tryNumber, int holeCount) =>
        (int)Math.Round((100 - 75.0 * (tryNumber - 1) / (holeCount - 1)) / 5, MidpointRounding.AwayFromZero) * 5;

    public void NewRound(int holeCount)
    {
        HoleCount = holeCount;
        FlagHole = random.Next(1, holeCount + 1);
        Guess = null;
        IsOver = false;
        opened.Clear();
    }

    /// <summary>Sets or clears the guess. Ignored once a hole has been opened.</summary>
    public void SetGuess(int? hole)
    {
        if (CanGuess) Guess = hole;
    }

    public bool CanOpen(int hole) => !IsOver && hole >= 1 && hole <= HoleCount && !opened.Contains(hole);

    /// <summary>Opens a hole and returns true if the flag was under it.</summary>
    public bool Open(int hole)
    {
        if (!CanOpen(hole)) return false;
        opened.Add(hole);
        IsOver = hole == FlagHole;
        return IsOver;
    }
}
