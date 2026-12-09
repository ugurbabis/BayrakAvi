using BayrakAvi.Localization;
using Microsoft.Maui.Controls.Shapes;

namespace BayrakAvi.Controls;

/// <summary>A row of round flag buttons. The selected language gets a mint ring.</summary>
public sealed class LanguagePicker : ContentView
{
    const double Size = 38;
    readonly Dictionary<string, Border> items = [];

    public LanguagePicker()
    {
        var row = new HorizontalStackLayout { Spacing = 12, HorizontalOptions = LayoutOptions.Center };
        foreach (var language in Loc.Languages)
        {
            double inner = Size - 10;   // room for the 2 px ring and 3 px gap
            var item = new Border
            {
                WidthRequest = Size,
                HeightRequest = Size,
                Padding = 3,
                StrokeThickness = 2,
                StrokeShape = new RoundRectangle { CornerRadius = Size / 2 },
                Content = new Image
                {
                    Source = $"flag_{language}.png",
                    WidthRequest = inner,
                    HeightRequest = inner,
                    Clip = new EllipseGeometry(new Point(inner / 2, inner / 2), inner / 2, inner / 2),
                },
            };
            item.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Loc.Instance.SetLanguage(language)) });
            SemanticProperties.SetDescription(item, language.ToUpperInvariant());
            items[language] = item;
            row.Add(item);
        }
        Content = row;

        Loc.Instance.PropertyChanged += (_, _) => Refresh();
        Refresh();
    }

    void Refresh()
    {
        foreach (var (language, item) in items)
        {
            bool selected = language == Loc.Instance.Language;
            item.Stroke = selected ? (Color)Application.Current!.Resources["Accent"] : Colors.Transparent;
            item.Opacity = selected ? 1 : 0.45;
        }
    }
}
