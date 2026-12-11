using BayrakAvi.Localization;
using BayrakAvi.Models;
using BayrakAvi.Services;

namespace BayrakAvi.Controls;

/// <summary>Small flat flags in one row; tapping one makes it the flag hidden in the holes.</summary>
public sealed class FlagPicker : ContentView
{
    readonly Dictionary<string, Border> items = [];

    public FlagPicker()
    {
        foreach (var design in FlagDesign.All)
            items[design.Code] = FlagSwatch.Create(design, () => GameSettings.FlagCode = design.Code);
        Content = FlagSwatch.Row(items.Values);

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
            item.Opacity = selected ? 1 : 0.6;
            SemanticProperties.SetDescription(item, Loc.Instance[$"Flag_{code}"]);
        }
    }
}
