using System.Diagnostics;
using BayrakAvi.Controls;
using BayrakAvi.Localization;
using BayrakAvi.Models;
using BayrakAvi.Services;

namespace BayrakAvi;

/// <summary>
/// The only page of the app. Its code is split into partial files, one job each:
/// <list type="bullet">
/// <item>MainPage.xaml.cs (this file): shared state, start-up, which card is shown, keyboard actions.</item>
/// <item>MainPage.Round.cs: a round from the shuffle to the found flag, and the jokers.</item>
/// <item>MainPage.Board.cs: building the holes and refreshing the labels above them.</item>
/// <item>MainPage.Results.cs: the result card and achievement notes.</item>
/// <item>MainPage.Leaderboard.cs: the saved leaderboard and Reset.</item>
/// <item>MainPage.Menus.cs: Menu, Rules, Settings, Achievements and Developers cards.</item>
/// <item>Platforms/Windows/MainPage.Windows.cs: keyboard shortcuts.</item>
/// </list>
/// The rules live in Models (GameEngine, GameSession); this page only shows them and plays the animations.
/// </summary>
public partial class MainPage : ContentPage
{
    readonly GameEngine game = new();              // the current round
    readonly GameSession session = new();          // the current player's game (all their rounds)
    readonly Stopwatch clock = new();              // the current player's total time
    readonly IDispatcherTimer ticker;              // shows the clock 10 times a second
    HoleView[] holes = [];

    bool busy;   // an animation is running: taps are ignored
    int flow;    // changes when a game starts or is left: waits that began before then stop

    public MainPage()
    {
        InitializeComponent();
        ResultTrophy.Load("trophy", 16);
        LeaderboardTrophy.Load("trophy", 16);

        ticker = Dispatcher.CreateTimer();
        ticker.Interval = TimeSpan.FromMilliseconds(100);
        ticker.Tick += (_, _) => TimeLabel.Text = $"{clock.Elapsed.TotalSeconds:0.0}";

        GuessChips.Selected += (_, hole) => { game.SetGuess(hole); RefreshStats(); };
        SetUpMenus();
        SetUpLeaderboard();
        BuildBoard(GameSettings.HoleCount);

        Loc.Instance.PropertyChanged += (_, _) => OnLanguageChanged();
        HandlerChanged += (_, _) => AttachKeyboard();
        OnLanguageChanged();
        ShowCard(MenuCard);
    }

    partial void AttachKeyboard();   // Windows only: Platforms/Windows/MainPage.Windows.cs

    // ---------- Cards ----------
    // Every screen except the board is a card over it. At most one card is visible; none = a round is played.

    Border[] Cards => [MenuCard, RulesCard, SettingsCard, DevelopersCard, AchievementsCard, StartCard, FlagCard, ResultCard, LeaderboardCard];

    Border? CurrentCard() => Cards.FirstOrDefault(c => c.IsVisible);

    /// <summary>Shows one card over the game, or none (null) to play.</summary>
    void ShowCard(Border? card)
    {
        if (card != ResultCard)
        {
            ResultFlag.StopWave();   // stop drawing the flag and the cup before their card hides
            ResultTrophy.Stop();
        }
        if (card != LeaderboardCard) LeaderboardTrophy.Stop();
        foreach (var c in Cards)
            c.IsVisible = c == card;
        Dim.Opacity = card is null ? 0 : 1;   // opacity, not IsVisible: collapsing it left stale pieces on Windows
        Dim.InputTransparent = card is null;
        GameArea.IsEnabled = card is null;   // the keyboard focus must not wander to the buttons under the card
        if (card == StartCard) NameEntry.Focus();
        else FocusFirstButton(card ?? GuessCard);   // in a round: the guess chips, not Reset at the bottom
    }

    /// <summary>Puts the keyboard focus on the first button in a card, so Enter works at once.</summary>
    void FocusFirstButton(Border card) => Dispatcher.Dispatch(() =>
        card.GetVisualTreeDescendants().OfType<Button>().FirstOrDefault(b => b.IsVisible && b.IsEnabled)?.Focus());

    // ---------- Keyboard (called from the Windows key handler) ----------

    /// <summary>Opens hole n while a round is being played. Returns false if the key does not apply now.</summary>
    bool TryOpenHole(int n)
    {
        if (CurrentCard() is not null || n > holes.Length) return false;
        _ = OpenHoleAsync(holes[n - 1]);
        return true;
    }

    /// <summary>Shift + a number: guesses (or un-guesses) that hole, like tapping its guess chip.</summary>
    bool TryGuess(int n)
    {
        if (CurrentCard() is not null || n > holes.Length) return false;
        if (!game.CanGuess) return true;   // the guess is locked: nothing to do, but the key was meant for it
        int? guess = game.Guess == n ? null : n;
        GuessChips.Select(guess);
        game.SetGuess(guess);
        RefreshStats();
        return true;
    }

    /// <summary>J: the "remove an empty hole" joker.</summary>
    bool TryRemoveJoker()
    {
        if (CurrentCard() is not null) return false;
        if (RemoveJokerButton.IsEnabled) OnRemoveJokerClicked(null, EventArgs.Empty);
        return true;
    }

    /// <summary>H: the "odd or even?" joker.</summary>
    bool TryHintJoker()
    {
        if (CurrentCard() is not null) return false;
        if (HintJokerButton.IsEnabled) OnHintJokerClicked(null, EventArgs.Empty);
        return true;
    }

    /// <summary>Escape: closes the leaderboard, or goes back to the menu from another card or from a round.</summary>
    bool GoBack()
    {
        var card = CurrentCard();
        if (card == LeaderboardCard) OnCloseLeaderboardClicked(null, EventArgs.Empty);
        else if (card == FlagCard) OnFlagBackClicked(null, EventArgs.Empty);   // one step back: the name
        else if (card != MenuCard) OnBackToMenuClicked(null, EventArgs.Empty);   // also mid-round (no card): ends it
        else return false;
        return true;
    }

    // ---------- Shared helpers ----------

    // Texts written from code (not bound in XAML) are refreshed here.
    void OnLanguageChanged()
    {
        RefreshStats();
        RefreshBest();
        RefreshRules();
        foreach (var hole in holes) SemanticProperties.SetDescription(hole, T.Format("HoleName", hole.Number));
        if (Window is not null) Window.Title = T["AppName"];
    }

    static async Task PulseAsync(VisualElement element)
    {
        for (int i = 0; i < 2; i++)
        {
            await element.ScaleToAsync(1.04, 140, Easing.CubicOut);
            await element.ScaleToAsync(1, 140, Easing.CubicIn);
        }
    }

    static Loc T => Loc.Instance;

    static Color Res(string key) => (Color)Application.Current!.Resources[key];
}
