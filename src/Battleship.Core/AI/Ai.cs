namespace Battleship.Core.AI;

public interface IComputerPlayer
{
    Coord ChooseShot();
    void Report(Coord target, ShotResult result);
}

public static class AiFactory
{
    public static IComputerPlayer Create(Difficulty difficulty, Random rng) => difficulty switch
    {
        Difficulty.Easy => new EasyAi(rng),
        Difficulty.Normal => new NormalAi(rng),
        Difficulty.Hard => new HardAi(rng),
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty)),
    };
}

/// <summary>
/// What the computer knows about the opponent's board. Like the human (who sees sunk enemy
/// ships drawn on screen), the AI learns the exact cells of a ship once it is sunk.
/// </summary>
public abstract class AiBase : IComputerPlayer
{
    protected enum Knowledge { Unknown, Miss, OpenHit, Sunk }

    protected readonly Random Rng;
    protected readonly Knowledge[,] Known = new Knowledge[Board.Size, Board.Size];
    protected readonly List<int> RemainingLengths;

    protected AiBase(Random rng, IReadOnlyList<ShipType>? fleet = null)
    {
        Rng = rng;
        RemainingLengths = (fleet ?? Fleet.Standard).Select(t => t.Length).ToList();
    }

    public abstract Coord ChooseShot();

    public virtual void Report(Coord target, ShotResult result)
    {
        switch (result.Outcome)
        {
            case ShotOutcome.Miss:
                Known[target.X, target.Y] = Knowledge.Miss;
                break;
            case ShotOutcome.Hit:
                Known[target.X, target.Y] = Knowledge.OpenHit;
                break;
            case ShotOutcome.Sunk:
                foreach (var c in result.Ship!.Cells)
                    Known[c.X, c.Y] = Knowledge.Sunk;
                RemainingLengths.Remove(result.Ship.Type.Length);
                break;
        }
    }

    protected Knowledge At(Coord c) => Known[c.X, c.Y];

    protected bool IsUnknown(Coord c) => Board.InBounds(c) && At(c) == Knowledge.Unknown;

    protected IEnumerable<Coord> UnknownCells() => Board.AllCoords().Where(c => At(c) == Knowledge.Unknown);

    protected IEnumerable<Coord> OpenHits() => Board.AllCoords().Where(c => At(c) == Knowledge.OpenHit);

    protected T Pick<T>(IReadOnlyList<T> items) => items[Rng.Next(items.Count)];

    protected static readonly (int dx, int dy)[] Directions = [(1, 0), (-1, 0), (0, 1), (0, -1)];
}

/// <summary>Shoots a random cell it hasn't shot yet.</summary>
public sealed class EasyAi(Random rng) : AiBase(rng)
{
    public override Coord ChooseShot() => Pick(UnknownCells().ToList());
}

/// <summary>Hunt/target: checkerboard search, then works around and along hits.</summary>
public sealed class NormalAi(Random rng) : AiBase(rng)
{
    public override Coord ChooseShot()
    {
        var hits = OpenHits().ToList();
        if (hits.Count > 0)
        {
            var line = LineCandidates(hits);
            if (line.Count > 0) return Pick(line);

            var around = hits.SelectMany(h => Directions.Select(d => h.Offset(d.dx, d.dy)))
                             .Where(IsUnknown).Distinct().ToList();
            if (around.Count > 0) return Pick(around);
        }

        var unknown = UnknownCells().ToList();
        var parity = unknown.Where(c => (c.X + c.Y) % 2 == 0).ToList();
        return Pick(parity.Count > 0 ? parity : unknown);
    }

    /// <summary>Unknown cells at both ends of every run of 2+ adjacent open hits.</summary>
    private List<Coord> LineCandidates(List<Coord> hits)
    {
        var result = new HashSet<Coord>();
        foreach (var h in hits)
        {
            foreach (var (dx, dy) in new[] { (1, 0), (0, 1) })
            {
                var next = h.Offset(dx, dy);
                if (!Board.InBounds(next) || At(next) != Knowledge.OpenHit) continue;

                var end = next;
                while (Board.InBounds(end) && At(end) == Knowledge.OpenHit) end = end.Offset(dx, dy);
                var start = h;
                while (Board.InBounds(start) && At(start) == Knowledge.OpenHit) start = start.Offset(-dx, -dy);

                if (IsUnknown(end)) result.Add(end);
                if (IsUnknown(start)) result.Add(start);
            }
        }
        return result.ToList();
    }
}

/// <summary>
/// Probability density: counts every way the remaining ships can still lie on the board
/// and shoots the cell covered by the most placements. Placements through open hits weigh heavily.
/// </summary>
public sealed class HardAi(Random rng) : AiBase(rng)
{
    public override Coord ChooseShot()
    {
        var density = new double[Board.Size, Board.Size];
        bool targeting = OpenHits().Any();

        foreach (int length in RemainingLengths)
        {
            foreach (var orientation in new[] { Orientation.Horizontal, Orientation.Vertical })
            {
                foreach (var start in Board.AllCoords())
                {
                    var cells = Ship.CellsFor(length, start, orientation);
                    if (!cells.All(c => Board.InBounds(c) && At(c) is Knowledge.Unknown or Knowledge.OpenHit))
                        continue;

                    int hitsCovered = cells.Count(c => At(c) == Knowledge.OpenHit);
                    if (targeting && hitsCovered == 0) continue;
                    double weight = targeting ? Math.Pow(20, hitsCovered) : 1;

                    foreach (var c in cells)
                        if (At(c) == Knowledge.Unknown)
                            density[c.X, c.Y] += weight;
                }
            }
        }

        double best = 0;
        var bestCells = new List<Coord>();
        foreach (var c in UnknownCells())
        {
            double d = density[c.X, c.Y];
            if (d > best) { best = d; bestCells.Clear(); bestCells.Add(c); }
            else if (d == best && d > 0) bestCells.Add(c);
        }

        return bestCells.Count > 0 ? Pick(bestCells) : Pick(UnknownCells().ToList());
    }
}
