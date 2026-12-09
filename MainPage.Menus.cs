using BayrakAvi.Models;
using Microsoft.Maui.Controls.Shapes;

namespace BayrakAvi;

// Menu, Rules, Settings and Developers cards.
public partial class MainPage
{
    static readonly string[] DeveloperNames = ["Uğur Yalçın", "Ömer Kızıl", "Yunus Emre Kaba", "İsmail Efe Telli"];

    void SetUpMenus()
    {
        foreach (var name in DeveloperNames) DeveloperList.Add(DeveloperRow(name));

        DifficultyChoice.Setup(GameEngine.HoleCounts, GameSettings.HoleCount, DifficultyLabel);
        DifficultyChoice.Selected += (_, holes) => { GameSettings.HoleCount = holes!.Value; RefreshBest(); RefreshRules(); };

        RoundsChoice.Setup(GameSettings.RoundOptions, GameSettings.Rounds, rounds => T.Format("RoundsOption", rounds));
        RoundsChoice.Selected += (_, rounds) => { GameSettings.Rounds = rounds!.Value; RefreshBest(); };

        foreach (var mode in ArcadeModes) ArcadeList.Add(ArcadeTile(mode));

        SoundSwitch.IsToggled = GameSettings.SoundOn;
    }

    void OnAchievementsClicked(object? sender, EventArgs e)
    {
        AchievementsCount.Text = T.Format("AchievementsCount", Achievements.UnlockedCount, Achievements.All.Length);
        AchievementList.Clear();
        foreach (var id in Achievements.All) AchievementList.Add(AchievementRow(id));
        ShowCard(AchievementsCard);
    }

    /// <summary>A badge row: cup (or lock) icon, name and how to earn it. Locked ones are dimmed.</summary>
    static Border AchievementRow(string id)
    {
        bool unlocked = Achievements.IsUnlocked(id);
        var row = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 12 };
        row.Add(unlocked
            ? new Image { Source = "trophy_00.png", WidthRequest = 36, HeightRequest = 36 }
            : new Label { Text = "?", FontFamily = "Display", FontSize = 22, WidthRequest = 36, HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center, TextColor = Res("Muted") });
        var text = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center };
        text.Add(new Label { Text = T[$"Ach_{id}"], FontFamily = "Display", FontSize = 15, TextColor = Res(unlocked ? "Text" : "Muted") });
        text.Add(new Label { Text = T[$"AchDesc_{id}"], FontSize = 12, TextColor = Res("Muted") });
        row.Add(text, 1);
        return new Border
        {
            Style = (Style)Application.Current!.Resources["StatBox"],
            BackgroundColor = Res(unlocked ? "AccentSoft" : "Bg"),
            Padding = new Thickness(10, 6),
            Content = row,
        };
    }

    static string DifficultyLabel(int holes) => $"{T[holes switch { 4 => "Easy", 6 => "Medium", _ => "Hard" }]} · {holes}";

    static readonly GameMode[] ArcadeModes =
        [GameMode.Attention, GameMode.TimeAttack, GameMode.Match, GameMode.SuddenDeath, GameMode.SpeedShuffle, GameMode.FakeFlag, GameMode.Reflex];

    // Normal game: the assignment's rules.
    void OnPlayClicked(object? sender, EventArgs e) => ShowStartCard(GameMode.Classic);

    void OnArcadeClicked(object? sender, EventArgs e) => ShowCard(ArcadeCard);

    /// <summary>An arcade mode button: name in large type, a line on how it plays. Tap to start.</summary>
    Border ArcadeTile(GameMode mode)
    {
        var text = new VerticalStackLayout { Spacing = 2 };
        text.Add(new Label { Text = T[$"Mode_{mode}"], FontFamily = "Display", FontSize = 18 });
        text.Add(new Label { Text = T[$"ModeDesc_{mode}"], FontSize = 13, TextColor = Res("Muted") });
        var tile = new Border
        {
            Style = (Style)Application.Current!.Resources["StatBox"],
            BackgroundColor = Res("Bg"),
            Padding = new Thickness(14, 10),
            Content = text,
        };
        tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => ShowStartCard(mode)) });
        SemanticProperties.SetDescription(tile, T[$"Mode_{mode}"]);
        return tile;
    }

    void ShowStartCard(GameMode mode)
    {
        GameSettings.GameMode = mode;
        RefreshBest();
        RefreshStartIntro();
        NameEntry.Text = "";
        NameError.IsVisible = false;
        ShowCard(StartCard);
    }

    void RefreshStartIntro() =>
        StartIntro.Text = GameSettings.GameMode == GameMode.Classic ? T["Intro"] : T[$"ModeDesc_{GameSettings.GameMode}"];

    void RefreshArcade()
    {
        ArcadeList.Clear();
        foreach (var mode in ArcadeModes) ArcadeList.Add(ArcadeTile(mode));
    }

    void OnRulesClicked(object? sender, EventArgs e) => ShowCard(RulesCard);

    void OnSettingsClicked(object? sender, EventArgs e) => ShowCard(SettingsCard);

    void OnDevelopersClicked(object? sender, EventArgs e) => ShowCard(DevelopersCard);

    void OnBackToMenuClicked(object? sender, EventArgs e)
    {
        StopClock();
        gameId++;   // stops a running Reflex loop   // leaving a game in the middle ends it
        ShowCard(MenuCard);
    }

    void OnSoundToggled(object? sender, ToggledEventArgs e) => GameSettings.SoundOn = e.Value;

    async void OnResetRecordClicked(object? sender, EventArgs e)
    {
        if (!await DisplayAlertAsync(T["ResetRecord"], T["ResetRecordQuestion"], T["ResetRecord"], T["Cancel"]))
            return;
        BestScore.ClearAll();
        RefreshBest();
    }

    /// <summary>Points table for the chosen difficulty, e.g. "1 → 100", "2 → 75" ...</summary>
    void RefreshRules()
    {
        int holes = GameSettings.HoleCount;
        RulesTableTitle.Text = T.Format("PointsTable", holes);
        RulesTable.Clear();
        for (int tryNumber = 1; tryNumber <= holes; tryNumber++)
            RulesTable.Add(Pill($"{tryNumber} → {GameEngine.PointsForTry(tryNumber, holes)}"));
    }

    static Border Pill(string text) => new()
    {
        Style = (Style)Application.Current!.Resources["StatBox"],
        BackgroundColor = Res("Bg"),
        Padding = new Thickness(10, 4),
        Margin = new Thickness(0, 0, 6, 6),
        Content = new Label { Text = text, FontSize = 13 },
    };

    /// <summary>A developer row: round badge with initials, then the full name.</summary>
    static Border DeveloperRow(string name)
    {
        string initials = string.Concat(name.Split(' ').Select(part => part[0]).Take(2));
        var badge = new Border
        {
            WidthRequest = 40,
            HeightRequest = 40,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 0 },
            BackgroundColor = Res("Accent"),
            Content = new Label
            {
                Text = initials,
                TextColor = Res("OnAccent"),
                FontFamily = "Display",
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            },
        };
        var nameLabel = new Label { Text = name, FontFamily = "Display", FontSize = 17, VerticalOptions = LayoutOptions.Center };
        return new Border
        {
            Style = (Style)Application.Current!.Resources["StatBox"],
            BackgroundColor = Res("Bg"),
            Padding = new Thickness(12, 10),
            Content = new HorizontalStackLayout { Spacing = 14, Children = { badge, nameLabel } },
        };
    }
}
