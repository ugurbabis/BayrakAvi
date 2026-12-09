namespace BayrakAvi.Models;

/// <summary>
/// A flag the player can hide, drawn from flat shapes in flag units: the cloth is 1.5 long and 1 high,
/// (0, 0) is the top corner at the pole. Stripes and emblems are polygons drawn over the field colour.
/// </summary>
public sealed record FlagDesign(string Code, Color Field, IReadOnlyList<FlagPart> Parts)
{
    /// <summary>The flags on offer, Turkey first (the default).</summary>
    public static readonly IReadOnlyList<FlagDesign> All =
    [
        new("tr", Hex("#E30A17"), [.. CrescentAndStar(0.5, 0.5, 1, Colors.White)]),
        new("az", Hex("#00B5E2"),
        [
            Band(1 / 3.0, 2 / 3.0, Hex("#EF3340")),
            Band(2 / 3.0, 1, Hex("#509E2F")),
            // a smaller crescent and an eight-pointed star in the middle of the red band
            .. CrescentAndStar(0.66, 0.5, 0.42, Colors.White, starPoints: 8),
        ]),
        new("de", Hex("#000000"), [Band(1 / 3.0, 2 / 3.0, Hex("#DD0000")), Band(2 / 3.0, 1, Hex("#FFCE00"))]),
        new("fr", Hex("#FFFFFF"), [Column(0, 0.5, Hex("#0055A4")), Column(1, 1.5, Hex("#EF4135"))]),
        new("it", Hex("#FFFFFF"), [Column(0, 0.5, Hex("#009246")), Column(1, 1.5, Hex("#CE2B37"))]),
        new("ua", Hex("#0057B7"), [Band(0.5, 1, Hex("#FFD700"))]),
        new("jp", Hex("#FFFFFF"), [new FlagPart([.. Circle(0.75, 0.5, 0.3, 48)], Hex("#BC002D"))]),
    ];

    public static FlagDesign Find(string code) => All.FirstOrDefault(f => f.Code == code) ?? All[0];

    static Color Hex(string hex) => Color.FromArgb(hex);

    static FlagPart Band(double top, double bottom, Color color) => new([new(0, top), new(1.5, top), new(1.5, bottom), new(0, bottom)], color);

    static FlagPart Column(double left, double right, Color color) => new([new(left, 0), new(right, 0), new(right, 1), new(left, 1)], color);

    static IEnumerable<Point> Circle(double cx, double cy, double r, int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            double a = 2 * Math.PI * i / steps;
            yield return new Point(cx + r * Math.Cos(a), cy + r * Math.Sin(a));
        }
    }

    /// <summary>
    /// Crescent and star from the Turkish flag law: outer circle d = 1/2, inner circle d = 2/5 set 1/16 towards
    /// the fly, the star in a circle of d = 1/4, 1/3 beyond the inner circle. <paramref name="scale"/> 1 is the
    /// Turkish size; (cx, cy) is the centre of the outer circle.
    /// </summary>
    static IEnumerable<FlagPart> CrescentAndStar(double cx, double cy, double scale, Color color, int starPoints = 5)
    {
        double r1 = 0.25 * scale, r2 = 0.2 * scale, d = scale / 16;
        double ix = (d * d + r1 * r1 - r2 * r2) / (2 * d), iy = Math.Sqrt(r1 * r1 - ix * ix);
        double a1 = Math.Atan2(iy, ix), a2 = Math.Atan2(iy, ix - d);
        var crescent = new List<Point>();
        for (int i = 0; i <= 40; i++)   // outer edge, the long way round through the hoist side
        {
            double a = a1 + (2 * Math.PI - 2 * a1) * i / 40;
            crescent.Add(new Point(cx + r1 * Math.Cos(a), cy - r1 * Math.Sin(a)));
        }
        for (int i = 0; i <= 40; i++)   // inner edge back
        {
            double a = 2 * Math.PI - a2 - (2 * Math.PI - 2 * a2) * i / 40;
            crescent.Add(new Point(cx + d + r2 * Math.Cos(a), cy - r2 * Math.Sin(a)));
        }
        yield return new FlagPart(crescent, color);

        double R = 0.125 * scale, r = R * (starPoints == 5 ? 0.382 : 0.5), sx = cx + d + scale / 3 + R;
        var star = new List<Point>();
        for (int i = 0; i < starPoints * 2; i++)   // one point faces the crescent
        {
            double a = Math.PI + i * Math.PI / starPoints, radius = i % 2 == 0 ? R : r;
            star.Add(new Point(sx + radius * Math.Cos(a), cy + radius * Math.Sin(a)));
        }
        yield return new FlagPart(star, color);
    }
}

/// <summary>One flat shape on a flag, in flag units.</summary>
public sealed record FlagPart(IReadOnlyList<Point> Outline, Color Color);
