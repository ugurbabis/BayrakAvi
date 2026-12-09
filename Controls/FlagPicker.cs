using BayrakAvi.Localization;
using BayrakAvi.Models;
using Microsoft.Maui.Controls.Shapes;

namespace BayrakAvi.Controls;

/// <summary>Small flags in a row; tapping one makes it the flag hidden in the holes.</summary>
public sealed class FlagPicker : ContentView
{
    const double FlagScale = 0.4;                // a FlagView is 96 x 112; shown at 40 %
    readonly Dictionary<string, Border> items = [];

    public FlagPicker()
    {
        var row = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var design in FlagDesign.All)
        {
            var flag = new FlagView { Code = design.Code, Scale = FlagScale, AnchorX = 0, AnchorY = 0 };
            var item = new Border
            {
                WidthRequest = 44,
                HeightRequest = 50,
                Margin = new Thickness(0, 0, 4, 4),
                StrokeThickness = 2,
                StrokeShape = new RoundRectangle { CornerRadius = 0 },
                // the cloth starts 19 px from the pole side and is 72 px long; centre it in the box
                Content = new Grid { WidthRequest = 96 * FlagScale, HeightRequest = 112 * FlagScale, Margin = new Thickness(-6, 0, 0, 0), Children = { flag } },
            };
            item.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => GameSettings.FlagCode = design.Code) });
            items[design.Code] = item;
            row.Add(item);
        }
        Content = row;

        Loc.Instance.PropertyChanged += (_, _) => Refresh();
        GameSettings.FlagChanged += (_, _) => Refresh();
        Refresh();
    }

    void Refresh()
    {
        foreach (var (code, item) in items)
        {
            bool selected = code == GameSettings.FlagCode;
            item.Stroke = selected ? (Color)Application.Current!.Resources["Accent"] : Colors.Transparent;
            item.Opacity = selected ? 1 : 0.55;
            SemanticProperties.SetDescription(item, Loc.Instance[$"Flag_{code}"]);
        }
    }
}
