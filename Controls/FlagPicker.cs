using BayrakAvi.Localization;
using BayrakAvi.Models;
using BayrakAvi.Services;

namespace BayrakAvi.Controls;

/// <summary>
/// The flags to search for, large and named, four per row. Tapping one makes it the flag hidden in the holes
/// (<see cref="GameSettings.FlagCode"/>); the last choice stays selected for the next game.
/// </summary>
public sealed class FlagPicker : ContentView
{
    const int Columns = 4;
    readonly Dictionary<string, (Border Swatch, Label Name)> items = [];

    public FlagPicker()
    {
        var grid = new Grid { ColumnSpacing = 6, RowSpacing = 10 };
        for (int c = 0; c < Columns; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        int i = 0;
        foreach (var design in FlagDesign.All)
        {
            var swatch = FlagSwatch.Create(design, () => GameSettings.FlagCode = design.Code, height: 36);
            swatch.HorizontalOptions = LayoutOptions.Center;
            var name = new Label { FontSize = 12, HorizontalTextAlignment = TextAlignment.Center };
            var cell = new VerticalStackLayout { Spacing = 4, Children = { swatch, name } };
            cell.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => GameSettings.FlagCode = design.Code) });
            if (i / Columns >= grid.RowDefinitions.Count) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.Add(cell, i % Columns, i / Columns);
            items[design.Code] = (swatch, name);
            i++;
        }
        Content = grid;

        Loc.Instance.PropertyChanged += (_, _) => Refresh();
        GameSettings.FlagChanged += (_, _) => Refresh();
        Refresh();
    }

    void Refresh()
    {
        foreach (var (code, (swatch, name)) in items)
        {
            bool selected = code == GameSettings.FlagCode;
            swatch.Stroke = selected ? (Color)Application.Current!.Resources["Accent"] : Colors.Transparent;
            swatch.Opacity = selected ? 1 : 0.6;
            name.Text = Loc.Instance[$"Flag_{code}"];
            name.TextColor = (Color)Application.Current!.Resources[selected ? "Accent" : "Muted"];
            SemanticProperties.SetDescription(swatch, name.Text);
        }
    }
}
