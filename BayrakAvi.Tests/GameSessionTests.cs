using BayrakAvi.Models;

namespace BayrakAvi.Tests;

public class GameSessionTests
{
    [Fact]
    public void Start_gives_both_jokers_and_no_rounds()
    {
        var session = new GameSession();
        session.Start("Ada", 3);

        Assert.Equal("Ada", session.Player);
        Assert.Equal(1, session.CurrentRound);
        Assert.Equal(0, session.Total);
        Assert.True(session.RemoveJokerLeft);
        Assert.True(session.HintJokerLeft);
        Assert.False(session.JokersUsed);
        Assert.False(session.IsFinished);
    }

    [Fact]
    public void Round_scores_add_up_and_the_game_ends_after_the_last_round()
    {
        var session = new GameSession();
        session.Start("Ada", 3);

        session.EndRound(100);
        session.EndRound(-25);
        Assert.False(session.IsFinished);
        Assert.Equal(3, session.CurrentRound);

        session.EndRound(50);
        Assert.True(session.IsFinished);
        Assert.Equal(125, session.Total);
        Assert.Equal([100, -25, 50], session.RoundScores);
        Assert.Throws<InvalidOperationException>(() => session.EndRound(10));
    }

    [Fact]
    public void Jokers_last_the_whole_game_but_the_hint_answer_only_one_round()
    {
        var session = new GameSession();
        session.Start("Ada", 3);

        session.UseHintJoker(flagIsOdd: true);
        Assert.True(session.HintOdd);
        Assert.False(session.HintJokerLeft);
        Assert.True(session.JokersUsed);

        session.EndRound(100);
        session.BeginRound();
        Assert.Null(session.HintOdd);          // the answer was about the last round's flag
        Assert.False(session.HintJokerLeft);   // but the joker does not come back
    }

    [Fact]
    public void A_new_game_resets_scores_and_jokers()
    {
        var session = new GameSession();
        session.Start("Ada", 1);
        session.UseRemoveJoker();
        session.EndRound(75);

        session.Start("Can", 1);
        Assert.Equal("Can", session.Player);
        Assert.Empty(session.RoundScores);
        Assert.True(session.RemoveJokerLeft);
        Assert.False(session.JokersUsed);
    }
}
