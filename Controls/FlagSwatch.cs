using BayrakAvi.Models;
using Microsoft.Maui.Controls.Shapes;

namespace BayrakAvi.Controls;

/// <summary>
/// A small flat flag in a selectable frame, the same size everywhere: the language row and the flag row
/// use it, so both rows match. Drawn from a <see cref="FlagDesign"/>, not from image files.
/// </summary>
public static class FlagSwatch
{
    public const double Height = 22, Width = Height * 1.5;   // flags are 1.5 : 1

    /// <summary>A framed swatch; set its Stroke to mark it as selected.</summary>
    public static Border Create(FlagDesign design, Action onTap, double height = Height)
    {
        var item = new Border
        {
            Padding = 3,
            StrokeThickness = 2,
            Stroke = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = 0 },
            Content = Draw(design, height),
        };
        item.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onTap) });
#if WINDOWS
        KeyboardFocus.Attach(item, onTap);   // Tab / arrow keys reach it, Enter picks it
#endif
        return item;
    }

    /// <summary>The flat flag alone, <paramref name="height"/> high and 1.5 times as long.</summary>
    public static Grid Draw(FlagDesign design, double height = Height)
    {
        double width = height * 1.5;
        var grid = new Grid { WidthRequest = width, HeightRequest = height, BackgroundColor = design.Field, IsClippedToBounds = true };
        foreach (var part in design.Parts)
        {
            grid.Add(new Border
            {
                StrokeThickness = 0,
                Background = part.Color,
                WidthRequest = width,
                HeightRequest = height,
                StrokeShape = new Polygon { Points = [.. part.Outline.Select(p => new Point(p.X * height, p.Y * height))] },
            });
        }
        return grid;
    }

    /// <summary>Lays swatches out in one row with even spacing.</summary>
    public static Grid Row(IEnumerable<Border> items)
    {
        var row = new Grid { ColumnSpacing = 4, HorizontalOptions = LayoutOptions.Start };
        foreach (var item in items)
        {
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.Add(item, row.ColumnDefinitions.Count - 1);
        }
        return row;
    }
}
