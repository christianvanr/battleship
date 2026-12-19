using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Battleship.Game;

/// <summary>
/// Side view of a warship, rasterised once into a texture (anti-aliased, no image assets).
/// Designed in a 400×170 unit box facing right; the waterline is at y = 140.
/// </summary>
public static class ShipArt
{
    public const float DesignWidth = 400, DesignHeight = 170;

    /// <summary>Virtual units per design unit on the menu screen.</summary>
    public const float MenuScale = 1.35f;
    public static readonly Vector2 Waterline = new(200, 140);
    public static readonly Vector2 FunnelTop = new(255, 72);

    private static readonly Color Hull = new(66, 78, 94);
    private static readonly Color DeckEdge = new(150, 162, 176);
    private static readonly Color Super = new(128, 140, 156);
    private static readonly Color SuperDark = new(98, 108, 124);
    private static readonly Color TurretColor = new(110, 122, 138);
    private static readonly Color Gun = new(58, 66, 78);
    private static readonly Color Dark = new(40, 44, 52);
    private static readonly Color Window = new(250, 218, 135);
    private static readonly Color BootTop = new(150, 50, 45);

    private abstract record Shape(Color Color)
    {
        public abstract RectangleF Bounds { get; }
        public abstract bool Contains(float x, float y);
    }

    private readonly record struct RectangleF(float X0, float Y0, float X1, float Y1);

    private sealed record Poly(Vector2[] Points, Color Color) : Shape(Color)
    {
        public override RectangleF Bounds =>
            new(Points.Min(p => p.X), Points.Min(p => p.Y), Points.Max(p => p.X), Points.Max(p => p.Y));

        public override bool Contains(float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = Points.Length - 1; i < Points.Length; j = i++)
            {
                var a = Points[i];
                var b = Points[j];
                if ((a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X)
                    inside = !inside;
            }
            return inside;
        }
    }

    private sealed record Circle(Vector2 Center, float Radius, Color Color) : Shape(Color)
    {
        public override RectangleF Bounds => new(Center.X - Radius, Center.Y - Radius, Center.X + Radius, Center.Y + Radius);
        public override bool Contains(float x, float y) => Vector2.DistanceSquared(new Vector2(x, y), Center) <= Radius * Radius;
    }

    private static Poly P(Color c, params float[] xy)
    {
        var pts = new Vector2[xy.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
        return new Poly(pts, c);
    }

    private static Poly R(Color c, float x0, float y0, float x1, float y1) => P(c, x0, y0, x1, y0, x1, y1, x0, y1);

    private static IEnumerable<Shape> Turret(float x0, float x1, float baseY, bool facingRight)
    {
        yield return P(TurretColor, x0, baseY, x1, baseY, x1 - 4, baseY - 10, x0 + 4, baseY - 10);
        float muzzle = facingRight ? x1 + 34 : x0 - 34;
        float root = facingRight ? x1 - 6 : x0 + 6;
        yield return P(Gun, root, baseY - 7.5f, muzzle, baseY - 9.5f, muzzle, baseY - 7.5f, root, baseY - 5.5f);
        yield return P(Dark, root, baseY - 4.5f, muzzle - (facingRight ? 3 : -3), baseY - 6f,
                       muzzle - (facingRight ? 3 : -3), baseY - 4.2f, root, baseY - 2.8f);
    }

    private static List<Shape> Design()
    {
        var s = new List<Shape>
        {
            // Pennant on the stern and the mast behind the superstructure.
            R(Dark, 13, 86, 15, 118),
            P(Theme.Accent, 15, 86, 36, 90, 15, 95),
            R(Dark, 203, 8, 206, 62),
            R(Dark, 189, 18, 220, 20),
            R(Dark, 197, 10, 212, 13),

            // Funnel with a dark band.
            P(SuperDark, 244, 72, 266, 72, 270, 116, 240, 116),
            P(Dark, 244, 72, 266, 72, 266.6f, 79, 243.2f, 79),

            // Superstructure, three levels.
            R(Super, 140, 92, 236, 118),
            R(Super, 158, 76, 226, 92),
            R(SuperDark, 176, 60, 216, 76),
            P(new Color(220, 225, 230), 145, 88, 160, 88, 158, 92, 147, 92),
            P(new Color(220, 225, 230), 216, 88, 231, 88, 229, 92, 218, 92),

            // Hull, deck edge and red boot-top at the waterline.
            P(Hull, 4, 114, 120, 117, 300, 114, 396, 102, 376, 152, 22, 152, 8, 128),
            P(DeckEdge, 4, 114, 120, 117, 300, 114, 396, 102, 395, 106, 300, 118, 120, 121, 5, 118),
            P(BootTop, 14, 138, 386, 138, 384, 144, 16, 144),
            new Circle(new Vector2(372, 117), 2.5f, Dark),

            // Barbettes for the raised turrets.
            R(SuperDark, 282, 104, 306, 116),
            R(SuperDark, 92, 104, 118, 116),
        };

        // Warm lit windows: bridge, superstructure, portholes.
        for (float x = 180; x <= 208; x += 7) s.Add(R(Window, x, 65, x + 4, 69));
        for (float x = 146; x <= 226; x += 10) s.Add(R(Window, x, 100, x + 4, 104));
        for (float x = 166; x <= 214; x += 12) s.Add(R(Window, x, 81, x + 3, 85));
        for (float x = 36; x <= 350; x += 15) s.Add(new Circle(new Vector2(x, 128), 1.7f, Window));

        s.AddRange(Turret(318, 346, 114, facingRight: true));
        s.AddRange(Turret(282, 308, 104, facingRight: true));
        s.AddRange(Turret(52, 80, 115, facingRight: false));
        s.AddRange(Turret(92, 118, 104, facingRight: false));
        return s;
    }

    /// <summary>Renders the ship at <paramref name="pixelsPerUnit"/> with 3×3 supersampling.</summary>
    public static Texture2D Build(GraphicsDevice device, float pixelsPerUnit)
    {
        const int ss = 3;
        int w = (int)MathF.Ceiling(DesignWidth * pixelsPerUnit);
        int h = (int)MathF.Ceiling(DesignHeight * pixelsPerUnit);
        var data = new Color[w * h];

        foreach (var shape in Design())
        {
            var b = shape.Bounds;
            int px0 = Math.Max(0, (int)(b.X0 * pixelsPerUnit) - 1), px1 = Math.Min(w - 1, (int)(b.X1 * pixelsPerUnit) + 1);
            int py0 = Math.Max(0, (int)(b.Y0 * pixelsPerUnit) - 1), py1 = Math.Min(h - 1, (int)(b.Y1 * pixelsPerUnit) + 1);
            for (int py = py0; py <= py1; py++)
            {
                for (int px = px0; px <= px1; px++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                            if (shape.Contains((px + (sx + 0.5f) / ss) / pixelsPerUnit, (py + (sy + 0.5f) / ss) / pixelsPerUnit))
                                hits++;
                    if (hits == 0) continue;

                    float a = hits / (float)(ss * ss);
                    ref var dst = ref data[py * w + px];
                    // Opaque source over premultiplied destination.
                    dst = new Color(
                        (int)(shape.Color.R * a + dst.R * (1 - a)),
                        (int)(shape.Color.G * a + dst.G * (1 - a)),
                        (int)(shape.Color.B * a + dst.B * (1 - a)),
                        (int)(255 * a + dst.A * (1 - a)));
                }
            }
        }

        var tex = new Texture2D(device, w, h);
        tex.SetData(data);
        return tex;
    }
}
