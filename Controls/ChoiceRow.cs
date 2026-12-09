using BayrakAvi.Localization;

namespace BayrakAvi.Controls;

/// <summary>
/// A row of equal-width chip buttons where one value is selected (mint).
/// Used for the guess (1..N), difficulty and number of rounds.
/// </summary>
public sealed class ChoiceRow : ContentView
{
    readonly Grid grid = new() { ColumnSpacing = 6 };
    readonly List<(int Value, Button Button)> buttons = [];
    Func<int, string> label = value => value.ToString();
    bool allowDeselect;
    bool locked;

    public ChoiceRow()
    {
        Content = grid;
        Loc.Instance.PropertyChanged += (_, _) => Refresh();   // labels may be translated
    }

    public int? Value { get; private set; }

    /// <summary>Raised when the player taps a chip (not when the code calls Select).</summary>
    public event EventHandler<int?>? Selected;

    /// <summary>When locked, only the selected chip stays active; the others fade out.</summary>
    public bool Locked
    {
        get => locked;
        set { locked = value; Refresh(); }
    }

    public void Setup(IReadOnlyList<int> values, int? selected, Func<int, string> label, bool allowDeselect = false)
    {
        this.label = label;
        this.allowDeselect = allowDeselect;
        grid.Clear();
        grid.ColumnDefinitions.Clear();
        buttons.Clear();

        foreach (int value in values)
        {
            var button = new Button { Style = (Style)Application.Current!.Resources["Chip"], WidthRequest = -1 };
            button.Clicked += (_, _) => OnChipClicked(value);
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            grid.Add(button, buttons.Count);
            buttons.Add((value, button));
        }
        Select(selected);
    }

    public void Select(int? value)
    {
        Value = value;
        Refresh();
    }

    void OnChipClicked(int value)
    {
        if (locked) return;
        Select(allowDeselect && Value == value ? null : value);
        Selected?.Invoke(this, Value);
    }

    void Refresh()
    {
        foreach (var (value, button) in buttons)
        {
            bool selected = value == Value;
            button.Text = label(value);
            button.BackgroundColor = Res(selected ? "Accent" : "Card");
            button.TextColor = Res(selected ? "OnAccent" : "Text");
            button.IsEnabled = !locked || selected;
        }
    }

    static Color Res(string key) => (Color)Application.Current!.Resources[key];
}
