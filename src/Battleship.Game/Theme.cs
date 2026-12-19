using Microsoft.Xna.Framework;

namespace Battleship.Game;

public static class Theme
{
    public static readonly Color Background = new(10, 25, 47);
    public static readonly Color Panel = new(20, 44, 76);
    public static readonly Color PanelLight = new(32, 64, 104);
    public static readonly Color WaterDeep = new(18, 66, 116);
    public static readonly Color WaterLight = new(34, 104, 160);
    public static readonly Color Grid = Color.White * 0.14f;
    public static readonly Color ShipBody = new(138, 148, 160);
    public static readonly Color ShipDeck = new(98, 106, 118);
    public static readonly Color SunkBody = new(86, 46, 44);
    public static readonly Color SunkDeck = new(60, 32, 30);
    public static readonly Color Accent = new(255, 196, 64);
    public static readonly Color Hit = new(232, 72, 44);
    public static readonly Color Good = new(80, 200, 120);
    public static readonly Color Text = Color.White;
    public static readonly Color TextDim = new(168, 190, 212);

    /// <summary>Gently animated water colour for a cell.</summary>
    public static Color Water(int x, int y, float time)
    {
        float wave = 0.5f + 0.5f * MathF.Sin(time * 1.3f + x * 0.7f + y * 0.45f)
                          * MathF.Cos(time * 0.8f - y * 0.6f + x * 0.2f);
        return Color.Lerp(WaterDeep, WaterLight, wave * 0.6f);
    }
}
