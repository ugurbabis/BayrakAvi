using BayrakAvi.Localization;
using BayrakAvi.Models;

namespace BayrakAvi.Controls;

/// <summary>A small flat flag that can be bound in a list, e.g. Code="{Binding FlagCode}" on the leaderboard.</summary>
public sealed class FlagBadge : ContentView
{
    public static readonly BindableProperty CodeProperty = BindableProperty.Create(
        nameof(Code), typeof(string), typeof(FlagBadge), null,
        propertyChanged: (view, _, code) => ((FlagBadge)view).Show(code as string));

    public string? Code
    {
        get => (string?)GetValue(CodeProperty);
        set => SetValue(CodeProperty, value);
    }

    void Show(string? code)
    {
        var design = FlagDesign.Find(code ?? "");
        Content = FlagSwatch.Draw(design, 16);
        SemanticProperties.SetDescription(this, Loc.Instance[$"Flag_{design.Code}"]);
    }
}
