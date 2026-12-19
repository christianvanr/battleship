using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Battleship.Core;

namespace Battleship.Game.Scenes;

/// <summary>Shown after a win: fireworks, the result, name entry for the high score list, then the table.</summary>
public sealed class VictoryScene : Scene
{
    private const int W = BattleshipGame.Width;

    private sealed class Particle
    {
        public Vector2 Pos, Vel;
        public Color Color;
        public float Life, MaxLife, Size;
    }

    private static readonly Color[] FireworkColors =
    [
        new(255, 196, 64), new(255, 90, 70), new(90, 200, 255), new(120, 230, 140), new(230, 120, 255), Color.White,
    ];

    private readonly Match _match;
    private readonly int _shots;
    private readonly bool _qualifies;
    private readonly List<Particle> _particles = [];
    private readonly Rectangle _nameBox = new(W / 2 - 220, 262, 300, 50);
    private readonly Button _save = new(new Rectangle(W / 2 + 92, 262, 128, 50), "Save", Theme.Accent);
    private readonly Button _again = new(new Rectangle(W / 2 - 210, 594, 200, 46), "Play again", Theme.Accent);
    private readonly Button _menu = new(new Rectangle(W / 2 + 10, 594, 200, 46), "Menu");

    private string _name = "";
    private bool _saved;
    private int _rank = -1;
    private float _nextBurst;

    public VictoryScene(BattleshipGame app, Match match) : base(app)
    {
        _match = match;
        _shots = match.ComputerBoard.ShotsFired;
        _qualifies = App.HighScores.Qualifies(_shots, match.Difficulty);
        for (int i = 0; i < 3; i++) Burst();
    }

    private bool EnteringName => _qualifies && !_saved;

    public override void Update(float dt)
    {
        UpdateFireworks(dt);

        if (EnteringName)
        {
            foreach (char c in Input.TypedText)
                if (_name.Length < HighScoreTable.MaxNameLength) _name += HighScoreTable.ToUpper(c);
            if (Input.KeyPressed(Keys.Back) && _name.Length > 0) _name = _name[..^1];

            _save.Enabled = _name.Trim().Length > 0;
            if (_save.Clicked(Input) || (_save.Enabled && Input.KeyPressed(Keys.Enter)))
                SaveScore();
        }
        else if (Input.KeyPressed(Keys.Enter))
        {
            App.SwitchTo(new PlacementScene(App, _match.Difficulty));
            return;
        }

        if (Input.KeyPressed(Keys.Escape) || _menu.Clicked(Input)) App.SwitchTo(new MenuScene(App));
        else if (_again.Clicked(Input)) App.SwitchTo(new PlacementScene(App, _match.Difficulty));
    }

    private void SaveScore()
    {
        _rank = App.HighScores.Add(new HighScore(_name, _shots, _match.Difficulty, DateTime.Now));
        try { App.HighScores.Save(Storage.HighScoresPath); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* keep playing */ }
        _saved = true;
        for (int i = 0; i < 2; i++) Burst();
    }

    private void UpdateFireworks(float dt)
    {
        _nextBurst -= dt;
        if (_nextBurst <= 0)
        {
            Burst();
            _nextBurst = 0.45f + (float)App.Rng.NextDouble() * 0.6f;
        }

        foreach (var p in _particles)
        {
            p.Vel.Y += 140 * dt;
            p.Vel *= 1 - 0.9f * dt;
            p.Pos += p.Vel * dt;
            p.Life -= dt;
        }
        _particles.RemoveAll(p => p.Life <= 0);
    }

    private void Burst()
    {
        var rng = App.Rng;
        var center = new Vector2(80 + (float)rng.NextDouble() * (W - 160), 60 + (float)rng.NextDouble() * 220);
        var color = FireworkColors[rng.Next(FireworkColors.Length)];
        int count = 50 + rng.Next(30);
        for (int i = 0; i < count; i++)
        {
            float angle = (float)(rng.NextDouble() * MathF.Tau);
            float speed = 80 + (float)rng.NextDouble() * 170;
            float life = 1.1f + (float)rng.NextDouble() * 0.8f;
            _particles.Add(new Particle
            {
                Pos = center,
                Vel = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed,
                Color = rng.Next(4) == 0 ? Color.White : color,
                Life = life,
                MaxLife = life,
                Size = 2 + (float)rng.NextDouble() * 2.5f,
            });
        }
        App.Sfx.Firework(rng);
    }

    public override void Draw()
    {
        G.Begin();
        foreach (var p in _particles)
        {
            float a = p.Life / p.MaxLife;
            G.FillCircle(p.Pos, p.Size * 2.2f, p.Color * (a * 0.25f));
            G.FillCircle(p.Pos, p.Size, p.Color * a);
        }

        float bob = MathF.Sin(Time * 2) * 5;
        G.Text(G.Large, "VICTORY!", new Vector2(W / 2f, 26 + bob), Theme.Accent, Align.Center);

        var board = _match.ComputerBoard;
        int pct = (int)MathF.Round(100f * board.Hits / Math.Max(1, board.ShotsFired));
        G.Text(G.Medium, $"You sank the entire enemy fleet in {_shots} shots!",
            new Vector2(W / 2f, 128), Theme.Text, Align.Center);
        G.Text(G.Small, $"Accuracy {pct}%  ·  Difficulty: {_match.Difficulty}",
            new Vector2(W / 2f, 166), Theme.TextDim, Align.Center);

        if (EnteringName) DrawNameEntry();
        else DrawTable();

        _again.Draw(G, Input);
        _menu.Draw(G, Input);
        G.End();
    }

    private void DrawNameEntry()
    {
        var panel = new Rectangle(W / 2 - 250, 210, 500, 160);
        G.FillRoundedRect(panel, 14, Theme.Panel);
        G.Text(G.Medium, "New high score! Enter your name:", new Vector2(W / 2f, 222), Theme.Accent, Align.Center);

        G.FillRoundedRect(_nameBox, 8, Theme.Background);
        G.DrawRect(Gfx.Inflate(_nameBox, -2, -2), Theme.Accent * 0.6f, 2);
        var textPos = new Vector2(_nameBox.X + 14, _nameBox.Y + 10);
        G.Text(G.Medium, _name, textPos, Theme.Text, shadow: false);
        if ((int)(Time * 2) % 2 == 0)
        {
            float cursorX = textPos.X + G.Measure(G.Medium, _name).X + 2;
            G.FillRect(new Rectangle((int)cursorX, _nameBox.Y + 11, 2, _nameBox.Height - 22), Theme.Text);
        }
        _save.Draw(G, Input);

        G.Text(G.Small, "Type your name and press Enter", new Vector2(W / 2f, 328), Theme.TextDim, Align.Center, shadow: false);
    }

    private void DrawTable()
    {
        string caption = _saved
            ? (_rank >= 0 ? $"You're number {_rank + 1} on the list!" : "Saved.")
            : "Not in the top 10 this time. Try fewer shots!";
        G.Text(G.Small, caption, new Vector2(W / 2f, 208), _saved ? Theme.Accent : Theme.TextDim, Align.Center);
        HighScoreView.Draw(G, App.HighScores, new Rectangle(W / 2 - 300, 240, 600, HighScoreView.PanelHeight), _rank, Time);
    }
}
