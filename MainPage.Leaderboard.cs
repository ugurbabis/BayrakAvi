using BayrakAvi.Models;
using BayrakAvi.Services;

namespace BayrakAvi;

// The leaderboard card: every finished game, saved on the device, one list per mode. Also Reset.
public partial class MainPage
{
    Border? cardBeforeLeaderboard;   // the card to show again when the leaderboard closes

    void SetUpLeaderboard()
    {
        LeaderboardDifficulty.Setup(GameEngine.HoleCounts, null, DifficultyLabel);
        LeaderboardDifficulty.Selected += (_, _) => FillLeaderboard();
        LeaderboardRounds.Selected += (_, _) => FillLeaderboard();
    }

    void OnLeaderboardClicked(object? sender, EventArgs e)
    {
        if (LeaderboardCard.IsVisible) return;
        cardBeforeLeaderboard = CurrentCard();
        clock.Stop();   // pause the round while the list is open

        // Rounds offered: 1, 3, 5, plus any other count someone has played or set.
        int[] rounds = [.. GameSettings.RoundOptions
            .Concat(Leaderboard.All.Select(r => Ranking.ParseMode(r.Mode).Rounds))
            .Append(GameSettings.Rounds)
            .Distinct()
            .Order()];
        LeaderboardRounds.Setup(rounds, GameSettings.Rounds, n => T.Format("RoundsOption", n));
        LeaderboardDifficulty.Select(GameSettings.HoleCount);   // open on the mode being played
        FillLeaderboard();

        ShowCard(LeaderboardCard);
        LeaderboardTrophy.Play();
    }

    void FillLeaderboard()
    {
        // A chip tapped twice stays selected (ChoiceRow), so both rows always have a value.
        string mode = $"{LeaderboardDifficulty.Value ?? GameSettings.HoleCount}x{LeaderboardRounds.Value ?? GameSettings.Rounds}";
        LeaderboardList.ItemsSource = LeaderboardRow.From(Leaderboard.All, mode);
    }

    /// <summary>The ✕ on a row: deletes that player's games (every mode) and badges for good, after asking.</summary>
    async void OnDeletePlayerClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: string name }) return;
        if (!await DisplayAlertAsync(T["DeletePlayer"], T.Format("DeletePlayerQuestion", name), T["Delete"], T["Cancel"]))
            return;

        Leaderboard.RemovePlayer(name);
        Achievements.ForgetPlayer(name);
        if (Ranking.SamePlayer(GameSettings.LastPlayer, name)) GameSettings.LastPlayer = "";
        RefreshBest();
        FillLeaderboard();
    }

    void OnCloseLeaderboardClicked(object? sender, EventArgs e)
    {
        ShowCard(cardBeforeLeaderboard);
        if (cardBeforeLeaderboard is null && ticker.IsRunning) clock.Start();   // resume a paused round
    }

    /// <summary>Reset: deletes the saved leaderboard, records and players' badges for good (after asking), and ends a game.</summary>
    async void OnResetClicked(object? sender, EventArgs e)
    {
        if (!await DisplayAlertAsync(T["Reset"], T["ResetQuestion"], T["Reset"], T["Cancel"]))
            return;

        Achievements.ForgetAllPlayers();
        Leaderboard.Clear();
        RefreshBest();
        StopClock();
        flow++;
        ShowCard(MenuCard);
    }
}
