using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Battleship.Core;

namespace Battleship.Game.Scenes;

/// <summary>The battle: player clicks the enemy board, then the computer fires back after a short pause.</summary>
public sealed class BattleScene : Scene
{
    private const float ComputerDelay = 0.75f;
    private const float GameOverDelay = 1.3f;
    private const float EffectDuration = 0.6f;

    private sealed record Effect(Vector2 Position, float Start, bool Hit);

    private readonly Match _match;
    private readonly BoardView _ownView = new(new Point(70, 140), 40);
    private readonly BoardView _enemyView = new(new Point(630, 140), 40);
    private readonly List<Effect> _effects = [];
    private readonly Button _again = new(new Rectangle(BattleshipGame.Width / 2 - 210, 400, 200, 52), "Play again", Theme.Accent);
    private readonly Button _menu = new(new Rectangle(BattleshipGame.Width / 2 + 10, 400, 200, 52), "Menu");

    private float _computerTimer;
    private float _gameOverTimer;
    private float _shake;
    private Coord? _lastComputerShot;
    private string _playerMessage = "Click the enemy board to fire.";
    private string _computerMessage = "";

    public BattleScene(BattleshipGame app, Match match) : base(app) => _match = match;

    private bool ShowGameOver => _match.IsOver && _gameOverTimer >= GameOverDelay;

    public override void Update(float dt)
    {
        _shake = MathF.Max(0, _shake - dt * 30);
        _effects.RemoveAll(e => Time - e.Start > EffectDuration);

        if (Input.KeyPressed(Keys.Escape)) { App.SwitchTo(new MenuScene(App)); return; }

        if (_match.IsOver)
        {
            _gameOverTimer += dt;
            if (!ShowGameOver) return;
            if (_match.Winner == Player.Human) { App.SwitchTo(new VictoryScene(App, _match)); return; }
            if (_again.Clicked(Input)) App.SwitchTo(new PlacementScene(App, _match.Difficulty));
            if (_menu.Clicked(Input)) App.SwitchTo(new MenuScene(App));
            return;
        }

        if (_match.Turn == Player.Human)
        {
            if (Input.LeftClicked && _enemyView.HitTest(Input.MousePos) is { } target
                && _match.ComputerBoard.StateAt(target) == CellState.Unknown)
            {
                var result = _match.HumanFire(target);
                ShowShot(_enemyView, target, result);
                _playerMessage = result.Outcome switch
                {
                    ShotOutcome.Sunk => $"You sank the {result.Ship!.Type.Name}!",
                    ShotOutcome.Hit => $"Hit! ({target})",
                    _ => $"Miss. ({target})",
                };
                _computerTimer = ComputerDelay;
            }
        }
        else
        {
            _computerTimer -= dt;
            if (_computerTimer <= 0)
            {
                var (target, result) = _match.ComputerFire();
                _lastComputerShot = target;
                ShowShot(_ownView, target, result);
                _computerMessage = result.Outcome switch
                {
                    ShotOutcome.Sunk => $"The computer sank your {result.Ship!.Type.Name}!",
                    ShotOutcome.Hit => $"Computer fires at {target}: hit!",
                    _ => $"Computer fires at {target}: miss.",
                };
            }
        }
    }

    private void ShowShot(BoardView view, Coord target, ShotResult result)
    {
        _effects.Add(new Effect(view.CellCenter(target), Time, result.IsHit));
        if (result.IsHit)
        {
            App.Sfx.Boom();
            if (result.Outcome == ShotOutcome.Sunk) App.Sfx.Sink();
            _shake = result.Outcome == ShotOutcome.Sunk ? 12 : 6;
        }
        else
        {
            App.Sfx.Splash();
        }
    }

    public override void Draw()
    {
        var offset = _shake > 0
            ? new Vector2((float)(App.Rng.NextDouble() * 2 - 1), (float)(App.Rng.NextDouble() * 2 - 1)) * _shake
            : Vector2.Zero;
        G.Begin(Matrix.CreateTranslation(offset.X, offset.Y, 0));

        G.Text(G.Medium, $"BATTLESHIP  —  {_match.Difficulty}", new Vector2(BattleshipGame.Width / 2f, 18), Theme.Text, Align.Center);
        G.Text(G.Medium, "Your fleet", new Vector2(_ownView.Origin.X, 70), Theme.Text);
        G.Text(G.Medium, "Enemy fleet", new Vector2(_enemyView.Origin.X, 70), Theme.Text);
        var fired = _match.ComputerBoard;
        G.Text(G.Small, $"Shots: {fired.ShotsFired}   Hits: {fired.Hits}", new Vector2(_enemyView.Bounds.Right, 76), Theme.Accent, Align.Right);

        bool playerTurn = !_match.IsOver && _match.Turn == Player.Human;
        string turn = _match.IsOver ? "" : playerTurn ? "Your turn" : "Computer's turn";
        G.Text(G.Small, turn, new Vector2(BattleshipGame.Width / 2f, 76), playerTurn ? Theme.Accent : Theme.TextDim, Align.Center);

        // Highlight the board that is being shot at.
        var active = playerTurn ? _enemyView : _ownView;
        if (!_match.IsOver)
        {
            float pulse = 0.45f + 0.25f * MathF.Sin(Time * 4);
            G.FillRect(Gfx.Inflate(active.Bounds, 10, 10), (playerTurn ? Theme.Accent : Theme.Hit) * pulse);
        }

        _ownView.Draw(G, _match.HumanBoard, showShips: true, Time);
        bool reveal = _match.Winner == Player.Computer;
        _enemyView.Draw(G, _match.ComputerBoard, showShips: reveal, Time);

        if (_lastComputerShot is { } last)
            G.DrawRect(_ownView.CellRect(last), Theme.Accent, 2);

        if (playerTurn && _enemyView.HitTest(Input.MousePos) is { } hover
            && _match.ComputerBoard.StateAt(hover) == CellState.Unknown)
        {
            var r = _enemyView.CellRect(hover);
            G.FillRect(r, Theme.Accent * 0.25f);
            G.DrawRing(r.Center.ToVector2(), _enemyView.Cell * 0.35f, Theme.Accent);
            G.FillRect(new Rectangle(r.Center.X - 1, r.Y + 4, 2, r.Height - 8), Theme.Accent * 0.8f);
            G.FillRect(new Rectangle(r.X + 4, r.Center.Y - 1, r.Width - 8, 2), Theme.Accent * 0.8f);
        }

        DrawEffects();

        _ownView.DrawFleetStatus(G, _match.HumanBoard, new Vector2(_ownView.Origin.X, 556));
        _enemyView.DrawFleetStatus(G, _match.ComputerBoard, new Vector2(_enemyView.Origin.X, 556));

        G.Text(G.Small, _playerMessage, new Vector2(BattleshipGame.Width / 2f, 588), Theme.Text, Align.Center);
        G.Text(G.Small, _computerMessage, new Vector2(BattleshipGame.Width / 2f, 614), Theme.TextDim, Align.Center);
        G.End();

        if (ShowGameOver) DrawGameOver();
    }

    private void DrawEffects()
    {
        foreach (var e in _effects)
        {
            float p = (Time - e.Start) / EffectDuration;
            float fade = 1 - p;
            if (e.Hit)
            {
                G.FillCircle(e.Position, 10 + 22 * p, Theme.Accent * (fade * 0.6f));
                G.DrawRing(e.Position, 12 + 38 * p, Theme.Hit * fade);
            }
            else
            {
                G.DrawRing(e.Position, 6 + 26 * p, Color.White * (fade * 0.8f));
                G.DrawRing(e.Position, 4 + 14 * p, Color.White * (fade * 0.5f));
            }
        }
    }

    private void DrawGameOver()
    {
        G.Begin();
        G.FillRect(new Rectangle(0, 0, BattleshipGame.Width, BattleshipGame.Height), Color.Black * 0.6f);
        var panel = new Rectangle(BattleshipGame.Width / 2 - 270, 170, 540, 310);
        G.FillRoundedRect(panel, 16, Theme.Panel);

        bool won = _match.Winner == Player.Human;
        G.Text(G.Large, won ? "Victory!" : "Defeat...", new Vector2(panel.Center.X, panel.Y + 24),
            won ? Theme.Accent : Theme.Hit, Align.Center);

        var mine = _match.ComputerBoard;
        int pct = mine.ShotsFired == 0 ? 0 : (int)MathF.Round(100f * mine.Hits / mine.ShotsFired);
        G.Text(G.Small, $"Your shots: {mine.ShotsFired}   Hits: {mine.Hits} ({pct}%)",
            new Vector2(panel.Center.X, panel.Y + 130), Theme.Text, Align.Center);
        G.Text(G.Small, $"Computer shots: {_match.HumanBoard.ShotsFired}",
            new Vector2(panel.Center.X, panel.Y + 158), Theme.TextDim, Align.Center);
        if (!won)
            G.Text(G.Small, "The enemy ships are now revealed.",
                new Vector2(panel.Center.X, panel.Y + 186), Theme.TextDim, Align.Center);

        _again.Draw(G, Input);
        _menu.Draw(G, Input);
        G.End();
    }
}
