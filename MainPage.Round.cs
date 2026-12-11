using BayrakAvi.Controls;
using BayrakAvi.Models;
using BayrakAvi.Services;

namespace BayrakAvi;

// A player's game, round by round: name -> flag to search for -> shuffle -> guess -> open lids -> flag found. Also the jokers.
public partial class MainPage
{
    string pendingPlayer = "";   // the name typed on the first card, until the flag is picked

    /// <summary>Step 1, the name card: check the name, then ask for the flag.</summary>
    void OnStartClicked(object? sender, EventArgs e)
    {
        if (CurrentCard() != StartCard) return;   // Enter and a click together: act once
        string player = string.Join(' ', (NameEntry.Text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        NameError.IsVisible = player.Length == 0;
        if (player.Length == 0) return;

        // A name is an account: a known name (any case) goes on with that player's games and badges,
        // written the way it was first written.
        if (Leaderboard.GamesOf(player).FirstOrDefault() is { } first) player = first.Name;
        pendingPlayer = player;
        FlagCardPlayer.Text = player;
        ShowCard(FlagCard);
    }

    void OnFlagBackClicked(object? sender, EventArgs e) => ShowCard(StartCard);

    /// <summary>Step 2, the flag card: the flag is already chosen in <see cref="GameSettings.FlagCode"/>; start.</summary>
    void OnFlagStartClicked(object? sender, EventArgs e)
    {
        if (CurrentCard() != FlagCard) return;   // a double click: start once
        GameSettings.LastPlayer = pendingPlayer;
        session.Start(pendingPlayer, GameSettings.Rounds);
        clock.Reset();
        TimeLabel.Text = "0.0";
        StartRound();
    }

    async void StartRound()
    {
        int id = ++flow;
        game.NewRound(GameSettings.HoleCount);
        session.BeginRound();
        if (holes.Length != game.HoleCount) BuildBoard(game.HoleCount);
        foreach (var hole in holes) hole.Reset();
        PlayerLabel.Text = session.Rounds > 1
            ? $"{session.Player} · {T.Format("RoundOf", session.CurrentRound, session.Rounds)}"
            : session.Player;
        RefreshStats();
        ShowCard(null);

        busy = true;
        Sfx.Play("shuffle");
        // Let WinUI draw the board once before anything moves: animating in the same frame the
        // result card hides left stale pieces of that card and the lids on screen.
        await Task.Delay(250);
        await Task.WhenAll(holes.Select(hole => hole.WobbleAsync()));
        if (id != flow) return;   // the player left meanwhile
        busy = false;
        RefreshStats();

        ticker.Start();
        if (CurrentCard() is null) clock.Start();   // not if the leaderboard was opened meanwhile
        await PulseAsync(GuessCard);   // remind: guess now, before the first lid
    }

    void OnHoleTapped(object? sender, EventArgs e) => _ = OpenHoleAsync((HoleView)sender!);

    async Task OpenHoleAsync(HoleView hole)
    {
        if (busy || !clock.IsRunning || !game.CanOpen(hole.Number)) return;

        busy = true;
        int id = flow;
        bool found = game.Open(hole.Number);
        if (found) clock.Stop();
        RefreshStats();
        Sfx.Play("open");
        await hole.OpenAsync(found);

        if (found)
        {
            await FinishRoundAsync();
        }
        else
        {
            Sfx.Play("empty");
            if (game.OnlyClosedHole is int last)   // one lid left: the flag must be there, open it for the player
            {
                await Task.Delay(350);
                if (id != flow) return;
                busy = false;
                await OpenHoleAsync(holes[last - 1]);
                return;
            }
        }
        busy = false;
    }

    /// <summary>The flag is found: add up the points, save the game and badges, then show the result card.</summary>
    async Task FinishRoundAsync()
    {
        int id = flow;
        ticker.Stop();
        session.EndRound(game.Score);
        bool newRecord = false;
        var earned = Achievements.AfterRound(session.Player, game, GameSettings.FlagCode);

        if (session.IsFinished)
        {
            var result = new PlayerResult(session.Player, session.Total, clock.Elapsed, GameSettings.Mode, DateTime.Now, GameSettings.FlagCode);
            newRecord = Leaderboard.Add(result);   // saved on the device at once
            RefreshBest();
            earned.AddRange(Achievements.AfterGame(session.Player, session.Rounds, newRecord, session.JokersUsed));
        }

        FillResultCard(newRecord);
        await Task.Delay(1400);   // let the flag rise first
        if (id != flow) return;   // left to the menu meanwhile: the game is over, no card
        await ShowResultCardAsync(newRecord, earned);
    }

    /// <summary>While the name is typed: a known name shows that the player goes on with their account.</summary>
    void OnNameChanged(object? sender, TextChangedEventArgs e)
    {
        NameError.IsVisible = false;
        var games = Leaderboard.GamesOf(e.NewTextValue ?? "");
        NameInfo.IsVisible = games.Count > 0;
        if (games.Count > 0)
        {
            string name = games[0].Name;
            NameInfo.Text = T.Format("ReturningPlayer", name, games.Count, Achievements.UnlockedCount(name), Achievements.All.Length);
        }
    }

    void StopClock()
    {
        clock.Stop();
        ticker.Stop();
    }

    // ---------- Jokers (each once per game) ----------

    async void OnRemoveJokerClicked(object? sender, EventArgs e)
    {
        if (busy || !clock.IsRunning || !session.RemoveJokerLeft || game.RemoveEmptyHole() is not int hole) return;
        session.UseRemoveJoker();
        busy = true;
        RefreshStats();
        Sfx.Play("empty");
        await holes[hole - 1].RemoveAsync();
        busy = false;
    }

    void OnHintJokerClicked(object? sender, EventArgs e)
    {
        if (busy || !clock.IsRunning || !session.HintJokerLeft || game.IsOver) return;
        session.UseHintJoker(game.HintFlagIsOdd());
        RefreshStats();
    }
}
