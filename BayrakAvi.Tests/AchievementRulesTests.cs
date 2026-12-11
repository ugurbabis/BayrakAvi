using BayrakAvi.Models;

namespace BayrakAvi.Tests;

public class AchievementRulesTests
{
    // A finished round: the flag under hole 1, found on the given try, with an optional guess.
    static GameEngine FinishedRound(int holeCount, int foundOnTry, int? guess = null)
    {
        GameEngine game;
        for (int seed = 0; ; seed++)
        {
            game = new GameEngine(new Random(seed));
            game.NewRound(holeCount);
            if (game.FlagHole == holeCount) break;   // flag in the last hole: the other holes are empty
        }
        game.SetGuess(guess);
        for (int hole = 1; hole < foundOnTry; hole++) game.Open(hole);
        game.Open(holeCount);
        return game;
    }

    [Theory]
    [InlineData(2, 50, 3)]    // right guess: one more
    [InlineData(2, -50, 0)]   // wrong guess: starts over
    [InlineData(2, 0, 2)]     // no guess: unchanged
    public void Guess_streak(int streak, int guessPoints, int expected) =>
        Assert.Equal(expected, AchievementRules.NextGuessStreak(streak, guessPoints));

    [Fact]
    public void Every_found_flag_earns_first_flag()
    {
        var earned = AchievementRules.ForRound(FinishedRound(4, foundOnTry: 3), guessStreak: 0, allFlagsFound: false);
        Assert.Equal([AchievementRules.FirstFlag], earned);
    }

    [Fact]
    public void First_try_on_hard_also_earns_sharp_eye()
    {
        Assert.DoesNotContain(AchievementRules.SharpEye, AchievementRules.ForRound(FinishedRound(4, 1), 0, false));
        var hard = AchievementRules.ForRound(FinishedRound(9, 1), 0, false);
        Assert.Contains(AchievementRules.FirstTry, hard);
        Assert.Contains(AchievementRules.SharpEye, hard);
    }

    [Fact]
    public void Three_right_guesses_in_a_row_earn_the_streak_badge()
    {
        var round = FinishedRound(4, 2, guess: 4);
        Assert.DoesNotContain(AchievementRules.OracleStreak, AchievementRules.ForRound(round, guessStreak: 2, false));
        var earned = AchievementRules.ForRound(round, guessStreak: 3, false);
        Assert.Contains(AchievementRules.Oracle, earned);
        Assert.Contains(AchievementRules.OracleStreak, earned);
    }

    [Theory]
    [InlineData(3, false, true)]
    [InlineData(3, true, false)]
    [InlineData(1, false, false)]   // a one-round game is too short for this badge
    public void No_jokers_badge_needs_three_rounds_without_jokers(int rounds, bool jokersUsed, bool expected) =>
        Assert.Equal(expected, AchievementRules.ForGame(rounds, newRecord: false, jokersUsed).Contains(AchievementRules.NoJokers));
}
