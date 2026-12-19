namespace Battleship.Core;

public sealed class Ship
{
    private readonly HashSet<Coord> _hits = [];

    public Ship(ShipType type, Coord start, Orientation orientation)
    {
        Type = type;
        Start = start;
        Orientation = orientation;
        Cells = CellsFor(type.Length, start, orientation);
    }

    public ShipType Type { get; }
    public Coord Start { get; }
    public Orientation Orientation { get; }
    public IReadOnlyList<Coord> Cells { get; }
    public bool IsSunk => _hits.Count == Cells.Count;

    public bool Occupies(Coord c) => Cells.Contains(c);
    public bool IsHitAt(Coord c) => _hits.Contains(c);

    internal void RegisterHit(Coord c) => _hits.Add(c);

    public static Coord[] CellsFor(int length, Coord start, Orientation orientation)
    {
        var cells = new Coord[length];
        for (int i = 0; i < length; i++)
            cells[i] = orientation == Orientation.Horizontal ? start.Offset(i, 0) : start.Offset(0, i);
        return cells;
    }
}
