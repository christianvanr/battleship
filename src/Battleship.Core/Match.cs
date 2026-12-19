using Battleship.Core.AI;

namespace Battleship.Core;

public enum Player { Human, Computer }

/// <summary>One game of player vs computer. (Named Match to avoid clashing with MonoGame's Game.)</summary>
public sealed class Match
{
    public Match(Board humanBoard, Difficulty difficulty, Random rng)
    {
        HumanBoard = humanBoard;
        Difficulty = difficulty;
        ComputerBoard = new Board();
        RandomPlacer.PlaceFleet(ComputerBoard, rng);
        Ai = AiFactory.Create(difficulty, rng);
    }

    public Board HumanBoard { get; }
    public Board ComputerBoard { get; }
    public Difficulty Difficulty { get; }
    public IComputerPlayer Ai { get; }
    public Player Turn { get; private set; } = Player.Human;
    public Player? Winner { get; private set; }
    public bool IsOver => Winner != null;

    public ShotResult HumanFire(Coord c)
    {
        if (IsOver || Turn != Player.Human) throw new InvalidOperationException("Not your turn.");
        var result = ComputerBoard.Fire(c);
        if (result.Outcome == ShotOutcome.AlreadyShot) return result;
        if (ComputerBoard.AllSunk) Winner = Player.Human;
        else Turn = Player.Computer;
        return result;
    }

    public (Coord Target, ShotResult Result) ComputerFire()
    {
        if (IsOver || Turn != Player.Computer) throw new InvalidOperationException("Not the computer's turn.");
        var target = Ai.ChooseShot();
        var result = HumanBoard.Fire(target);
        Ai.Report(target, result);
        if (HumanBoard.AllSunk) Winner = Player.Computer;
        else Turn = Player.Human;
        return (target, result);
    }
}
