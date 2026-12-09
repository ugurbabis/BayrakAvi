using BayrakAvi.Localization;
using BayrakAvi.Models;
using Microsoft.Maui.Controls.Shapes;

namespace BayrakAvi.Controls;

/// <summary>Small flat flags in one row; tapping one makes it the flag hidden in the holes.</summary>
public sealed class FlagPicker : ContentView
{
    const double SwatchHeight = 22, SwatchWidth = SwatchHeight * 1.5;   // flags are 1.5 : 1
    readonly Dictionary<string, Border> items = [];

    public FlagPicker()
    {
        // A fixed grid, one column per flag: a wrapping FlexLayout measured these wrongly and hid them.
        var row = new Grid { ColumnSpacing = 4, HorizontalOptions = LayoutOptions.Start };
        foreach (var design in FlagDesign.All)
        {
            var item = new Border
            {
                Padding = 3,
                StrokeThickness = 2,
                StrokeShape = new RoundRectangle { CornerRadius = 0 },
                Content = Swatch(design),
            };
            item.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => GameSettings.FlagCode = design.Code) });
            items[design.Code] = item;
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.Add(item, row.ColumnDefinitions.Count - 1);
        }
        Content = row;

        Loc.Instance.PropertyChanged += (_, _) => Refresh();
        GameSettings.FlagChanged += (_, _) => Refresh();
        Refresh();
    }

    /// <summary>The flag drawn flat at swatch size from the same design the waving flag uses.</summary>
    static Grid Swatch(FlagDesign design)
    {
        var grid = new Grid
        {
            WidthRequest = SwatchWidth,
            HeightRequest = SwatchHeight,
            BackgroundColor = design.Field,
            IsClippedToBounds = true,
        };
        foreach (var part in design.Parts)
        {
            grid.Add(new Border
            {
                StrokeThickness = 0,
                Background = part.Color,
                WidthRequest = SwatchWidth,
                HeightRequest = SwatchHeight,
                StrokeShape = new Polygon { Points = [.. part.Outline.Select(p => new Point(p.X * SwatchHeight, p.Y * SwatchHeight))] },
            });
        }
        return grid;
    }

    void Refresh()
    {
        foreach (var (code, item) in items)
        {
            bool selected = code == GameSettings.FlagCode;
            item.Stroke = selected ? (Color)Application.Current!.Resources["Accent"] : Colors.Transparent;
            item.Opacity = selected ? 1 : 0.6;
            SemanticProperties.SetDescription(item, Loc.Instance[$"Flag_{code}"]);
        }
    }
}
