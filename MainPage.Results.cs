using BayrakAvi.Models;
using BayrakAvi.Services;

namespace BayrakAvi;

// After a round: the result card, achievement notes, the results list of all players, and Reset.
public partial class MainPage
{
    Border? cardBeforeResults;              // the card to show again when the results list closes
    Task toasts = Task.CompletedTask;       // achievement notes are shown one after another

    // ---------- Result card ----------

    void FillResultCard(bool newRecord)
    {
        bool guessWrong = game.GuessPoints < 0;
        string guessText = game.GuessPoints switch
        {
            > 0 => T.Format("GuessRight", GameEngine.GuessBonus),
            < 0 => T.Format("GuessWrong", GameEngine.GuessBonus),
            _ => T["NoGuess"],
        };

        ResultTitle.Text = T[guessWrong ? "WrongGuessTitle" : "Found"];
        ResultDetail.Text = $"{T.Format("FoundOnTry", game.TriesUsed, game.BasePoints)} · {guessText}";
        ResultScore.Text = game.Score > 0 ? $"+{game.Score}" : game.Score.ToString();
        ResultScore.TextColor = Res(game.Score > 0 ? "Accent" : "Orange");
        ResultBadge.BackgroundColor = Res(guessWrong ? "Orange" : "Accent");
        ResultBadgeIcon.Text = guessWrong ? "✕" : "✓";

        RoundInfo.IsVisible = session.Rounds > 1;
        RoundInfo.Text = $"{T.Format("RoundOf", session.RoundsPlayed, session.Rounds)} · {T.Format("Total", session.Total)}";

        var best = BestScore.Get(GameSettings.Mode);
        ResultBestBadge.IsVisible = session.IsFinished && best is not null;
        ResultTrophy.IsVisible = newRecord;
        ResultBest.Text = newRecord ? T["NewRecord"] : $"{T["Record"]} {best?.Score} · {best?.Name}";
        ResultNextButton.Text = T[session.IsFinished ? "NextPlayer" : "NextRound"];
    }

    async Task ShowResultCardAsync(bool newRecord, List<string> earned)
    {
        if (CurrentCard() == ResultsCard)   // the results list was opened meanwhile: show the card when it closes
        {
            cardBeforeResults = ResultCard;
            ShowToasts(earned, 0);
            return;
        }
        ShowCard(ResultCard);
        Sfx.Play(newRecord ? "record" : "found");
        var wave = ResultFlag.WaveAsync(newRecord ? 4 : 2);   // a record gets a longer flutter
        if (newRecord)
        {
            ResultTrophy.Play();
            await PulseAsync(ResultBestBadge);
        }
        ShowToasts(earned, newRecord ? 500 : 900);   // after the found/record sound, not over it
        await wave;
    }

    void OnResultNextClicked(object? sender, EventArgs e)
    {
        if (CurrentCard() != ResultCard) return;   // a double click: act once
        if (!session.IsFinished) StartRound();
        else OnPlayClicked(sender, e);   // next player: back to the name card
    }

    // ---------- Achievement notes ----------

    void ShowToasts(List<string> ids, int delayMs)
    {
        if (ids.Count > 0) toasts = ShowToastsAsync(toasts, ids, delayMs);
    }

    async Task ShowToastsAsync(Task previous, List<string> ids, int delayMs)
    {
        await previous;
        await Task.Delay(delayMs);
        foreach (var id in ids)
        {
            AchievementToastName.Text = T[$"Ach_{id}"];
            Sfx.Play("badge");
            await AchievementToast.FadeToAsync(1, 200);
            await Task.Delay(1800);
            await AchievementToast.FadeToAsync(0, 250);
        }
    }

    // ---------- Results list and Reset ----------

    void OnResultsClicked(object? sender, EventArgs e)
    {
        if (ResultsCard.IsVisible) return;
        cardBeforeResults = CurrentCard();
        clock.Stop();   // pause the round while the list is open
        ResultsList.ItemsSource = ResultRow.From(results);
        ShowCard(ResultsCard);
    }

    void OnCloseResultsClicked(object? sender, EventArgs e)
    {
        ShowCard(cardBeforeResults);
        if (cardBeforeResults is null && ticker.IsRunning) clock.Start();   // resume a paused round
    }

    async void OnResetClicked(object? sender, EventArgs e)
    {
        if (!await DisplayAlertAsync(T["Reset"], T["ResetQuestion"], T["Reset"], T["Cancel"]))
            return;

        results.Clear();
        StopClock();
        flow++;
        ShowCard(MenuCard);
    }
}
