using BayrakAvi.Controls;
using BayrakAvi.Models;
using BayrakAvi.Services;

namespace BayrakAvi;

// The board: the holes, the guess chips, and the labels above them (prize, tries, time, record, jokers).
public partial class MainPage
{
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

    /// <summary>Shows the round's state (from GameEngine and GameSession) in the labels and buttons.</summary>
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

        RemoveJokerButton.IsEnabled = session.RemoveJokerLeft && game.CanRemoveEmpty;
        // The hint's answer is shown on its own button, so the card never grows and pushes the holes up.
        bool? hintOdd = session.HintOdd;
        HintJokerButton.Text = hintOdd is bool odd ? T[odd ? "HintOdd" : "HintEven"] : T["JokerHint"];
        HintJokerButton.IsEnabled = hintOdd is not null || (session.HintJokerLeft && !game.IsOver);
        HintJokerButton.BackgroundColor = Res(hintOdd is null ? "Card" : "AccentSoft");
        HintJokerButton.TextColor = Res(hintOdd is null ? "Text" : "Accent");
    }

    void RefreshBest()
    {
        var best = Leaderboard.Best(GameSettings.Mode);
        BestLabel.Text = $"{T["Record"]} {best?.Score.ToString() ?? "—"}";
        SettingsBestLabel.Text = best is null ? T["NoRecord"] : $"{best.Score} · {best.Name}";
    }
}
