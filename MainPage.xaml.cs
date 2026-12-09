using System.Diagnostics;
using BayrakAvi.Controls;
using BayrakAvi.Localization;
using BayrakAvi.Models;
using BayrakAvi.Services;

namespace BayrakAvi;

// Game flow: board, rounds, results. Menu, settings, rules and developers are in MainPage.Menus.cs.
public partial class MainPage : ContentPage
{
    readonly GameEngine game = new();
    readonly List<PlayerResult> results = [];   // every game since the last "Reset"
    readonly List<int> roundScores = [];        // the current player's rounds
    readonly Stopwatch clock = new();           // the current player's total time
    readonly IDispatcherTimer ticker;
    HoleView[] holes = [];

    string player = "";
    bool busy;                                  // an animation is running: taps are ignored
    bool removeJokerLeft, hintJokerLeft;        // each joker once per player's game
    bool jokersUsedThisGame;
    bool? hintOdd;                              // the hint joker's answer this round, shown under the jokers
    Border? cardBeforeResults;
    Task toasts = Task.CompletedTask;           // achievement notes are shown one after another
    int flow;                                   // changes when a game starts or is left: older waits then stop

    public MainPage()
    {
        InitializeComponent();
        ResultTrophy.Load("trophy", 16);

        ticker = Dispatcher.CreateTimer();
        ticker.Interval = TimeSpan.FromMilliseconds(100);
        ticker.Tick += (_, _) => TimeLabel.Text = $"{clock.Elapsed.TotalSeconds:0.0}";

        GuessChips.Selected += (_, hole) => { game.SetGuess(hole); RefreshStats(); };
        SetUpMenus();
        BuildBoard(GameSettings.HoleCount);

        Loc.Instance.PropertyChanged += (_, _) => OnLanguageChanged();
        HandlerChanged += (_, _) => AttachKeyboard();
        OnLanguageChanged();
        ShowCard(MenuCard);
    }

    partial void AttachKeyboard();   // Windows only: Platforms/Windows/MainPage.Windows.cs

    // ---------- A player's game ----------

    void OnStartClicked(object? sender, EventArgs e)
    {
        if (CurrentCard() != StartCard) return;   // Enter and a click together: start once
        player = NameEntry.Text?.Trim() ?? "";
        NameError.IsVisible = player.Length == 0;
        if (player.Length == 0) return;

        roundScores.Clear();
        clock.Reset();
        removeJokerLeft = hintJokerLeft = true;
        jokersUsedThisGame = false;
        TimeLabel.Text = "0.0";
        StartRound();
    }

    async void StartRound()
    {
        int id = ++flow;
        game.NewRound(GameSettings.HoleCount);
        if (holes.Length != game.HoleCount) BuildBoard(game.HoleCount);
        foreach (var hole in holes) hole.Reset();
        hintOdd = null;
        PlayerLabel.Text = GameSettings.Rounds > 1 ? $"{player} · {T.Format("RoundOf", roundScores.Count + 1, GameSettings.Rounds)}"
            : player;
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
        if (CurrentCard() is null) clock.Start();   // not if the results list was opened meanwhile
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

    async Task FinishRoundAsync()
    {
        int id = flow;
        ticker.Stop();
        roundScores.Add(game.Score);
        bool lastRound = roundScores.Count == GameSettings.Rounds;
        bool newRecord = false;
        var earned = Achievements.AfterRound(game, GameSettings.FlagCode, player);

        if (lastRound)
        {
            var result = new PlayerResult(player, roundScores.Sum(), clock.Elapsed);
            results.Add(result);
            newRecord = BestScore.TrySave(GameSettings.Mode, result);
            RefreshBest();
            earned.AddRange(Achievements.AfterGame(GameSettings.Rounds, newRecord, jokersUsedThisGame));
        }

        FillResultCard(lastRound, newRecord);
        await Task.Delay(1400);   // let the flag rise first
        if (id != flow) return;   // left to the menu meanwhile: the game is over, no card
        await ShowResultCardAsync(newRecord, earned);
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

    // ---------- Jokers ----------

    async void OnRemoveJokerClicked(object? sender, EventArgs e)
    {
        if (busy || !clock.IsRunning || !removeJokerLeft || game.RemoveEmptyHole() is not int hole) return;
        removeJokerLeft = false;
        jokersUsedThisGame = true;
        busy = true;
        RefreshStats();
        Sfx.Play("empty");
        await holes[hole - 1].RemoveAsync();
        busy = false;
    }

    void OnHintJokerClicked(object? sender, EventArgs e)
    {
        if (busy || !clock.IsRunning || !hintJokerLeft || game.IsOver) return;
        hintOdd = game.HintFlagIsOdd();
        hintJokerLeft = false;
        jokersUsedThisGame = true;
        RefreshStats();
    }

    // ---------- Achievements ----------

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

    void FillResultCard(bool lastRound, bool newRecord)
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

        RoundInfo.IsVisible = GameSettings.Rounds > 1;
        RoundInfo.Text = $"{T.Format("RoundOf", roundScores.Count, GameSettings.Rounds)} · {T.Format("Total", roundScores.Sum())}";

        var best = BestScore.Get(GameSettings.Mode);
        ResultBestBadge.IsVisible = lastRound && best is not null;
        ResultTrophy.IsVisible = newRecord;
        ResultBest.Text = newRecord ? T["NewRecord"] : $"{T["Record"]} {best?.Score} · {best?.Name}";
        ResultNextButton.Text = T[lastRound ? "NextPlayer" : "NextRound"];
    }

    void OnResultNextClicked(object? sender, EventArgs e)
    {
        if (CurrentCard() != ResultCard) return;   // a double click: act once
        if (roundScores.Count < GameSettings.Rounds) StartRound();
        else OnPlayClicked(sender, e);   // next player: back to the name card
    }

    // ---------- Reset / Results ----------

    async void OnResetClicked(object? sender, EventArgs e)
    {
        if (!await DisplayAlertAsync(T["Reset"], T["ResetQuestion"], T["Reset"], T["Cancel"]))
            return;

        results.Clear();
        StopClock();
        flow++;
        ShowCard(MenuCard);
    }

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

    // ---------- Keyboard (called from the Windows key handler) ----------

    /// <summary>Opens hole n while a round is being played. Returns false if the key does not apply now.</summary>
    bool TryOpenHole(int n)
    {
        if (CurrentCard() is not null || n > holes.Length) return false;
        _ = OpenHoleAsync(holes[n - 1]);
        return true;
    }

    /// <summary>Escape: closes the results list, or goes back to the menu from another card or from a round.</summary>
    bool GoBack()
    {
        var card = CurrentCard();
        if (card == ResultsCard) OnCloseResultsClicked(null, EventArgs.Empty);
        else if (card != MenuCard) OnBackToMenuClicked(null, EventArgs.Empty);   // also mid-round (no card): ends it
        else return false;
        return true;
    }

    // ---------- Board and labels ----------

    /// <summary>Creates the holes (2x2, 3x2 or 3x3) and the matching guess chips.</summary>
    void BuildBoard(int count)
    {
        int columns = count == 4 ? 2 : 3;
        int rows = (count + columns - 1) / columns;
        double diameter = count switch { 4 => 132, 6 => 112, _ => 88 };   // 9 holes: three rows must fit below the horizon

        HolesGrid.Clear();
        HolesGrid.ColumnDefinitions.Clear();
        HolesGrid.RowDefinitions.Clear();
        for (int c = 0; c < columns; c++) HolesGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int r = 0; r < rows; r++) HolesGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        holes = Enumerable.Range(1, count).Select(n => new HoleView { Number = n, Diameter = diameter }).ToArray();
        foreach (var hole in holes)
        {
            hole.Tapped += OnHoleTapped;
            SemanticProperties.SetDescription(hole, T.Format("HoleName", hole.Number));
            HolesGrid.Add(hole, (hole.Number - 1) % columns, (hole.Number - 1) / columns);
        }

        GuessChips.Setup(Enumerable.Range(1, count).ToArray(), null, n => n.ToString(), allowDeselect: true);
    }

    void RefreshStats()
    {
        // PRIZE: what opening a lid now would bring; "±50" reminds that a guess is riding on it.
        int points = game.IsOver ? game.Score : game.NextTryPoints;
        bool guessPending = game.Guess is not null && !game.IsOver;
        PointsLabel.FormattedText = new FormattedString
        {
            Spans =
            {
                new Span { Text = points.ToString(), FontFamily = "Display", FontSize = 22, TextColor = Res("Text") },
                new Span { Text = guessPending ? $" ±{GameEngine.GuessBonus}" : "", FontSize = 12, TextColor = Res("Muted") },
            },
        };
        TriesLabel.Text = $"{game.TriesUsed}/{game.HoleCount}";

        GuessChips.Select(game.Guess);
        GuessChips.Locked = !game.CanGuess;
        GuessHint.Text = T[game.CanGuess ? "GuessOpen" : game.Guess is null ? "GuessNone" : "GuessLocked"];

        RemoveJokerButton.IsEnabled = removeJokerLeft && game.CanRemoveEmpty;
        // The hint's answer is shown on its own button, so the card never grows and pushes the holes up.
        HintJokerButton.Text = hintOdd is bool odd ? T[odd ? "HintOdd" : "HintEven"] : T["JokerHint"];
        HintJokerButton.IsEnabled = hintOdd is not null || (hintJokerLeft && !game.IsOver);
        HintJokerButton.BackgroundColor = Res(hintOdd is null ? "Card" : "AccentSoft");
        HintJokerButton.TextColor = Res(hintOdd is null ? "Text" : "Accent");
    }

    void RefreshBest()
    {
        var best = BestScore.Get(GameSettings.Mode);
        BestLabel.Text = $"{T["Record"]} {best?.Score.ToString() ?? "—"}";
        SettingsBestLabel.Text = best is null ? T["NoRecord"] : $"{best.Score} · {best.Name}";
    }

    void StopClock()
    {
        clock.Stop();
        ticker.Stop();
    }

    Border[] Cards => [MenuCard, RulesCard, SettingsCard, DevelopersCard, AchievementsCard, StartCard, ResultCard, ResultsCard];

    Border? CurrentCard() => Cards.FirstOrDefault(c => c.IsVisible);

    /// <summary>Shows one card over the game, or none (null) to play.</summary>
    void ShowCard(Border? card)
    {
        if (card != ResultCard)
        {
            ResultFlag.StopWave();   // stop drawing the flag and the cup before their card hides
            ResultTrophy.Stop();
        }
        foreach (var c in Cards)
            c.IsVisible = c == card;
        Dim.Opacity = card is null ? 0 : 1;   // opacity, not IsVisible: collapsing it left stale pieces on Windows
        Dim.InputTransparent = card is null;
        if (card == StartCard) NameEntry.Focus();
    }

    static async Task PulseAsync(VisualElement element)
    {
        for (int i = 0; i < 2; i++)
        {
            await element.ScaleToAsync(1.04, 140, Easing.CubicOut);
            await element.ScaleToAsync(1, 140, Easing.CubicIn);
        }
    }

    // Texts written from code (not bound in XAML) are refreshed here.
    void OnLanguageChanged()
    {
        RefreshStats();
        RefreshBest();
        RefreshRules();
        foreach (var hole in holes) SemanticProperties.SetDescription(hole, T.Format("HoleName", hole.Number));
        if (Window is not null) Window.Title = T["AppName"];
    }

    static Loc T => Loc.Instance;

    static Color Res(string key) => (Color)Application.Current!.Resources[key];
}
