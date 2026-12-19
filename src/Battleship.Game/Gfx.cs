using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Battleship.Game;

public enum Align { Left, Center, Right }

/// <summary>Drawing helpers. All shapes are built from generated textures; no image assets.</summary>
public sealed class Gfx
{
    private const int CircleRadius = 64;

    public Gfx(GraphicsDevice device, ContentManager content, float scale, float fontScale)
    {
        Scale = scale;
        FontScale = fontScale;
        Batch = new SpriteBatch(device);
        Pixel = new Texture2D(device, 1, 1);
        Pixel.SetData([Color.White]);
        Circle = MakeCircle(device, ring: false);
        Ring = MakeCircle(device, ring: true);
        Ship = ShipArt.Build(device, ShipArt.MenuScale * fontScale);
        Small = content.Load<SpriteFont>("Fonts/Small");
        Medium = content.Load<SpriteFont>("Fonts/Medium");
        Large = content.Load<SpriteFont>("Fonts/Large");
    }

    /// <summary>Virtual-to-screen scale. Scenes draw in virtual 1100x650 coordinates.</summary>
    public float Scale { get; }

    /// <summary>Scale the sprite fonts were built for; text is drawn at 1/FontScale so it is virtual-sized.</summary>
    public float FontScale { get; }
    public SpriteBatch Batch { get; }
    public Texture2D Pixel { get; }
    public Texture2D Circle { get; }
    public Texture2D Ring { get; }
    public Texture2D Ship { get; }
    public SpriteFont Small { get; }
    public SpriteFont Medium { get; }
    public SpriteFont Large { get; }

    public void Begin(Matrix? transform = null) =>
        Batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: (transform ?? Matrix.Identity) * Matrix.CreateScale(Scale));

    public void End() => Batch.End();

    /// <summary>Returns <paramref name="r"/> grown by dx/dy on every side (negative shrinks).</summary>
    public static Rectangle Inflate(Rectangle r, int dx, int dy) =>
        new(r.X - dx, r.Y - dy, r.Width + 2 * dx, r.Height + 2 * dy);

    public void FillRect(Rectangle r, Color c) => Batch.Draw(Pixel, r, c);

    public void DrawRect(Rectangle r, Color c, int t = 1)
    {
        FillRect(new Rectangle(r.X, r.Y, r.Width, t), c);
        FillRect(new Rectangle(r.X, r.Bottom - t, r.Width, t), c);
        FillRect(new Rectangle(r.X, r.Y + t, t, r.Height - 2 * t), c);
        FillRect(new Rectangle(r.Right - t, r.Y + t, t, r.Height - 2 * t), c);
    }

    public void FillCircle(Vector2 center, float radius, Color c) =>
        Batch.Draw(Circle, center, null, c, 0f, new Vector2(CircleRadius), radius / CircleRadius, SpriteEffects.None, 0f);

    public void DrawRing(Vector2 center, float radius, Color c) =>
        Batch.Draw(Ring, center, null, c, 0f, new Vector2(CircleRadius), radius / CircleRadius, SpriteEffects.None, 0f);

    /// <summary>Rounded rectangle. Use opaque colours only (the parts overlap).</summary>
    public void FillRoundedRect(Rectangle r, int radius, Color c)
    {
        radius = Math.Min(radius, Math.Min(r.Width, r.Height) / 2);
        FillRect(new Rectangle(r.X + radius, r.Y, r.Width - 2 * radius, r.Height), c);
        FillRect(new Rectangle(r.X, r.Y + radius, r.Width, r.Height - 2 * radius), c);
        FillCircle(new Vector2(r.X + radius, r.Y + radius), radius, c);
        FillCircle(new Vector2(r.Right - radius, r.Y + radius), radius, c);
        FillCircle(new Vector2(r.X + radius, r.Bottom - radius), radius, c);
        FillCircle(new Vector2(r.Right - radius, r.Bottom - radius), radius, c);
    }

    /// <summary>Text size in virtual coordinates.</summary>
    public Vector2 Measure(SpriteFont font, string text) => font.MeasureString(text) / FontScale;

    public void Text(SpriteFont font, string text, Vector2 pos, Color color, Align align = Align.Left, bool shadow = true)
    {
        var size = Measure(font, text);
        if (align == Align.Center) pos.X -= size.X / 2;
        else if (align == Align.Right) pos.X -= size.X;
        // Fonts are built at FontScale x size; at the default scale they map 1:1 to screen pixels.
        pos = new Vector2(MathF.Round(pos.X * Scale), MathF.Round(pos.Y * Scale)) / Scale;
        float s = 1f / FontScale;
        if (shadow) Batch.DrawString(font, text, pos + new Vector2(2, 2), Color.Black * 0.45f, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
        Batch.DrawString(font, text, pos, color, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
    }

    private static Texture2D MakeCircle(GraphicsDevice device, bool ring)
    {
        int size = CircleRadius * 2;
        var data = new Color[size * size];
        const float ringWidth = 7f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(CircleRadius));
                float a = ring
                    ? Math.Clamp(ringWidth / 2 + 0.75f - MathF.Abs(d - (CircleRadius - ringWidth / 2 - 1)), 0f, 1f)
                    : Math.Clamp(CircleRadius - d, 0f, 1f);
                data[y * size + x] = Color.White * a; // premultiplied alpha
            }
        }
        var tex = new Texture2D(device, size, size);
        tex.SetData(data);
        return tex;
    }
}
