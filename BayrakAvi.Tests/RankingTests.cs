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
    [InlineData("Ada", true)]
    [InlineData("ada", true)]       // case does not make a new name
    [InlineData("  Ada ", true)]    // nor spaces around it
    [InlineData("Ada2", false)]
    public void Names_are_unique(string name, bool taken) =>
        Assert.Equal(taken, Ranking.IsNameTaken([Game("Ada", 50, 9)], name));

    [Fact]
    public void Mode_is_holes_by_rounds() => Assert.Equal((9, 12), Ranking.ParseMode("9x12"));
}
