namespace Battleship.Core;

public static class RandomPlacer
{
    /// <summary>Clears the board and places every ship of <paramref name="fleet"/> at a random valid spot.</summary>
    public static void PlaceFleet(Board board, Random rng, IReadOnlyList<ShipType>? fleet = null)
    {
        fleet ??= Fleet.Standard;
        board.ClearShips();
        // Largest first; with a 10x10 board and no adjacency rule this always succeeds.
        foreach (var type in fleet.OrderByDescending(t => t.Length))
        {
            while (true)
            {
                var o = rng.Next(2) == 0 ? Orientation.Horizontal : Orientation.Vertical;
                var c = new Coord(rng.Next(Board.Size), rng.Next(Board.Size));
                if (board.CanPlace(type, c, o))
                {
                    board.Place(type, c, o);
                    break;
                }
            }
        }
    }
}
