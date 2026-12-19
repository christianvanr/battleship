namespace Battleship.Core;

public sealed class Board
{
    public const int Size = 10;

    private readonly List<Ship> _ships = [];
    private readonly CellState[,] _shots = new CellState[Size, Size];

    public IReadOnlyList<Ship> Ships => _ships;
    public int ShotsFired { get; private set; }
    public int Hits { get; private set; }

    public static bool InBounds(Coord c) => c.X >= 0 && c.Y >= 0 && c.X < Size && c.Y < Size;

    public static IEnumerable<Coord> AllCoords()
    {
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                yield return new Coord(x, y);
    }

    public Ship? ShipAt(Coord c) => _ships.FirstOrDefault(s => s.Occupies(c));

    public CellState StateAt(Coord c) => _shots[c.X, c.Y];

    public bool CanPlace(ShipType type, Coord start, Orientation orientation)
    {
        foreach (var c in Ship.CellsFor(type.Length, start, orientation))
            if (!InBounds(c) || ShipAt(c) != null)
                return false;
        return true;
    }

    public Ship Place(ShipType type, Coord start, Orientation orientation)
    {
        if (!CanPlace(type, start, orientation))
            throw new InvalidOperationException($"{type.Name} does not fit at {start}.");
        var ship = new Ship(type, start, orientation);
        _ships.Add(ship);
        return ship;
    }

    /// <summary>Removes the ship covering <paramref name="c"/> and returns it (or null).</summary>
    public Ship? RemoveAt(Coord c)
    {
        var ship = ShipAt(c);
        if (ship != null) _ships.Remove(ship);
        return ship;
    }

    public void ClearShips() => _ships.Clear();

    public bool HasFullFleet(IReadOnlyList<ShipType> fleet) =>
        fleet.All(t => _ships.Any(s => s.Type == t));

    public ShotResult Fire(Coord c)
    {
        if (!InBounds(c)) throw new ArgumentOutOfRangeException(nameof(c));
        if (_shots[c.X, c.Y] != CellState.Unknown) return new ShotResult(ShotOutcome.AlreadyShot);

        ShotsFired++;
        var ship = ShipAt(c);
        if (ship == null)
        {
            _shots[c.X, c.Y] = CellState.Miss;
            return new ShotResult(ShotOutcome.Miss);
        }

        _shots[c.X, c.Y] = CellState.Hit;
        Hits++;
        ship.RegisterHit(c);
        return new ShotResult(ship.IsSunk ? ShotOutcome.Sunk : ShotOutcome.Hit, ship);
    }

    public bool AllSunk => _ships.Count > 0 && _ships.All(s => s.IsSunk);
}
