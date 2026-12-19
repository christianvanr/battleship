using Battleship.Core;
using Battleship.Core.AI;

namespace Battleship.Core.Tests;

public class AiTests
{
    /// <summary>Lets the AI play until the fleet is sunk; returns the number of shots.</summary>
    private static int PlayOut(Difficulty difficulty, int seed)
    {
        var rng = new Random(seed);
        var board = new Board();
        RandomPlacer.PlaceFleet(board, rng);
        var ai = AiFactory.Create(difficulty, rng);
        var shot = new HashSet<Coord>();

        while (!board.AllSunk)
        {
            var target = ai.ChooseShot();
            Assert.True(Board.InBounds(target));
            Assert.True(shot.Add(target), $"{difficulty} fired twice at {target}");
            ai.Report(target, board.Fire(target));
            Assert.True(shot.Count <= 100);
        }
        return shot.Count;
    }

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void Ai_NeverRepeatsShotAndAlwaysFinishes(Difficulty difficulty)
    {
        for (int seed = 0; seed < 50; seed++)
            PlayOut(difficulty, seed);
    }

    [Fact]
    public void HarderDifficultiesNeedFewerShotsOnAverage()
    {
        const int games = 150;
        double Avg(Difficulty d) => Enumerable.Range(0, games).Average(s => PlayOut(d, 1000 + s));

        double easy = Avg(Difficulty.Easy), normal = Avg(Difficulty.Normal), hard = Avg(Difficulty.Hard);
        Assert.True(easy > normal, $"easy {easy:F1} <= normal {normal:F1}");
        Assert.True(normal > hard, $"normal {normal:F1} <= hard {hard:F1}");
    }

    [Fact]
    public void Match_AlternatesTurnsAndDetectsWinner()
    {
        var rng = new Random(7);
        var human = new Board();
        RandomPlacer.PlaceFleet(human, rng);
        var match = new Match(human, Difficulty.Normal, rng);

        var targets = match.ComputerBoard.Ships.SelectMany(s => s.Cells).ToList();
        foreach (var t in targets)
        {
            Assert.Equal(Player.Human, match.Turn);
            match.HumanFire(t);
            if (match.IsOver) break;
            Assert.Equal(Player.Computer, match.Turn);
            match.ComputerFire();
            if (match.IsOver) break;
        }
        // Human hits every turn; the computer needs at least 17 shots too but shoots second.
        Assert.Equal(Player.Human, match.Winner);
    }
}
