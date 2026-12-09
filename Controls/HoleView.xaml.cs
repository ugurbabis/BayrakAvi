namespace BayrakAvi.Controls;

/// <summary>
/// One hiding spot. The lid is a stack of Blender-rendered pixel-art frames (Tools/render_sprites.py):
/// frame 0 is the closed lid, 1-6 a rattle, 7-18 the lid swinging open. Only one frame is visible at a time.
/// Animating by switching frames, not by moving views, also avoids the stale pieces Windows left on screen
/// when whole holes were moved.
/// </summary>
public partial class HoleView : ContentView
{
    const double DesignDiameter = 132;   // the hole was laid out at this size; other sizes scale from it
    const double ArtWidth = 44, ArtHeight = 52;
    const int RattleFirst = 1, RattleLast = 6, OpenFirst = 7, OpenLast = 18, DustCount = 10;

    readonly List<Image> holeFrames = [];
    readonly List<Image> dustFrames = [];
    int shownHoleFrame;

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
        for (int i = 0; i <= OpenLast; i++) holeFrames.Add(AddFrame(HoleFrames, $"hole_{i:00}.png", visible: i == 0));
        for (int i = 0; i < DustCount; i++) dustFrames.Add(AddFrame(DustFrames, $"dust_{i:00}.png", visible: false));
        ApplySize();
    }

    static Image AddFrame(Grid stack, string file, bool visible)
    {
        var image = new Image { Source = file, Aspect = Aspect.Fill, Opacity = visible ? 1 : 0 };
        stack.Add(image);
        return image;
    }

    void OnTapped(object? sender, TappedEventArgs e) => Tapped?.Invoke(this, EventArgs.Empty);

    void ApplySize()
    {
        double d = Diameter, k = d / DesignDiameter;
        double w = d + 8, h = w * ArtHeight / ArtWidth;
        Area.WidthRequest = w;
        Area.HeightRequest = h;
        NumberLabel.FontSize = 24 * k;
        // the pit's centre is 10 art rows above the bottom of a frame
        double pit = h * 10 / ArtHeight;
        Glow.WidthRequest = w * 0.62;
        Glow.HeightRequest = h * 0.3;
        Glow.Margin = new Thickness(0, 0, 0, pit - h * 0.15);
        EmptyMark.FontSize = 26 * k;
        EmptyMark.Margin = new Thickness(0, 0, 0, pit - 4 * k);
        Flag.Scale = k;
        Flag.Margin = new Thickness(20 * k, 0, 0, pit);
    }

    void ShowHoleFrame(int index)
    {
        holeFrames[shownHoleFrame].Opacity = 0;
        holeFrames[index].Opacity = 1;
        shownHoleFrame = index;
    }

    async Task PlayHoleFrames(int first, int last, int frameMs)
    {
        for (int i = first; i <= last; i++)
        {
            ShowHoleFrame(i);
            await Task.Delay(frameMs);
        }
    }

    /// <summary>Rattles the lid in its hole, as if the flag is being hidden.</summary>
    public async Task WobbleAsync()
    {
        await PlayHoleFrames(RattleFirst, RattleLast, 70);
        ShowHoleFrame(0);
    }

    /// <summary>Swings the lid open, then shows the flag rising or a puff of dust.</summary>
    public async Task OpenAsync(bool hasFlag)
    {
        NumberLabel.Opacity = 0;
        await PlayHoleFrames(OpenFirst, OpenLast, 30);

        if (!hasFlag)
        {
            EmptyMark.IsVisible = true;
            await Task.WhenAll(PlayDust(), EmptyMark.FadeToAsync(1, 300));
            return;
        }

        Flag.TranslationY = 50;
        Flag.IsVisible = Glow.IsVisible = true;
        await Task.WhenAll(
            Glow.FadeToAsync(0.35, 300),
            Flag.FadeToAsync(1, 200),
            Flag.TranslateToAsync(0, 0, 600, Easing.SpringOut));
    }

    /// <summary>Joker: opens an empty hole and greys it out; it is out of the round.</summary>
    public async Task RemoveAsync()
    {
        await OpenAsync(false);
        await this.FadeToAsync(0.4, 200);
    }

    /// <summary>Attention Test mode: opens the lid to show the flag for a moment, then closes it again.</summary>
    public async Task PeekAsync(int showMs)
    {
        NumberLabel.Opacity = 0;
        await PlayHoleFrames(OpenFirst, OpenLast, 30);
        Flag.TranslationY = 50;
        Flag.IsVisible = true;
        await Task.WhenAll(Flag.FadeToAsync(1, 150), Flag.TranslateToAsync(0, 0, 400, Easing.CubicOut));
        await Task.Delay(showMs);
        await Task.WhenAll(Flag.FadeToAsync(0, 150), Flag.TranslateToAsync(0, 50, 200, Easing.CubicIn));
        Flag.IsVisible = false;
        for (int i = OpenLast; i >= OpenFirst; i--)   // the opening, backwards
        {
            ShowHoleFrame(i);
            await Task.Delay(25);
        }
        ShowHoleFrame(0);
        NumberLabel.Opacity = 1;
    }

    /// <summary>Attention Test mode: frames the hole and rattles its lid while its contents trade places.</summary>
    public async Task MarkAsync()
    {
        Mark.Opacity = 1;
        await WobbleAsync();
        Mark.Opacity = 0;
    }

    async Task PlayDust()
    {
        foreach (var frame in dustFrames)
        {
            frame.Opacity = 1;
            await Task.Delay(45);
            frame.Opacity = 0;
        }
    }

    /// <summary>Closes the lid again for a new round.</summary>
    public void Reset()
    {
        ShowHoleFrame(0);
        Opacity = 1;
        foreach (var frame in dustFrames) frame.Opacity = 0;
        NumberLabel.Opacity = 1;
        Mark.Opacity = 0;
        Glow.Opacity = Flag.Opacity = EmptyMark.Opacity = 0;
        // Collapse them too: on Windows, views left at opacity 0 briefly showed up as stray pieces.
        Glow.IsVisible = Flag.IsVisible = EmptyMark.IsVisible = false;
    }
}
