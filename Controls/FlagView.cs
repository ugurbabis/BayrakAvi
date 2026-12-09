using BayrakAvi.Models;
using Microsoft.Maui.Controls.Shapes;

namespace BayrakAvi.Controls;

/// <summary>
/// A flag on a pole, built from shapes so the cloth can wave. By default it shows the flag chosen in
/// Settings and follows changes to it; set <see cref="Code"/> to pin one flag (the Settings picker does).
/// At rest the cloth has a gentle fixed ripple; WaveAsync makes it flutter and sends a light sweep across it.
/// Every part is a Border with a shape outline. Not GraphicsView or Shapes (Polygon, Ellipse): on Windows
/// those are Win2D canvases, and inside moving, fading views (the holes) they left stale pieces on screen.
/// </summary>
public class FlagView : ContentView
{
    const double RestAmplitude = 2.2;
    const double X0 = 19, Y0 = 12, H = 48;    // cloth position and height; length = 1.5 x height
    const double Width96 = 96;                // every layer spans the view's full 96 px width
    const int Samples = 30;                   // points along the cloth edges and light stops
    const double MaxStep = 0.05;              // longest straight piece of an outline, in flag units

    readonly Grid layers = [];
    readonly Border field = Part();
    readonly Border shade = Part();           // light and shadow over everything, from the wave
    readonly LinearGradientBrush light = new() { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
    readonly List<(Border Shape, Point[] Outline)> parts = [];

    string? code;
    double phase, amplitude = RestAmplitude, sweep = double.NaN;

    public FlagView()
    {
        WidthRequest = Width96;
        HeightRequest = 112;
        // The brush spans the whole shape; place the stops where the cloth is.
        for (int i = 0; i <= Samples; i++)
            light.GradientStops.Add(new GradientStop(Colors.Transparent, (float)((X0 + 1.5 * H * i / Samples) / Width96)));
        shade.Background = light;

        var pole = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 5 }, StrokeThickness = 0,
            WidthRequest = 10, HeightRequest = 100, Margin = new Thickness(10, 10, 0, 0),
            Background = new LinearGradientBrush([new GradientStop(Colors.White, 0), new GradientStop(Color.FromArgb("#B9C0C6"), 1)],
                new Point(0, 0.5), new Point(1, 0.5)),
        };
        var ball = new Border
        {
            StrokeShape = new Ellipse(), StrokeThickness = 0, Background = Colors.White,
            WidthRequest = 16, HeightRequest = 16, Margin = new Thickness(7, 2, 0, 0),
        };
        Add(pole);
        Add(ball);
        Content = layers;
        Build(FlagDesign.Find(GameSettings.FlagCode));

        // Follow the Settings choice only while on screen, so views that are gone are not kept alive.
        Loaded += (_, _) => GameSettings.FlagChanged += OnFlagChanged;
        Unloaded += (_, _) => GameSettings.FlagChanged -= OnFlagChanged;
    }

    /// <summary>The flag to show, e.g. "tr". Null (the default) follows the flag chosen in Settings.</summary>
    public string? Code
    {
        get => code;
        set { if (code == value) return; code = value; Build(FlagDesign.Find(value ?? GameSettings.FlagCode)); }
    }

    void OnFlagChanged(object? sender, EventArgs e)
    {
        if (code is null) Build(FlagDesign.Find(GameSettings.FlagCode));
    }

    void Add(View view)
    {
        view.HorizontalOptions = LayoutOptions.Start;
        view.VerticalOptions = LayoutOptions.Start;
        layers.Add(view);
    }

    // A flat filled outline as wide as the view; its shape is set in Redraw.
    static Border Part(Brush? fill = null) => new() { StrokeThickness = 0, Background = fill, WidthRequest = Width96, HeightRequest = 112 };

    void Build(FlagDesign design)
    {
        foreach (var (shape, _) in parts) layers.Remove(shape);
        layers.Remove(field);
        layers.Remove(shade);
        parts.Clear();

        field.Background = design.Field;
        Add(field);
        foreach (var part in design.Parts)
        {
            var shape = Part(part.Color);
            parts.Add((shape, [.. Densify(part.Outline)]));
            Add(shape);
        }
        Add(shade);
        Redraw();
    }

    /// <summary>Flutters the flag for a moment, with a light sweep over the cloth.</summary>
    public Task WaveAsync(int waves = 3)
    {
        var done = new TaskCompletionSource();
        new Animation(t =>
        {
            phase = t * waves * 2 * Math.PI;
            amplitude = RestAmplitude + 3.5 * Math.Sin(Math.PI * t);   // rises and settles
            sweep = -0.3 + 1.6 * t;
            Redraw();
        })
        .Commit(this, "Wave", length: (uint)(waves * 700), easing: Easing.Linear, finished: (_, _) =>
        {
            phase = 0;
            amplitude = RestAmplitude;
            sweep = double.NaN;
            Redraw();
            done.TrySetResult();
        });
        return done.Task;
    }

    /// <summary>Ends a running wave at once, e.g. when the card holding the flag closes.</summary>
    public void StopWave() => this.AbortAnimation("Wave");

    void Redraw()
    {
        var edge = new PointCollection();
        for (int i = 0; i <= Samples; i++) edge.Add(Map(1.5 * i / Samples, 0));
        for (int i = Samples; i >= 0; i--) edge.Add(Map(1.5 * i / Samples, 1));
        field.StrokeShape = new Polygon { Points = edge };
        shade.StrokeShape = new Polygon { Points = [.. edge] };

        for (int i = 0; i <= Samples; i++)
        {
            double l = Light((double)i / Samples);
            light.GradientStops[i].Color = (l >= 0 ? Colors.White : Colors.Black).WithAlpha((float)Math.Min(1, Math.Abs(l)));
        }

        foreach (var (shape, outline) in parts)
            shape.StrokeShape = new Polygon { Points = [.. outline.Select(p => Map(p.X, p.Y))] };
    }

    // Splits long straight edges (stripes) so they bend with the wave too.
    static IEnumerable<Point> Densify(IReadOnlyList<Point> outline)
    {
        for (int i = 0; i < outline.Count; i++)
        {
            Point a = outline[i], b = outline[(i + 1) % outline.Count];
            int steps = Math.Max(1, (int)Math.Ceiling(a.Distance(b) / MaxStep));
            for (int s = 0; s < steps; s++)
                yield return new Point(a.X + (b.X - a.X) * s / steps, a.Y + (b.Y - a.Y) * s / steps);
        }
    }

    // Flag units (height = 1, length = 1.5) to control coordinates, with the wave applied.
    // The wave grows away from the pole, where the cloth is held still.
    Point Map(double fx, double fy)
    {
        double u = fx / 1.5;
        return new Point(X0 + fx * H, Y0 + fy * H + amplitude * u * Math.Sin(2 * Math.PI * 1.1 * u - phase));
    }

    // Light across the cloth: brighter where it faces up, plus the moving sweep.
    double Light(double u)
    {
        double l = 0.10 * u * Math.Cos(2 * Math.PI * 1.1 * u - phase) * amplitude / RestAmplitude;
        if (!double.IsNaN(sweep)) l += 0.35 * Math.Exp(-Math.Pow((u - sweep) / 0.09, 2));
        return l;
    }
}
