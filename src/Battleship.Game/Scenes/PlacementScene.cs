using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Battleship.Core;

namespace Battleship.Game.Scenes;

/// <summary>The player places their fleet: by hand (click, rotate) or at random.</summary>
public sealed class PlacementScene : Scene
{
    private const int PanelX = 620, PanelWidth = 420, RowY = 150, RowHeight = 48;

    private readonly Difficulty _difficulty;
    private readonly Board _board = new();
    private readonly BoardView _view = new(new Point(110, 150), 42);
    private readonly Button _random = new(new Rectangle(PanelX, 512, 205, 48), "Random");
    private readonly Button _clear = new(new Rectangle(PanelX + 215, 512, 205, 48), "Clear");
    private readonly Button _start = new(new Rectangle(PanelX, 572, PanelWidth, 52), "Start!", Theme.Accent);

    private ShipType? _selected;
    private Orientation _orientation = Orientation.Horizontal;

    public PlacementScene(BattleshipGame app, Difficulty difficulty) : base(app)
    {
        _difficulty = difficulty;
        _selected = NextUnplaced();
    }

    private ShipType? NextUnplaced() => Fleet.Standard.FirstOrDefault(t => _board.Ships.All(s => s.Type != t));

    private static Rectangle RowRect(int i) => new(PanelX, RowY + i * RowHeight, PanelWidth, RowHeight - 6);

    private void PickUp(Ship ship)
    {
        _board.RemoveAt(ship.Start);
        _selected = ship.Type;
        _orientation = ship.Orientation;
    }

    public override void Update(float dt)
    {
        if (Input.KeyPressed(Keys.Escape)) { App.SwitchTo(new MenuScene(App)); return; }

        if (Input.RightClicked || Input.KeyPressed(Keys.R))
            _orientation = _orientation == Orientation.Horizontal ? Orientation.Vertical : Orientation.Horizontal;

        if (Input.LeftClicked)
        {
            for (int i = 0; i < Fleet.Standard.Count; i++)
            {
                if (!RowRect(i).Contains(Input.MousePos)) continue;
                var type = Fleet.Standard[i];
                var placed = _board.Ships.FirstOrDefault(s => s.Type == type);
                if (placed != null) PickUp(placed);
                else _selected = type;
            }

            if (_view.HitTest(Input.MousePos) is { } cell)
            {
                if (_selected != null && _board.CanPlace(_selected, cell, _orientation))
                {
                    _board.Place(_selected, cell, _orientation);
                    _selected = NextUnplaced();
                }
                else if (_board.ShipAt(cell) is { } ship)
                {
                    PickUp(ship);
                }
            }
        }

        if (_random.Clicked(Input))
        {
            RandomPlacer.PlaceFleet(_board, App.Rng);
            _selected = null;
        }
        if (_clear.Clicked(Input))
        {
            _board.ClearShips();
            _selected = NextUnplaced();
        }

        _start.Enabled = _board.HasFullFleet(Fleet.Standard);
        if (_start.Clicked(Input) || (_start.Enabled && Input.KeyPressed(Keys.Enter)))
            App.SwitchTo(new BattleScene(App, new Match(_board, _difficulty, App.Rng)));
    }

    public override void Draw()
    {
        G.Begin();
        G.Text(G.Medium, $"Place your fleet  —  {_difficulty}", new Vector2(110, 40), Theme.Text);
        G.Text(G.Small, "Esc: back to menu", new Vector2(110, 76), Theme.TextDim, shadow: false);

        _view.Draw(G, _board, showShips: true, Time);
        DrawPreview();
        DrawPanel();
        G.End();
    }

    private void DrawPreview()
    {
        if (_selected == null || _view.HitTest(Input.MousePos) is not { } cell) return;
        bool ok = _board.CanPlace(_selected, cell, _orientation);
        if (ok)
        {
            _view.DrawShip(G, _selected.Length, cell, _orientation, Theme.Good, new Color(50, 150, 90));
            return;
        }
        foreach (var c in Ship.CellsFor(_selected.Length, cell, _orientation).Where(Board.InBounds))
            G.FillRect(Gfx.Inflate(_view.CellRect(c), -2, -2), Theme.Hit * 0.55f);
    }

    private void DrawPanel()
    {
        G.Text(G.Medium, "Ships", new Vector2(PanelX, RowY - 44), Theme.Text);
        for (int i = 0; i < Fleet.Standard.Count; i++)
        {
            var type = Fleet.Standard[i];
            var row = RowRect(i);
            bool placed = _board.Ships.Any(s => s.Type == type);
            bool selected = _selected == type;
            bool hover = row.Contains(Input.MousePos);

            G.FillRoundedRect(row, 8, selected ? Theme.PanelLight : hover ? Color.Lerp(Theme.Panel, Theme.PanelLight, 0.5f) : Theme.Panel);
            if (selected) G.FillRect(new Rectangle(row.X, row.Y + 6, 4, row.Height - 12), Theme.Accent);

            G.Text(G.Small, type.Name, new Vector2(row.X + 16, row.Y + 10), placed ? Theme.TextDim : Theme.Text);
            for (int j = 0; j < type.Length; j++)
                G.FillRect(new Rectangle(row.X + 180 + j * 22, row.Y + 12, 18, 18), placed ? Theme.Good : Theme.ShipBody);
            G.Text(G.Small, placed ? "placed" : selected ? "placing..." : "", new Vector2(row.Right - 14, row.Y + 10),
                placed ? Theme.Good : Theme.Accent, Align.Right, shadow: false);
        }

        float y = RowY + Fleet.Standard.Count * RowHeight + 8;
        G.Text(G.Small, "Left click: place or pick up", new Vector2(PanelX, y), Theme.TextDim, shadow: false);
        G.Text(G.Small, "Right click or R: rotate", new Vector2(PanelX, y + 24), Theme.TextDim, shadow: false);
        G.Text(G.Small, $"Direction: {(_orientation == Orientation.Horizontal ? "horizontal" : "vertical")}",
            new Vector2(PanelX, y + 48), Theme.Accent, shadow: false);

        _random.Draw(G, Input);
        _clear.Draw(G, Input);
        _start.Draw(G, Input);
    }
}
