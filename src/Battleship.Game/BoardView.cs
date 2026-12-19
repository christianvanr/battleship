using Microsoft.Xna.Framework;
using Battleship.Core;

namespace Battleship.Game;

/// <summary>Screen layout, hit-testing and drawing of one 10x10 board.</summary>
public sealed class BoardView(Point origin, int cell)
{
    public Point Origin { get; } = origin;
    public int Cell { get; } = cell;

    public Rectangle Bounds => new(Origin.X, Origin.Y, Cell * Board.Size, Cell * Board.Size);

    public Rectangle CellRect(Coord c) => new(Origin.X + c.X * Cell, Origin.Y + c.Y * Cell, Cell, Cell);

    public Vector2 CellCenter(Coord c) => CellRect(c).Center.ToVector2();

    public Coord? HitTest(Point p) =>
        Bounds.Contains(p) ? new Coord((p.X - Origin.X) / Cell, (p.Y - Origin.Y) / Cell) : null;

    /// <summary>Water, ships, shot markers and grid. Sunk ships are always shown.</summary>
    public void Draw(Gfx g, Board board, bool showShips, float time)
    {
        g.FillRect(Gfx.Inflate(Bounds, 6, 6), Theme.Panel);
        DrawWater(g, time);
        foreach (var ship in board.Ships)
        {
            if (ship.IsSunk) DrawShip(g, ship.Type.Length, ship.Start, ship.Orientation, Theme.SunkBody, Theme.SunkDeck);
            else if (showShips) DrawShip(g, ship.Type.Length, ship.Start, ship.Orientation, Theme.ShipBody, Theme.ShipDeck);
        }
        DrawShots(g, board, time);
        DrawGrid(g);
    }

    public void DrawWater(Gfx g, float time)
    {
        foreach (var c in Board.AllCoords())
            g.FillRect(CellRect(c), Theme.Water(c.X, c.Y, time));
    }

    public void DrawGrid(Gfx g)
    {
        for (int i = 0; i <= Board.Size; i++)
        {
            g.FillRect(new Rectangle(Origin.X + i * Cell, Origin.Y, 1, Cell * Board.Size), Theme.Grid);
            g.FillRect(new Rectangle(Origin.X, Origin.Y + i * Cell, Cell * Board.Size, 1), Theme.Grid);
        }
        g.DrawRect(Bounds, Color.White * 0.35f, 2);

        for (int i = 0; i < Board.Size; i++)
        {
            g.Text(g.Small, ((char)('A' + i)).ToString(),
                new Vector2(Origin.X + i * Cell + Cell / 2f, Origin.Y - 28), Theme.TextDim, Align.Center, shadow: false);
            g.Text(g.Small, (i + 1).ToString(),
                new Vector2(Origin.X - 12, Origin.Y + i * Cell + Cell / 2f - 10), Theme.TextDim, Align.Right, shadow: false);
        }
    }

    public void DrawShip(Gfx g, int length, Coord start, Orientation o, Color body, Color deck)
    {
        var first = CellRect(start);
        int inset = Math.Max(4, Cell / 8);
        var rect = o == Orientation.Horizontal
            ? new Rectangle(first.X + inset, first.Y + inset, length * Cell - 2 * inset, Cell - 2 * inset)
            : new Rectangle(first.X + inset, first.Y + inset, Cell - 2 * inset, length * Cell - 2 * inset);

        g.FillRoundedRect(new Rectangle(rect.X + 2, rect.Y + 3, rect.Width, rect.Height), rect.Width / 2, Color.Black * 0.3f);
        g.FillRoundedRect(rect, Math.Min(rect.Width, rect.Height) / 2, body);
        var deckRect = Gfx.Inflate(rect, -inset, -inset);
        g.FillRoundedRect(deckRect, Math.Min(deckRect.Width, deckRect.Height) / 2, deck);

        // Turrets on every cell except the bow.
        for (int i = 0; i < length - 1; i++)
        {
            var c = o == Orientation.Horizontal ? start.Offset(i, 0) : start.Offset(0, i);
            var center = CellCenter(c);
            g.FillCircle(center, Cell * 0.15f, body);
            g.FillCircle(center, Cell * 0.07f, deck);
        }
    }

    public void DrawShots(Gfx g, Board board, float time)
    {
        foreach (var c in Board.AllCoords())
        {
            var center = CellCenter(c);
            switch (board.StateAt(c))
            {
                case CellState.Miss:
                    g.DrawRing(center, Cell * 0.22f, Color.White * 0.35f);
                    g.FillCircle(center, Cell * 0.11f, Color.White * 0.85f);
                    break;
                case CellState.Hit:
                    bool sunk = board.ShipAt(c)?.IsSunk == true;
                    float flicker = sunk ? 0.6f : 0.75f + 0.25f * MathF.Sin(time * 11 + c.X * 3 + c.Y * 5);
                    g.FillCircle(center, Cell * 0.3f, Theme.Hit * (sunk ? 0.7f : 0.95f));
                    g.FillCircle(center, Cell * 0.16f * flicker, Theme.Accent * flicker);
                    break;
            }
        }
    }

    /// <summary>Row of small blocks per ship; sunk ships shown in red.</summary>
    public void DrawFleetStatus(Gfx g, Board board, Vector2 pos)
    {
        float x = pos.X;
        foreach (var type in Fleet.Standard)
        {
            bool sunk = board.Ships.FirstOrDefault(s => s.Type == type)?.IsSunk == true;
            for (int i = 0; i < type.Length; i++)
            {
                g.FillRect(new Rectangle((int)x, (int)pos.Y, 12, 12), sunk ? Theme.Hit : Theme.ShipBody);
                x += 14;
            }
            x += 12;
        }
    }
}
