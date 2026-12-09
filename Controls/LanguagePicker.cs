using BayrakAvi.Localization;
using BayrakAvi.Models;

namespace BayrakAvi.Controls;

/// <summary>A row of flags, one per UI language. The selected language gets an accent frame.</summary>
public sealed class LanguagePicker : ContentView
{
    // The flag shown for each language.
    static readonly Dictionary<string, string> FlagOf = new() { ["tr"] = "tr", ["en"] = "gb", ["ru"] = "ru", ["de"] = "de" };

    readonly Dictionary<string, Border> items = [];

    public LanguagePicker()
    {
        foreach (var language in Loc.Languages)
        {
            var item = FlagSwatch.Create(FlagDesign.Find(FlagOf[language]), () => Loc.Instance.SetLanguage(language));
            SemanticProperties.SetDescription(item, language.ToUpperInvariant());
            items[language] = item;
        }
        Content = FlagSwatch.Row(items.Values);

        Loc.Instance.PropertyChanged += (_, _) => Refresh();
        Refresh();
    }

    void Refresh()
    {
        foreach (var (language, item) in items)
        {
            bool selected = language == Loc.Instance.Language;
            item.Stroke = selected ? (Color)Application.Current!.Resources["Accent"] : Colors.Transparent;
            item.Opacity = selected ? 1 : 0.6;
        }
    }
}
