using BayrakAvi.Models;

namespace BayrakAvi.Tests;

public class RankingTests
{
    static PlayerResult Game(string name, int score, double seconds, string mode = "4x1") =>
        new(name, score, TimeSpan.FromSeconds(seconds), mode, new DateTime(2026, 12, 11));

    [Fact]
    public void Higher_score_first_then_shorter_time()
    {
        var sorted = Ranking.Sort([Game("A", 75, 9), Game("B", 100, 20), Game("C", 75, 5)]);
        Assert.Equal(["B", "C", "A"], sorted.Select(r => r.Name));
    }

    [Fact]
    public void The_record_is_the_best_game_of_its_mode_only()
    {
        var games = new[] { Game("A", 100, 9, "4x1"), Game("B", 300, 30, "4x3"), Game("C", 90, 4, "4x1") };
        Assert.Equal("A", Ranking.Best(games, "4x1")?.Name);
        Assert.Equal("B", Ranking.Best(games, "4x3")?.Name);
        Assert.Null(Ranking.Best(games, "9x5"));
    }

    [Fact]
    public void A_game_without_points_is_never_the_record()
    {
        Assert.Null(Ranking.Best([Game("A", 0, 9), Game("B", -25, 3)], "4x1"));
    }

    [Theory]
    [InlineData("Ada", "ada")]
    [InlineData("Ada", "  ADA ")]           // case and spaces around do not make a new player
    [InlineData("Ali Can", "ali   can")]    // nor extra spaces inside
    [InlineData("İsmail", "ismail")]        // Turkish keyboard
    [InlineData("ISMAIL", "ismail")]        // English keyboard
    [InlineData("Işık", "IŞIK")]
    public void Same_name_in_any_case_is_the_same_player(string a, string b) => Assert.True(Ranking.SamePlayer(a, b));

    [Fact]
    public void Different_names_are_different_players() => Assert.False(Ranking.SamePlayer("Ada", "Ada2"));

    [Fact]
    public void The_leaderboard_shows_each_player_once_with_their_best_game()
    {
        var rows = Ranking.BestPerPlayer([Game("Ada", 50, 9), Game("ada", 100, 12), Game("Can", 75, 5)]);
        Assert.Equal([100, 75], rows.Select(r => r.Score));
    }

    [Fact]
    public void Mode_is_holes_by_rounds() => Assert.Equal((9, 12), Ranking.ParseMode("9x12"));
}
