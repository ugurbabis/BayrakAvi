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
    bool gameOver;                              // an endless or one-shot arcade game has ended
    bool removeJokerLeft, hintJokerLeft;        // each joker once per player's game
    bool jokersUsedThisGame;
    bool? hintOdd;                              // the hint joker's answer this round, shown under the jokers
    Border? cardBeforeResults;
    Task toasts = Task.CompletedTask;           // achievement notes are shown one after another

    public MainPage()
    {
        InitializeComponent();
        ResultTrophy.Load("trophy", 16);

        ticker = Dispatcher.CreateTimer();
        ticker.Interval = TimeSpan.FromMilliseconds(100);
        ticker.Tick += (_, _) => OnTick();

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
        player = NameEntry.Text?.Trim() ?? "";
        NameError.IsVisible = player.Length == 0;
        if (player.Length == 0) return;

        roundScores.Clear();
        clock.Reset();
        gameOver = false;
        removeJokerLeft = hintJokerLeft = true;
        jokersUsedThisGame = false;
        TimeLabel.Text = IsTimeAttack ? $"{GameSettings.TimeAttackSeconds:0.0}" : "0.0";
        gameId++;
        StartRound();
    }

    static GameMode Mode => GameSettings.GameMode;
    static bool IsTimeAttack => Mode == GameMode.TimeAttack;
    /// <summary>Modes where a found flag starts the next round at once, until time or the one try runs out.</summary>
    static bool IsEndless => Mode is GameMode.TimeAttack or GameMode.SuddenDeath or GameMode.SpeedShuffle;
    /// <summary>One try per round: a miss ends the game.</summary>
    static bool IsOneTry => Mode is GameMode.SuddenDeath or GameMode.SpeedShuffle;
    /// <summary>Modes with their own board rules, not the hidden-flag engine.</summary>
    static bool IsOwnBoard => Mode is GameMode.Match or GameMode.Reflex;

    void OnTick()
    {
        if (!IsTimeAttack)
        {
            TimeLabel.Text = $"{clock.Elapsed.TotalSeconds:0.0}";
            return;
        }
        double left = Math.Max(0, GameSettings.TimeAttackSeconds - clock.Elapsed.TotalSeconds);
        TimeLabel.Text = $"{left:0.0}";
        if (left <= 0 && !gameOver) _ = EndTimeAttackAsync();
    }

    async void StartRound()
    {
        if (IsOwnBoard)
        {
            StartOwnBoardGame();
            return;
        }
        game.NewRound(GameSettings.HoleCount);
        if (holes.Length != game.HoleCount) BuildBoard(game.HoleCount);
        foreach (var hole in holes) hole.Reset();
        hintOdd = null;
        PlayerLabel.Text = IsTimeAttack ? $"{player} · {T.Format("FlagsFound", roundScores.Count)}"
            : IsOneTry ? $"{player} · {T.Format("Level", roundScores.Count + 1)}"
            : GameSettings.Rounds > 1 ? $"{player} · {T.Format("RoundOf", roundScores.Count + 1, GameSettings.Rounds)}"
            : player;
        GuessCard.IsVisible = Mode is GameMode.Classic or GameMode.Attention;   // guess and jokers only there
        RefreshStats();
        ShowCard(null);

        busy = true;
        Sfx.Play("shuffle");
        // Let WinUI draw the board once before anything moves: animating in the same frame the
        // result card hides left stale pieces of that card and the lids on screen.
        await Task.Delay(250);
        switch (Mode)
        {
            case GameMode.Attention: await ShowAndSwapAsync(); break;
            case GameMode.SpeedShuffle: await ShowAndSwapAsync(roundScores.Count); break;
            case GameMode.FakeFlag: await ShowDecoysAsync(); break;
            default: await Task.WhenAll(holes.Select(hole => hole.WobbleAsync())); break;
        }
        busy = false;
        RefreshStats();
        if (gameOver) return;   // Time Attack ended during the animation

        ticker.Start();
        if (CurrentCard() is null) clock.Start();   // not if the results list was opened meanwhile
        if (GuessCard.IsVisible) await PulseAsync(GuessCard);   // remind: guess now, before the first lid
    }

    /// <summary>
    /// Attention Test: shows where the flag is, then pairs of holes trade contents.
    /// With a level (Speed Shuffle) every level adds a swap and makes them faster.
    /// </summary>
    async Task ShowAndSwapAsync(int level = 0)
    {
        GuessHint.Text = T["MemoryWatch"];
        await holes[game.FlagHole - 1].PeekAsync(900);
        int swaps = game.HoleCount switch { 4 => 3, 6 => 4, _ => 5 } + level;
        int frameMs = Math.Max(20, 70 - 6 * level), pauseMs = Math.Max(20, 150 - 15 * level);
        for (int i = 0; i < swaps; i++)
        {
            int a = Random.Shared.Next(1, game.HoleCount + 1), b;
            do b = Random.Shared.Next(1, game.HoleCount + 1); while (b == a);
            game.Swap(a, b);
            Sfx.Play("shuffle");
            await Task.WhenAll(holes[a - 1].MarkAsync(frameMs), holes[b - 1].MarkAsync(frameMs));
            await Task.Delay(pauseMs);
        }
    }

    void OnHoleTapped(object? sender, EventArgs e) => TapHole((HoleView)sender!);

    void TapHole(HoleView hole)
    {
        if (Mode == GameMode.Match) _ = OpenMatchHoleAsync(hole);
        else if (Mode == GameMode.Reflex) ReflexTap(hole);
        else _ = OpenHoleAsync(hole);
    }

    async Task OpenHoleAsync(HoleView hole)
    {
        if (busy || !clock.IsRunning || !game.CanOpen(hole.Number)) return;

        busy = true;
        bool found = game.Open(hole.Number);
        if (found && !IsEndless) clock.Stop();
        RefreshStats();
        Sfx.Play("open");
        if (!found && Mode == GameMode.FakeFlag) await hole.ShowFlagAsync();   // a look-alike flag, not the player's
        else await hole.OpenAsync(found);

        if (found && IsEndless)
        {
            await NextQuickRoundAsync();
            return;
        }
        if (!found && IsOneTry)
        {
            Sfx.Play("empty");
            await holes[game.FlagHole - 1].OpenAsync(true);   // show where it was
            await EndArcadeGameAsync(T["GameOver"], T.Format("Survived", roundScores.Count));
            return;
        }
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
                busy = false;
                await OpenHoleAsync(holes[last - 1]);
                return;
            }
        }
        busy = false;
    }

    async Task FinishRoundAsync()
    {
        ticker.Stop();
        roundScores.Add(game.Score);
        bool lastRound = roundScores.Count == GameSettings.Rounds;
        bool newRecord = false;
        var earned = Achievements.AfterRound(game, GameSettings.GameMode, GameSettings.FlagCode);

        if (lastRound)
        {
            var result = new PlayerResult(player, roundScores.Sum(), clock.Elapsed);
            results.Add(result);
            newRecord = BestScore.TrySave(GameSettings.Mode, result);
            RefreshBest();
            earned.AddRange(Achievements.AfterGame(GameSettings.GameMode, GameSettings.Rounds, result.Score, newRecord, jokersUsedThisGame));
        }

        FillResultCard(lastRound, newRecord);
        await Task.Delay(1400);   // let the flag rise first
        await ShowResultCardAsync(newRecord, earned);
    }

    /// <summary>Endless modes: a found flag scores and the next round starts at once.</summary>
    async Task NextQuickRoundAsync()
    {
        roundScores.Add(game.Score);
        ShowToasts(Achievements.AfterRound(game, GameSettings.GameMode, GameSettings.FlagCode));
        await Task.Delay(500);
        busy = false;
        if (!gameOver) StartRound();
    }

    Task EndTimeAttackAsync()
    {
        TimeLabel.Text = "0.0";
        return EndArcadeGameAsync(T["TimeUp"], T.Format("FlagsFound", roundScores.Count));
    }

    /// <summary>Ends an arcade game that has no fixed number of rounds: saves it and shows its result.</summary>
    async Task EndArcadeGameAsync(string title, string detail)
    {
        gameOver = true;
        StopClock();
        var time = IsTimeAttack ? TimeSpan.FromSeconds(GameSettings.TimeAttackSeconds) : clock.Elapsed;
        var result = new PlayerResult(player, roundScores.Sum(), time);
        results.Add(result);
        bool newRecord = BestScore.TrySave(GameSettings.Mode, result);
        RefreshBest();
        var earned = Achievements.AfterGame(Mode, 1, result.Score, newRecord, jokersUsed: false);

        FillArcadeCard(title, detail, newRecord);
        await Task.Delay(700);
        await ShowResultCardAsync(newRecord, earned);
    }

    async Task ShowResultCardAsync(bool newRecord, List<string> earned)
    {
        ShowCard(ResultCard);
        Sfx.Play(newRecord ? "record" : "found");
        var wave = ResultFlag.WaveAsync(newRecord ? 4 : 2);   // a record gets a longer flutter
        if (newRecord)
        {
            ResultTrophy.Play();
            await PulseAsync(ResultBestBadge);
        }
        ShowToasts(earned);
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

    void ShowToasts(List<string> ids)
    {
        if (ids.Count > 0) toasts = ShowToastsAsync(toasts, ids);
    }

    async Task ShowToastsAsync(Task previous, List<string> ids)
    {
        await previous;
        foreach (var id in ids)
        {
            AchievementToastName.Text = T[$"Ach_{id}"];
            Sfx.Play("record");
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

    void FillArcadeCard(string title, string detail, bool newRecord)
    {
        int total = roundScores.Sum();
        ResultTitle.Text = title;
        ResultDetail.Text = detail;
        ResultScore.Text = total.ToString();
        ResultScore.TextColor = Res("Accent");
        ResultBadge.BackgroundColor = Res("Accent");
        ResultBadgeIcon.Text = "✓";
        RoundInfo.IsVisible = false;

        var best = BestScore.Get(GameSettings.Mode);
        ResultBestBadge.IsVisible = best is not null;
        ResultTrophy.IsVisible = newRecord;
        ResultBest.Text = newRecord ? T["NewRecord"] : $"{T["Record"]} {best?.Score} · {best?.Name}";
        ResultNextButton.Text = T["NextPlayer"];
    }

    void OnResultNextClicked(object? sender, EventArgs e)
    {
        if (!gameOver && roundScores.Count < GameSettings.Rounds) StartRound();
        else ShowStartCard(GameSettings.GameMode);   // next player, same mode: back to the name card
    }

    // ---------- Reset / Results ----------

    async void OnResetClicked(object? sender, EventArgs e)
    {
        if (!await DisplayAlertAsync(T["Reset"], T["ResetQuestion"], T["Reset"], T["Cancel"]))
            return;

        results.Clear();
        StopClock();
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
        TapHole(holes[n - 1]);
        return true;
    }

    /// <summary>Escape: closes the results list, or goes back to the menu from another card.</summary>
    bool GoBack()
    {
        var card = CurrentCard();
        if (card == ResultsCard) OnCloseResultsClicked(null, EventArgs.Empty);
        else if (card is not null && card != MenuCard) OnBackToMenuClicked(null, EventArgs.Empty);
        else return false;
        return true;
    }

    // ---------- Board and labels ----------

    /// <summary>Creates the holes (2x2, 3x2 or 3x3) and the matching guess chips.</summary>
    void BuildBoard(int count)
    {
        int columns = count switch { 4 => 2, 8 => 4, _ => 3 };
        int rows = (count + columns - 1) / columns;
        double diameter = count switch { 4 => 132, 6 => 112, 8 => 80, _ => 96 };

        HolesGrid.Clear();
        HolesGrid.ColumnDefinitions.Clear();
        HolesGrid.RowDefinitions.Clear();
        for (int c = 0; c < columns; c++) HolesGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int r = 0; r < rows; r++) HolesGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        holes = Enumerable.Range(1, count).Select(n => new HoleView { Number = n, Diameter = diameter }).ToArray();
        foreach (var hole in holes)
        {
            hole.Tapped += OnHoleTapped;
            HolesGrid.Add(hole, (hole.Number - 1) % columns, (hole.Number - 1) / columns);
        }

        GuessChips.Setup(Enumerable.Range(1, count).ToArray(), null, n => n.ToString(), allowDeselect: true);
    }

    void RefreshStats()
    {
        if (IsOwnBoard)
        {
            RefreshOwnBoardStats();
            return;
        }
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
        HintJokerButton.IsEnabled = hintJokerLeft && !game.IsOver;
        JokerInfo.IsVisible = hintOdd is not null;
        JokerInfo.Text = hintOdd is bool odd ? T[odd ? "HintOdd" : "HintEven"] : "";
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

    Border[] Cards => [MenuCard, RulesCard, SettingsCard, DevelopersCard, AchievementsCard, ArcadeCard, StartCard, ResultCard, ResultsCard];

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
        RefreshArcade();
        RefreshStartIntro();
        if (Window is not null) Window.Title = T["AppName"];
    }

    static Loc T => Loc.Instance;

    static Color Res(string key) => (Color)Application.Current!.Resources[key];
}
