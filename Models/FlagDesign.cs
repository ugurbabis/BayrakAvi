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
        // USA: 13 stripes, and 50 stars in a blue canton (rows of 6 and 5). The cloth here is 1.5 long, not 1.9,
        // so the canton keeps its official share of the length (40%) and height (7 stripes).
        new("us", Hex("#FFFFFF"),
        [
            .. Enumerable.Range(0, 7).Select(i => Band(2 * i / 13.0, (2 * i + 1) / 13.0, Hex("#B22234"))),
            new FlagPart([new(0, 0), new(0.6, 0), new(0.6, 7 / 13.0), new(0, 7 / 13.0)], Hex("#3C3B6E")),
            UsStars(),
        ]),
        new("de", Hex("#000000"), [Band(1 / 3.0, 2 / 3.0, Hex("#DD0000")), Band(2 / 3.0, 1, Hex("#FFCE00"))]),
        new("fr", Hex("#FFFFFF"), [Column(0, 0.5, Hex("#0055A4")), Column(1, 1.5, Hex("#EF4135"))]),
        new("it", Hex("#FFFFFF"), [Column(0, 0.5, Hex("#009246")), Column(1, 1.5, Hex("#CE2B37"))]),
        new("ua", Hex("#0057B7"), [Band(0.5, 1, Hex("#FFD700"))]),
        new("jp", Hex("#FFFFFF"), [new FlagPart([.. Circle(0.75, 0.5, 0.3, 48)], Hex("#BC002D"))]),
    ];

    /// <summary>Flags used only for the language buttons.</summary>
    static readonly IReadOnlyList<FlagDesign> LanguageOnly =
    [
        new("ru", Hex("#FFFFFF"), [Band(1 / 3.0, 2 / 3.0, Hex("#0039A6")), Band(2 / 3.0, 1, Hex("#D52B1E"))]),
        new("gb", Hex("#012169"),
        [
            Line(0, 0, 1.5, 1, 0.2, Colors.White), Line(1.5, 0, 0, 1, 0.2, Colors.White),
            Line(0, 0, 1.5, 1, 0.067, Hex("#C8102E")), Line(1.5, 0, 0, 1, 0.067, Hex("#C8102E")),
            Column(0.583, 0.917, Colors.White), Band(1 / 3.0, 2 / 3.0, Colors.White),
            Column(0.65, 0.85, Hex("#C8102E")), Band(0.4, 0.6, Hex("#C8102E")),
        ]),
    ];

    public static FlagDesign Find(string code) =>
        All.FirstOrDefault(f => f.Code == code) ?? LanguageOnly.FirstOrDefault(f => f.Code == code) ?? All[0];

    static Color Hex(string hex) => Color.FromArgb(hex);

    static FlagPart Band(double top, double bottom, Color color) => new([new(0, top), new(1.5, top), new(1.5, bottom), new(0, bottom)], color);

    static FlagPart Column(double left, double right, Color color) => new([new(left, 0), new(right, 0), new(right, 1), new(left, 1)], color);

    // A straight stripe of the given width from (x0, y0) to (x1, y1), e.g. a diagonal of a saltire.
    static FlagPart Line(double x0, double y0, double x1, double y1, double width, Color color)
    {
        double dx = x1 - x0, dy = y1 - y0, length = Math.Sqrt(dx * dx + dy * dy);
        double nx = -dy / length * width / 2, ny = dx / length * width / 2;
        return new([new(x0 + nx, y0 + ny), new(x1 + nx, y1 + ny), new(x1 - nx, y1 - ny), new(x0 - nx, y0 - ny)], color);
    }

    /// <summary>
    /// The 50 stars of the US canton as one outline: each star is drawn and the path walks back to the start
    /// along the same line, so the joins have no area. One shape instead of 50 keeps the waving flag fast.
    /// </summary>
    static FlagPart UsStars()
    {
        const double width = 0.6, height = 7 / 13.0, radius = 0.0616 / 2;
        double gx = width / 12, gy = height / 10;
        var outline = new List<Point>();
        var start = new Point(0, 0);
        for (int row = 0; row < 9; row++)
        {
            int count = row % 2 == 0 ? 6 : 5;
            for (int k = 0; k < count; k++)
            {
                double cx = (row % 2 == 0 ? 2 * k + 1 : 2 * k + 2) * gx, cy = (row + 1) * gy;
                var star = Star(cx, cy, radius, 0.382 * radius, 5, -Math.PI / 2).ToList();
                outline.Add(start);
                outline.AddRange(star);
                outline.Add(star[0]);
                outline.Add(start);
            }
        }
        return new FlagPart(outline, Colors.White);
    }

    // A star with its first point at the given angle (-pi/2 = pointing up).
    static IEnumerable<Point> Star(double cx, double cy, double outer, double inner, int points, double angle)
    {
        for (int i = 0; i < points * 2; i++)
        {
            double a = angle + i * Math.PI / points, r = i % 2 == 0 ? outer : inner;
            yield return new Point(cx + r * Math.Cos(a), cy + r * Math.Sin(a));
        }
    }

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
