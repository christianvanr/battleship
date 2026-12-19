using Battleship.Core;

namespace Battleship.Core.Tests;

public class BoardTests
{
    private static readonly ShipType Cruiser = Fleet.Standard.First(t => t.Name == "Cruiser");

    [Theory]
    [InlineData(7, 0, Orientation.Horizontal, true)]
    [InlineData(8, 0, Orientation.Horizontal, false)]
    [InlineData(0, 7, Orientation.Vertical, true)]
    [InlineData(0, 8, Orientation.Vertical, false)]
    [InlineData(-1, 0, Orientation.Horizontal, false)]
    public void CanPlace_RespectsEdges(int x, int y, Orientation o, bool expected) =>
        Assert.Equal(expected, new Board().CanPlace(Cruiser, new Coord(x, y), o));

    [Fact]
    public void CanPlace_RejectsOverlap()
    {
        var board = new Board();
        board.Place(Cruiser, new Coord(2, 2), Orientation.Horizontal);
        Assert.False(board.CanPlace(Cruiser, new Coord(3, 0), Orientation.Vertical));
        Assert.True(board.CanPlace(Cruiser, new Coord(5, 0), Orientation.Vertical));
    }

    [Fact]
    public void Fire_ReportsMissHitSunkAndAlreadyShot()
    {
        var board = new Board();
        var ship = board.Place(new ShipType("Boat", 2), new Coord(0, 0), Orientation.Horizontal);

        Assert.Equal(ShotOutcome.Miss, board.Fire(new Coord(5, 5)).Outcome);
        Assert.Equal(ShotOutcome.AlreadyShot, board.Fire(new Coord(5, 5)).Outcome);

        var hit = board.Fire(new Coord(0, 0));
        Assert.Equal(ShotOutcome.Hit, hit.Outcome);
        Assert.Same(ship, hit.Ship);
        Assert.False(board.AllSunk);

        Assert.Equal(ShotOutcome.Sunk, board.Fire(new Coord(1, 0)).Outcome);
        Assert.True(ship.IsSunk);
        Assert.True(board.AllSunk);
        Assert.Equal(3, board.ShotsFired);
        Assert.Equal(2, board.Hits);
    }

    [Fact]
    public void RemoveAt_ReturnsAndRemovesShip()
    {
        var board = new Board();
        board.Place(Cruiser, new Coord(2, 2), Orientation.Vertical);
        Assert.NotNull(board.RemoveAt(new Coord(2, 4)));
        Assert.Empty(board.Ships);
        Assert.Null(board.RemoveAt(new Coord(2, 4)));
    }

    [Fact]
    public void RandomPlacer_AlwaysPlacesValidFullFleet()
    {
        var rng = new Random(1);
        for (int i = 0; i < 1000; i++)
        {
            var board = new Board();
            RandomPlacer.PlaceFleet(board, rng);
            Assert.True(board.HasFullFleet(Fleet.Standard));
            var cells = board.Ships.SelectMany(s => s.Cells).ToList();
            Assert.Equal(17, cells.Count);
            Assert.Equal(17, cells.Distinct().Count());
            Assert.All(cells, c => Assert.True(Board.InBounds(c)));
        }
    }
}
