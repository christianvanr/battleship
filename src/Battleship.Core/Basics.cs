namespace Battleship.Core;

public readonly record struct Coord(int X, int Y)
{
    public Coord Offset(int dx, int dy) => new(X + dx, Y + dy);

    /// <summary>Notation such as "B7" (column letter, row number).</summary>
    public override string ToString() => $"{(char)('A' + X)}{Y + 1}";
}

public enum Orientation { Horizontal, Vertical }

public enum Difficulty { Easy, Normal, Hard }

public sealed record ShipType(string Name, int Length);

public static class Fleet
{
    public static readonly IReadOnlyList<ShipType> Standard =
    [
        new("Carrier", 5),
        new("Battleship", 4),
        new("Cruiser", 3),
        new("Submarine", 3),
        new("Destroyer", 2),
    ];
}

public enum ShotOutcome { Miss, Hit, Sunk, AlreadyShot }

public readonly record struct ShotResult(ShotOutcome Outcome, Ship? Ship = null)
{
    public bool IsHit => Outcome is ShotOutcome.Hit or ShotOutcome.Sunk;
}

public enum CellState { Unknown, Miss, Hit }
