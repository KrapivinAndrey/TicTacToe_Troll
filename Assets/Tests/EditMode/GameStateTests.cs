using NUnit.Framework;
using FiveInARow;
using System.Collections.Generic;
using System.Linq;

public sealed class GameStateTests
{
    [Test]
    public void EmptyBoardCanStart()
    {
        Assert.DoesNotThrow(() => new GameState());
    }

    private static Cell C(int x, int y) => new Cell(x, y);

    [Test]
    public void StartAndReachHaveInclusiveBoundaries()
    {
        var game = new GameState();
        Assert.False(game.TryMove(C(10, 0)).Accepted);
        Assert.AreEqual(0, game.Ply);
        Assert.True(game.TryMove(C(0, 0)).Accepted);
        Assert.AreEqual(Mark.O, game.Turn);
        Assert.IsNull(game.InvalidReason(C(10, 10)));
        Assert.IsNotNull(game.InvalidReason(C(11, 0)));
        Assert.IsNotNull(game.InvalidReason(C(10, 11)));
        Assert.IsNull(game.InvalidReason(C(-10, 0)));
        Assert.IsNotNull(game.InvalidReason(C(0, -1)));
        Assert.IsNotNull(game.InvalidReason(C(0, 0)));
    }

    [Test]
    public void AnyExistingMarkAnchorsReach()
    {
        var game = new GameState(new Dictionary<Cell, Mark> { [C(0, 0)] = Mark.X, [C(30, 0)] = Mark.O },
            Mark.X, 2, false, false);
        Assert.IsNull(game.InvalidReason(C(40, 10)));
        Assert.IsNotNull(game.InvalidReason(C(41, 0)));
    }

    [Test]
    public void FiveWinsBeforeFallUnlocks()
    {
        var board = Enumerable.Range(0, 4).ToDictionary(x => C(x, 0), _ => Mark.X);
        var game = new GameState(board, Mark.X, 8, false, false);
        var result = game.TryMove(C(4, 0));
        Assert.AreEqual(Outcome.XWins, result.Outcome);
        Assert.False(result.UnlockedFall);
        Assert.AreEqual(9, game.Ply);
    }

    [Test]
    public void NewFallAppliesImmediatelyAndStopsOnSupport()
    {
        var board = new Dictionary<Cell, Mark> { [C(0, 3)] = Mark.X, [C(1, 3)] = Mark.X,
            [C(2, 3)] = Mark.X, [C(2, 0)] = Mark.O };
        var game = new GameState(board, Mark.X, 4, false, false);
        var result = game.TryMove(C(3, 3));
        Assert.True(result.UnlockedFall);
        Assert.True(result.Fell);
        Assert.AreEqual(Mark.X, game.Board[C(0, 1)]);
        Assert.AreEqual(Mark.X, game.Board[C(3, 1)]);
        Assert.False(game.Board.ContainsKey(C(0, 3)));
    }

    [Test]
    public void NewBlastUsesSquarePlusTwoAndCanClearBoard()
    {
        var board = new Dictionary<Cell, Mark> { [C(0, 1)] = Mark.X, [C(1, 1)] = Mark.X,
            [C(0, 2)] = Mark.X, [C(3, 3)] = Mark.O, [C(4, 3)] = Mark.O };
        var game = new GameState(board, Mark.X, 5, false, false);
        var result = game.TryMove(C(1, 2));
        Assert.True(result.UnlockedBlast);
        Assert.True(result.Exploded);
        Assert.False(game.Board.ContainsKey(C(3, 3)));
        Assert.AreEqual(Mark.O, game.Board[C(4, 3)]);
        var empty = new GameState(new Dictionary<Cell, Mark> { [C(0, 1)] = Mark.X, [C(1, 1)] = Mark.X,
            [C(0, 2)] = Mark.X }, Mark.X, 3, false, false);
        empty.TryMove(C(1, 2));
        Assert.AreEqual(0, empty.Board.Count);
        Assert.AreEqual(Mark.O, empty.Turn);
        Assert.IsNull(empty.InvalidReason(C(0, 0)));
        Assert.IsNotNull(empty.InvalidReason(C(10, 0)));
    }

    [Test]
    public void OTriggersOnlyUnlockedEffectsAndTurnLimitDraws()
    {
        var board = new Dictionary<Cell, Mark> { [C(0, 3)] = Mark.O, [C(1, 3)] = Mark.O,
            [C(2, 3)] = Mark.O };
        var closed = new GameState(board, Mark.O, 3, false, false);
        closed.TryMove(C(3, 3));
        Assert.AreEqual(Mark.O, closed.Board[C(3, 3)]);
        var open = new GameState(board, Mark.O, 31, true, false);
        var result = open.TryMove(C(3, 3));
        Assert.True(result.Fell);
        Assert.AreEqual(Outcome.Draw, result.Outcome);
    }

    [Test]
    public void BothRulesUnlockEvenIfFallDestroysTheSquare()
    {
        var board = new Dictionary<Cell, Mark> { [C(0, 1)] = Mark.X, [C(1, 1)] = Mark.X,
            [C(2, 1)] = Mark.X, [C(2, 2)] = Mark.X, [C(3, 2)] = Mark.X };
        var game = new GameState(board, Mark.X, 5, false, false);
        var result = game.TryMove(C(3, 1));
        Assert.True(result.UnlockedFall);
        Assert.True(result.UnlockedBlast);
        Assert.True(result.Fell);
        Assert.False(result.Exploded);
        Assert.True(game.FallUnlocked && game.BlastUnlocked);
    }

    [Test]
    public void SimultaneousLinesAreDraw()
    {
        var board = new Dictionary<Cell, Mark>();
        for (int x = 0; x < 5; x++) board[C(x, 0)] = Mark.O;
        for (int x = 0; x < 4; x++) board[C(x, 2)] = Mark.X;
        var game = new GameState(board, Mark.X, 9, false, false);
        Assert.AreEqual(Outcome.Draw, game.TryMove(C(4, 2)).Outcome);
    }
}
