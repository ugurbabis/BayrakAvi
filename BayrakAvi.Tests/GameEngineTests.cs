using BayrakAvi.Models;

namespace BayrakAvi.Tests;

public class GameEngineTests
{
    // A round with a known flag hole: tries seeds until the engine hides the flag there.
    static GameEngine RoundWithFlagAt(int flagHole, int holeCount)
    {
        for (int seed = 0; ; seed++)
        {
            var game = new GameEngine(new Random(seed));
            game.NewRound(holeCount);
            if (game.FlagHole == flagHole) return game;
        }
    }

    [Theory]
    [InlineData(4, new[] { 100, 75, 50, 25 })]
    [InlineData(6, new[] { 100, 85, 70, 55, 40, 25 })]
    [InlineData(9, new[] { 100, 90, 80, 70, 65, 55, 45, 35, 25 })]
    public void Points_drop_evenly_from_100_to_25(int holes, int[] expected)
    {
        var points = Enumerable.Range(1, holes).Select(tryNumber => GameEngine.PointsForTry(tryNumber, holes));
        Assert.Equal(expected, points);
    }

    [Fact]
    public void Flag_is_always_under_one_of_the_holes()
    {
        var game = new GameEngine(new Random(1));
        foreach (int holes in GameEngine.HoleCounts)
            for (int i = 0; i < 200; i++)
            {
                game.NewRound(holes);
                Assert.InRange(game.FlagHole, 1, holes);
            }
    }

    [Fact]
    public void Finding_the_flag_on_the_first_try_with_a_right_guess_scores_150()
    {
        var game = RoundWithFlagAt(2, 4);
        game.SetGuess(2);
        Assert.True(game.Open(2));
        Assert.Equal(100, game.BasePoints);
        Assert.Equal(GameEngine.GuessBonus, game.GuessPoints);
        Assert.Equal(150, game.Score);
    }

    [Fact]
    public void A_wrong_guess_costs_50_and_the_score_can_go_below_zero()
    {
        var game = RoundWithFlagAt(4, 4);
        game.SetGuess(1);
        game.Open(1);
        game.Open(2);
        game.Open(3);
        Assert.True(game.Open(4));
        Assert.Equal(25 - 50, game.Score);
    }

    [Fact]
    public void The_guess_is_locked_once_a_hole_is_opened()
    {
        var game = RoundWithFlagAt(3, 4);
        game.Open(1);
        Assert.False(game.CanGuess);
        game.SetGuess(3);
        Assert.Null(game.Guess);
    }

    [Fact]
    public void A_hole_opens_only_once_and_nothing_opens_after_the_flag_is_found()
    {
        var game = RoundWithFlagAt(1, 4);
        Assert.False(game.CanOpen(0));
        Assert.False(game.CanOpen(5));
        Assert.True(game.Open(1));
        Assert.False(game.CanOpen(1));
        Assert.False(game.CanOpen(2));
    }

    [Fact]
    public void When_one_lid_is_left_it_is_the_flag()
    {
        var game = RoundWithFlagAt(3, 4);
        game.Open(1);
        Assert.Null(game.OnlyClosedHole);
        game.Open(2);
        game.Open(4);
        Assert.Equal(3, game.OnlyClosedHole);
    }

    [Fact]
    public void Remove_joker_never_takes_the_flag_and_uses_no_try()
    {
        for (int seed = 0; seed < 300; seed++)
        {
            var game = new GameEngine(new Random(seed));
            game.NewRound(6);
            int? removed = game.RemoveEmptyHole();
            Assert.NotNull(removed);
            Assert.NotEqual(game.FlagHole, removed);
            Assert.False(game.CanOpen(removed!.Value));
            Assert.Equal(0, game.TriesUsed);
            Assert.False(game.CanGuess);   // a joker closes the guess for the round
        }
    }

    [Fact]
    public void Remove_joker_needs_three_closed_holes()
    {
        var game = RoundWithFlagAt(4, 4);
        game.Open(1);
        Assert.True(game.CanRemoveEmpty);   // 2, 3, 4 closed
        game.Open(2);
        Assert.False(game.CanRemoveEmpty);  // 3, 4 closed: removing one would give the flag away
        Assert.Null(game.RemoveEmptyHole());
    }

    [Fact]
    public void A_removed_hole_does_not_count_when_one_lid_is_left()
    {
        var game = RoundWithFlagAt(4, 4);
        game.Open(1);
        int removed = game.RemoveEmptyHole()!.Value;   // 2 or 3
        int other = removed == 2 ? 3 : 2;
        Assert.Null(game.OnlyClosedHole);              // still two closed: the other one and 4
        game.Open(other);
        Assert.Equal(4, game.OnlyClosedHole);
        Assert.Equal(2, game.TriesUsed);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void Hint_joker_tells_odd_or_even(int flagHole, bool odd)
    {
        var game = RoundWithFlagAt(flagHole, 6);
        Assert.Equal(odd, game.HintFlagIsOdd());
        Assert.False(game.CanGuess);
    }

    [Fact]
    public void A_guess_made_before_a_joker_still_counts()
    {
        var game = RoundWithFlagAt(2, 4);
        game.SetGuess(2);
        game.HintFlagIsOdd();
        game.SetGuess(1);   // ignored: guessing is closed now
        Assert.Equal(2, game.Guess);
        game.Open(2);
        Assert.Equal(GameEngine.GuessBonus, game.GuessPoints);
    }

    [Fact]
    public void A_new_round_clears_everything()
    {
        var game = RoundWithFlagAt(1, 4);
        game.SetGuess(1);
        game.Open(1);
        game.NewRound(9);
        Assert.Equal(9, game.HoleCount);
        Assert.Equal(0, game.TriesUsed);
        Assert.Null(game.Guess);
        Assert.False(game.IsOver);
        Assert.True(game.CanGuess);
        Assert.Equal(9, game.ClosedHoles.Count());
    }
}
