using Microsoft.Maui.Controls.Shapes;

namespace BayrakAvi.Controls;

/// <summary>
/// The Turkish flag on a pole, built from shapes so the cloth can wave.
/// At rest the cloth has a gentle fixed ripple; WaveAsync makes it flutter and sends a light sweep across it.
/// Every part is a Border with a shape outline. Not GraphicsView or Shapes (Polygon, Ellipse): on Windows
/// those are Win2D canvases, and inside moving, fading views (the holes) they left stale pieces on screen.
/// </summary>
public class FlagView : ContentView
{
    const double RestAmplitude = 2.2;
    const double X0 = 19, Y0 = 12, H = 48;    // cloth position and height; length = 1.5 x height (official)
    const int Samples = 30;                   // points along the cloth edges
    static readonly Color Red = Color.FromArgb("#E30A17");

    static readonly Point[] CrescentShape = [.. Crescent()];
    static readonly Point[] StarShape = [.. Star()];

    readonly Border cloth = Part(null);
    readonly Border crescent = Part(Colors.White);
    readonly Border star = Part(Colors.White);
    readonly LinearGradientBrush light = new() { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };

    double phase, amplitude = RestAmplitude, sweep = double.NaN;

    public FlagView()
    {
        WidthRequest = 96;
        HeightRequest = 112;
        // The brush spans the whole 96 px wide shape; place the stops where the cloth is.
        for (int i = 0; i <= Samples; i++) light.GradientStops.Add(new GradientStop(Red, (float)((X0 + 1.5 * H * i / Samples) / 96)));
        cloth.Background = light;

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

        var layers = new Grid();
        foreach (var shape in new[] { cloth, crescent, star }) { shape.WidthRequest = 96; shape.HeightRequest = 112; }
        foreach (View view in new View[] { pole, ball, cloth, crescent, star })
        {
            view.HorizontalOptions = LayoutOptions.Start;
            view.VerticalOptions = LayoutOptions.Start;
            layers.Add(view);
        }
        Content = layers;
        Redraw();
    }

    // A flat filled outline; its shape is set in Redraw.
    static Border Part(Brush? fill) => new() { StrokeThickness = 0, Background = fill };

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
        cloth.StrokeShape = new Polygon { Points = edge };

        for (int i = 0; i <= Samples; i++)
        {
            double l = Light((double)i / Samples);
            light.GradientStops[i].Color = l >= 0 ? Mix(Red, Colors.White, l) : Mix(Red, Colors.Black, -l);
        }

        crescent.StrokeShape = new Polygon { Points = [.. CrescentShape.Select(p => Map(p.X, p.Y))] };
        star.StrokeShape = new Polygon { Points = [.. StarShape.Select(p => Map(p.X, p.Y))] };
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

    static Color Mix(Color a, Color b, double t) =>
        new((float)(a.Red + (b.Red - a.Red) * t), (float)(a.Green + (b.Green - a.Green) * t), (float)(a.Blue + (b.Blue - a.Blue) * t));

    // Crescent from the official construction: outer circle d = 1/2, inner circle d = 2/5,
    // centres 1/2 and 1/2 + 1/16 from the hoist. The shape is the outer circle minus the inner one.
    static IEnumerable<Point> Crescent()
    {
        const double r1 = 0.25, r2 = 0.2, d = 1 / 16.0, cx = 0.5, cy = 0.5;
        double ix = (d * d + r1 * r1 - r2 * r2) / (2 * d), iy = Math.Sqrt(r1 * r1 - ix * ix);
        double a1 = Math.Atan2(iy, ix), a2 = Math.Atan2(iy, ix - d);
        for (int i = 0; i <= 40; i++)   // outer edge, the long way round through the hoist side
        {
            double a = a1 + (2 * Math.PI - 2 * a1) * i / 40;
            yield return new Point(cx + r1 * Math.Cos(a), cy - r1 * Math.Sin(a));
        }
        for (int i = 0; i <= 40; i++)   // inner edge back
        {
            double a = 2 * Math.PI - a2 - (2 * Math.PI - 2 * a2) * i / 40;
            yield return new Point(cx + d + r2 * Math.Cos(a), cy - r2 * Math.Sin(a));
        }
    }

    // Five-pointed star in a circle of d = 1/4, 1/3 beyond the inner circle, one point facing the crescent.
    static IEnumerable<Point> Star()
    {
        const double R = 0.125, r = R * 0.382, cx = 0.5 + 1 / 16.0 + 1 / 3.0 + R, cy = 0.5;
        for (int i = 0; i < 10; i++)
        {
            double a = Math.PI + i * Math.PI / 5, radius = i % 2 == 0 ? R : r;
            yield return new Point(cx + radius * Math.Cos(a), cy + radius * Math.Sin(a));
        }
    }
}
