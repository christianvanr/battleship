using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Battleship.Game;

public sealed class Button(Rectangle bounds, string text, Color? color = null, SpriteFont? font = null)
{
    public Rectangle Bounds { get; set; } = bounds;
    public string Text { get; set; } = text;
    public bool Enabled { get; set; } = true;

    public bool Clicked(Input input) => Enabled && input.LeftClicked && Bounds.Contains(input.MousePos);

    public bool Hovered(Input input) => Enabled && Bounds.Contains(input.MousePos);

    /// <param name="dimmed">Draws the label greyed out while keeping the button clickable (used for "off" toggles).</param>
    public void Draw(Gfx g, Input input, bool dimmed = false)
    {
        var f = font ?? g.Medium;
        var baseColor = color ?? Theme.PanelLight;
        var bg = !Enabled ? Theme.Panel : Hovered(input) ? Color.Lerp(baseColor, Color.White, 0.18f) : baseColor;
        var textColor = !Enabled || dimmed ? Theme.TextDim * 0.7f : color.HasValue ? Theme.Background : Theme.Text;
        int radius = Math.Min(10, Bounds.Height / 3);

        g.FillRoundedRect(new Rectangle(Bounds.X, Bounds.Y + 3, Bounds.Width, Bounds.Height), radius, Color.Black * 0.35f);
        g.FillRoundedRect(Bounds, radius, bg);
        var size = g.Measure(f, Text);
        g.Text(f, Text, new Vector2(Bounds.Center.X, Bounds.Center.Y - size.Y / 2), textColor, Align.Center, shadow: !color.HasValue);
    }
}
