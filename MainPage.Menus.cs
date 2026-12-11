using BayrakAvi.Models;
using BayrakAvi.Services;
using Microsoft.Maui.Controls.Shapes;

namespace BayrakAvi;

// Menu, Rules, Settings, Achievements and Developers cards.
public partial class MainPage
{
    static readonly string[] DeveloperNames = ["Uğur Yalçın", "Ömer Kızıl", "Yunus Emre Kaba", "İsmail Efe Telli"];

    void SetUpMenus()
    {
        foreach (var name in DeveloperNames) DeveloperList.Add(DeveloperRow(name));

        DifficultyChoice.Setup(GameEngine.HoleCounts, GameSettings.HoleCount, DifficultyLabel);
        DifficultyChoice.Selected += (_, holes) => { GameSettings.HoleCount = holes!.Value; RefreshBest(); RefreshRules(); };

        RoundsChoice.Setup(GameSettings.RoundOptions, GameSettings.Rounds, rounds => T.Format("RoundsOption", rounds));
        RoundsChoice.Selected += (_, rounds) =>
        {
            GameSettings.Rounds = rounds!.Value;
            CustomRoundsEntry.Text = "";   // a button wins over a typed count
            RefreshBest();
        };
        if (!GameSettings.RoundOptions.Contains(GameSettings.Rounds)) CustomRoundsEntry.Text = GameSettings.Rounds.ToString();

        SoundSwitch.IsToggled = GameSettings.SoundOn;
    }

    void OnAchievementsClicked(object? sender, EventArgs e)
    {
        // Badges belong to a player: show those of the one playing, or of the last one.
        string player = session.Player.Length > 0 ? session.Player : GameSettings.LastPlayer;
        AchievementsCount.Text = player.Length == 0
            ? T["AchievementsNoPlayer"]
            : $"{player} · {T.Format("AchievementsCount", Achievements.UnlockedCount(player), Achievements.All.Length)}";
        AchievementList.Clear();
        foreach (var id in Achievements.All) AchievementList.Add(AchievementRow(player.Length > 0 && Achievements.IsUnlocked(player, id), id));
        ShowCard(AchievementsCard);
    }

    /// <summary>A badge row: cup (or lock) icon, name and how to earn it. Locked ones are dimmed.</summary>
    static Border AchievementRow(bool unlocked, string id)
    {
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

    void OnPlayClicked(object? sender, EventArgs e)
    {
        NameEntry.Text = "";
        NameError.IsVisible = false;
        NameInfo.IsVisible = false;
        ShowCard(StartCard);
    }

    void OnRulesClicked(object? sender, EventArgs e) => ShowCard(RulesCard);

    void OnSettingsClicked(object? sender, EventArgs e) => ShowCard(SettingsCard);

    void OnDevelopersClicked(object? sender, EventArgs e) => ShowCard(DevelopersCard);

    void OnBackToMenuClicked(object? sender, EventArgs e)
    {
        StopClock();
        flow++;   // leaving mid-game ends it: a round start or result card still waiting then stops
        ShowCard(MenuCard);
    }

    /// <summary>A typed round count (1-20). Anything else is ignored until it becomes valid.</summary>
    void OnCustomRoundsChanged(object? sender, TextChangedEventArgs e)
    {
        if (!int.TryParse(e.NewTextValue, out int rounds) || rounds < 1 || rounds > GameSettings.MaxRounds) return;
        GameSettings.Rounds = rounds;
        RoundsChoice.Select(GameSettings.RoundOptions.Contains(rounds) ? rounds : null);
        RefreshBest();
    }

    void OnSoundToggled(object? sender, ToggledEventArgs e) => GameSettings.SoundOn = e.Value;

    async void OnResetRecordClicked(object? sender, EventArgs e)
    {
        if (!await DisplayAlertAsync(T["ResetRecord"], T["ResetRecordQuestion"], T["ResetRecord"], T["Cancel"]))
            return;
        Achievements.ForgetAllPlayers();
        Leaderboard.Clear();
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
