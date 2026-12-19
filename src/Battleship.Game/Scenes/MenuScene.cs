using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Battleship.Core;

namespace Battleship.Game.Scenes;

/// <summary>Main menu: evening sky, a warship rocking on the sea, buttons on the left.</summary>
public sealed class MenuScene : Scene
{
    private const int W = BattleshipGame.Width, H = BattleshipGame.Height;
    private const float SeaLevel = 578;
    private static readonly Vector2 ShipPos = new(770, SeaLevel);
    private static readonly Vector2 MoonPos = new(150, 105);

    private sealed class Smoke
    {
        public Vector2 Pos, Vel;
        public float Age, Life, Size;
    }

    private readonly (Button Button, Difficulty Difficulty, string Description)[] _levels;
    private readonly Button _highScores;
    private readonly Button _quit;
    private readonly List<Smoke> _smoke = [];
    private readonly (Vector2 Pos, float Size, float Phase)[] _stars;
    private float _nextPuff;

    public MenuScene(BattleshipGame app) : base(app)
    {
        const int x = 110, w = 300;
        _levels =
        [
            (new Button(new Rectangle(x, 200, w, 50), "Easy"), Difficulty.Easy,
                "The computer fires at random."),
            (new Button(new Rectangle(x, 260, w, 50), "Normal"), Difficulty.Normal,
                "The computer searches smartly and hunts after a hit."),
            (new Button(new Rectangle(x, 320, w, 50), "Hard", Theme.Accent), Difficulty.Hard,
                "The computer calculates where your ships are most likely to be."),
        ];
        _highScores = new Button(new Rectangle(x, 400, w, 46), "High Scores");
        _quit = new Button(new Rectangle(x, 456, w, 46), "Quit");

        var rng = new Random(12);
        _stars = Enumerable.Range(0, 70)
            .Select(_ => (new Vector2(rng.Next(W), rng.Next(10, 420)), 0.6f + (float)rng.NextDouble() * 1.2f, (float)rng.NextDouble() * 6))
            .ToArray();
    }

    public override void Update(float dt)
    {
        foreach (var (button, difficulty, _) in _levels)
            if (button.Clicked(Input))
                App.SwitchTo(new PlacementScene(App, difficulty));

        if (_highScores.Clicked(Input))
            App.SwitchTo(new HighScoresScene(App));

        if (_quit.Clicked(Input) || Input.KeyPressed(Keys.Escape))
            App.Exit();

        UpdateSmoke(dt);
    }

    private (Vector2 Offset, float Rotation) ShipMotion() =>
        (new Vector2(0, 4 * MathF.Sin(Time * 1.1f)), 0.012f * MathF.Sin(Time * 0.9f));

    /// <summary>Converts a point on the ship design to screen (virtual) coordinates, including the rocking.</summary>
    private Vector2 ShipPoint(Vector2 design)
    {
        var (offset, rotation) = ShipMotion();
        var local = (design - ShipArt.Waterline) * ShipArt.MenuScale;
        return ShipPos + offset + Vector2.Transform(local, Matrix.CreateRotationZ(rotation));
    }

    private void UpdateSmoke(float dt)
    {
        _nextPuff -= dt;
        if (_nextPuff <= 0)
        {
            _nextPuff = 0.28f;
            var rng = App.Rng;
            _smoke.Add(new Smoke
            {
                Pos = ShipPoint(ShipArt.FunnelTop),
                Vel = new Vector2(-14 - (float)rng.NextDouble() * 8, -22 - (float)rng.NextDouble() * 8),
                Life = 3.2f + (float)rng.NextDouble(),
                Size = 6 + (float)rng.NextDouble() * 3,
            });
        }
        foreach (var s in _smoke)
        {
            s.Age += dt;
            s.Pos += s.Vel * dt;
            s.Vel.X -= 4 * dt;
        }
        _smoke.RemoveAll(s => s.Age >= s.Life);
    }

    public override void Draw()
    {
        G.Begin();
        DrawSky();
        DrawShip();
        DrawFrontSea();

        float bob = MathF.Sin(Time * 1.5f) * 3;
        G.Text(G.Large, "BATTLESHIP", new Vector2(W / 2f, 34 + bob), Theme.Text, Align.Center);

        string subtitle = _levels.FirstOrDefault(l => l.Button.Hovered(Input)).Description ?? "Choose your opponent";
        bool hovering = _levels.Any(l => l.Button.Hovered(Input));
        G.Text(G.Medium, subtitle, new Vector2(W / 2f, 134), hovering ? Theme.Accent : Theme.TextDim, Align.Center);

        foreach (var (button, _, _) in _levels) button.Draw(G, Input);
        _highScores.Draw(G, Input);
        _quit.Draw(G, Input);
        G.End();
    }

    private void DrawSky()
    {
        var top = new Color(10, 18, 40);
        var horizon = new Color(44, 66, 110);
        const int bands = 40;
        float bandHeight = SeaLevel / bands;
        for (int i = 0; i < bands; i++)
            G.FillRect(new Rectangle(0, (int)(i * bandHeight), W, (int)bandHeight + 1),
                Color.Lerp(top, horizon, MathF.Pow(i / (float)(bands - 1), 1.6f)));

        foreach (var (pos, size, phase) in _stars)
            G.FillCircle(pos, size, Color.White * (0.45f + 0.4f * MathF.Sin(Time * 1.7f + phase)));

        // Moon with a soft glow.
        G.FillCircle(MoonPos, 70, new Color(255, 245, 210) * 0.05f);
        G.FillCircle(MoonPos, 48, new Color(255, 245, 210) * 0.08f);
        G.FillCircle(MoonPos, 32, new Color(246, 240, 214));
        G.FillCircle(MoonPos + new Vector2(-9, -6), 6, new Color(226, 220, 196));
        G.FillCircle(MoonPos + new Vector2(10, 9), 4, new Color(226, 220, 196));

        // Sea behind the ship, with the moon's reflection.
        G.FillRect(new Rectangle(0, (int)SeaLevel - 16, W, H), new Color(22, 50, 90));
        for (int i = 0; i < 6; i++)
        {
            float y = SeaLevel - 12 + i * 3.2f;
            float shimmer = 0.5f + 0.5f * MathF.Sin(Time * 3 + i * 1.7f);
            int half = (int)(26 - i * 3 + shimmer * 8);
            G.FillRect(new Rectangle((int)MoonPos.X - half, (int)y, half * 2, 2), new Color(255, 245, 210) * (0.35f * shimmer));
        }
    }

    private void DrawShip()
    {
        foreach (var s in _smoke)
        {
            float p = s.Age / s.Life;
            float alpha = (1 - p) * MathF.Min(1, s.Age * 4) * 0.35f;
            G.FillCircle(s.Pos, s.Size + p * 22, new Color(150, 156, 168) * alpha);
        }

        var (offset, rotation) = ShipMotion();
        var tex = G.Ship;
        float ppu = tex.Width / ShipArt.DesignWidth; // texture pixels per design unit
        G.Batch.Draw(tex, ShipPos + offset, null, Color.White, rotation, ShipArt.Waterline * ppu,
            ShipArt.MenuScale / ppu, SpriteEffects.None, 0f);

        // Bow wave.
        var bow = ShipPoint(new Vector2(388, 140));
        for (int i = 0; i < 4; i++)
        {
            float wobble = MathF.Sin(Time * 4 + i * 1.3f);
            G.FillCircle(bow + new Vector2(-i * 14, 2 + wobble), 5 - i * 0.8f, Color.White * (0.5f - i * 0.1f));
        }
    }

    private void DrawFrontSea()
    {
        var front = new Color(26, 62, 108);
        var crest = new Color(70, 110, 160);
        const int step = 5;
        for (int x = 0; x < W; x += step)
        {
            float y = SeaLevel + 6 + 3 * MathF.Sin(x * 0.028f + Time * 1.4f) + 2 * MathF.Sin(x * 0.071f - Time * 2.1f);
            G.FillRect(new Rectangle(x, (int)y, step, H - (int)y), front);
            G.FillRect(new Rectangle(x, (int)y, step, 2), crest * 0.8f);
        }
        for (int i = 0; i < 4; i++)
        {
            float y = SeaLevel + 26 + i * 12;
            for (int x = (int)((Time * (12 + i * 6) + i * 70) % 160) - 160; x < W; x += 160)
                G.FillRect(new Rectangle(x, (int)(y + 2 * MathF.Sin(Time + x)), 40 + i * 6, 2), crest * 0.35f);
        }
    }
}
