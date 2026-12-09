namespace BayrakAvi.Controls;

public partial class HoleView : ContentView
{
    const double DesignDiameter = 132;   // the hole was laid out at this size; other sizes scale from it
    const double ArtWidth = 44, ArtHeight = 34;

    public static readonly BindableProperty NumberProperty = BindableProperty.Create(
        nameof(Number), typeof(int), typeof(HoleView), 0,
        propertyChanged: (view, _, value) => ((HoleView)view).NumberLabel.Text = value.ToString());

    public static readonly BindableProperty DiameterProperty = BindableProperty.Create(
        nameof(Diameter), typeof(double), typeof(HoleView), DesignDiameter,
        propertyChanged: (view, _, _) => ((HoleView)view).ApplySize());

    public int Number
    {
        get => (int)GetValue(NumberProperty);
        set => SetValue(NumberProperty, value);
    }

    public double Diameter
    {
        get => (double)GetValue(DiameterProperty);
        set => SetValue(DiameterProperty, value);
    }

    public event EventHandler? Tapped;

    public HoleView()
    {
        InitializeComponent();
        ApplySize();
    }

    void OnTapped(object? sender, TappedEventArgs e) => Tapped?.Invoke(this, EventArgs.Empty);

    void ApplySize()
    {
        double d = Diameter, k = d / DesignDiameter;
        double w = d + 8, h = w * ArtHeight / ArtWidth;   // the pixel art is 44 x 34
        Area.WidthRequest = w;
        Area.HeightRequest = d + 18;                     // headroom for the flag
        PitImage.WidthRequest = Lid.WidthRequest = w;
        PitImage.HeightRequest = Lid.HeightRequest = h;
        NumberLabel.FontSize = 26 * k;
        Glow.WidthRequest = w * 0.62;
        Glow.HeightRequest = h * 0.36;
        Glow.Margin = new Thickness(0, 0, 0, h * 0.12);
        EmptyMark.FontSize = 30 * k;
        EmptyMark.Margin = new Thickness(0, 0, 0, h * 0.2);
        Flag.Scale = k;
        Flag.Margin = new Thickness(20 * k, 0, 0, h * 0.24);
    }

    /// <summary>
    /// Rattles the lid in its hole, as if the flag is being hidden. Only the lid turns:
    /// moving the hole or the lid left stale pieces of the screen behind on Windows.
    /// </summary>
    public async Task WobbleAsync()
    {
        // Rotation only, and small: turning it never draws far outside its own place.
        var random = Random.Shared;
        for (int i = 0; i < 3; i++)
            await Lid.RotateToAsync(random.Next(6, 12) * (i % 2 == 0 ? 1 : -1), 110, Easing.SinInOut);
        await Lid.RotateToAsync(0, 110, Easing.SinOut);
    }

    /// <summary>Lifts the lid, then shows the flag rising or an empty mark.</summary>
    public async Task OpenAsync(bool hasFlag)
    {
        // The lid lifts a little and fades, staying inside the hole's bounds. Flying it far above the hole
        // left trails of it on screen on Windows, which showed up when the next round started.
        await Task.WhenAll(
            Lid.TranslateToAsync(0, -Diameter * 0.12, 260, Easing.CubicIn),
            Lid.ScaleToAsync(1.08, 260),
            Lid.RotateToAsync(-12, 260),
            Lid.FadeToAsync(0, 260));

        if (!hasFlag)
        {
            EmptyMark.IsVisible = true;
            await EmptyMark.FadeToAsync(1, 150);
            return;
        }

        Flag.TranslationY = 50;
        Flag.IsVisible = Glow.IsVisible = true;
        await Task.WhenAll(
            Glow.FadeToAsync(0.35, 300),
            Flag.FadeToAsync(1, 200),
            Flag.TranslateToAsync(0, 0, 600, Easing.SpringOut));
    }

    /// <summary>Closes the lid again for a new round.</summary>
    public void Reset()
    {
        Lid.TranslationY = 0;
        Lid.Rotation = 0;
        Lid.Scale = 1;
        Lid.Opacity = 1;
        Glow.Opacity = Flag.Opacity = EmptyMark.Opacity = 0;
        // Collapse them too: on Windows, views left at opacity 0 inside a moving hole
        // briefly showed up as stray pieces (flag, glow) while the holes wobbled.
        Glow.IsVisible = Flag.IsVisible = EmptyMark.IsVisible = false;
    }
}
