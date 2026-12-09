using BayrakAvi.Models;

namespace BayrakAvi.Tests;

public class RecordRulesTests
{
    static readonly TimeSpan Fast = TimeSpan.FromSeconds(5), Slow = TimeSpan.FromSeconds(9);

    [Fact]
    public void The_first_game_with_points_is_a_record() =>
        Assert.True(RecordRules.IsNewRecord(25, Slow, null, null));

    [Theory]
    [InlineData(0)]
    [InlineData(-25)]
    public void Zero_or_negative_points_are_never_a_record(int score) =>
        Assert.False(RecordRules.IsNewRecord(score, Fast, null, null));

    [Fact]
    public void More_points_beat_the_record_even_when_slower() =>
        Assert.True(RecordRules.IsNewRecord(150, Slow, 100, Fast));

    [Fact]
    public void Fewer_points_never_beat_the_record() =>
        Assert.False(RecordRules.IsNewRecord(75, Fast, 100, Slow));

    [Fact]
    public void Same_points_in_less_time_beat_the_record() =>
        Assert.True(RecordRules.IsNewRecord(100, Fast, 100, Slow));

    [Fact]
    public void Same_points_in_the_same_or_more_time_do_not() =>
        Assert.False(RecordRules.IsNewRecord(100, Slow, 100, Slow));

    [Fact]
    public void Same_points_against_an_old_record_without_a_time_do_not() =>
        Assert.False(RecordRules.IsNewRecord(100, Fast, 100, null));
}
