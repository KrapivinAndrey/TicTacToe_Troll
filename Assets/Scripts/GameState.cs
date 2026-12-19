using System;
using System.Collections.Generic;
using System.Linq;

namespace FiveInARow
{
    public enum Mark { X = 1, O = 2 }
    public enum Outcome { Playing, XWins, OWins, Draw }

    [Serializable]
    public sealed class GameRules
    {
        public int MoveReach = 10;
        public int ExplosionRadius = 2;
        public int TurnLimit = 32;
        public int StartHalfWidth = 2;
        public int StartMaxHeight = 2;
    }

    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X, Y;
        public Cell(int x, int y) { X = x; Y = y; }
        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => unchecked(X * 397 ^ Y);
        public override string ToString() => $"({X},{Y})";
    }

    public sealed class MoveResult
    {
        public bool Accepted;
        public string Message;
        public bool UnlockedFall, UnlockedBlast, Fell, Exploded;
        public int Removed;
        public Outcome Outcome;
        public Cell? BlastCorner;
        public Cell[] FallFrom, FallTo;
    }

    public sealed class GameState
    {
        public const int Reach = 10, ExplosionRadius = 2, TurnLimit = 32;
        private readonly Dictionary<Cell, Mark> board;
        public GameRules Rules { get; }
        public IReadOnlyDictionary<Cell, Mark> Board => board;
        public Mark Turn { get; private set; }
        public int Ply { get; private set; }
        public bool FallUnlocked { get; private set; }
        public bool BlastUnlocked { get; private set; }
        public Outcome Outcome { get; private set; }
        public Cell LastMove { get; private set; }

        public GameState() : this(null, Mark.X, 0, false, false) { }
        public GameState(IDictionary<Cell, Mark> initial, Mark turn, int ply, bool fall, bool blast, GameRules rules = null)
        {
            Rules = rules ?? new GameRules();
            board = initial == null ? new Dictionary<Cell, Mark>() : new Dictionary<Cell, Mark>(initial);
            Turn = turn; Ply = ply; FallUnlocked = fall; BlastUnlocked = blast; Outcome = Outcome.Playing;
        }
        public GameState Copy() => new GameState(board, Turn, Ply, FallUnlocked, BlastUnlocked, Rules);

        public string InvalidReason(Cell at)
        {
            if (at.Y < 0) return "Ниже земли";
            if (board.ContainsKey(at)) return "Клетка занята";
            if (board.Count == 0)
                return at.X >= -Rules.StartHalfWidth && at.X <= Rules.StartHalfWidth &&
                    at.Y <= Rules.StartMaxHeight ? null : "Первый ход: рядом с центром";
            foreach (var q in board.Keys)
                if (Math.Max(Math.Abs((long)at.X - q.X), Math.Abs((long)at.Y - q.Y)) <= Rules.MoveReach) return null;
            return $"Дальше {Rules.MoveReach} от любого знака";
        }

        public MoveResult TryMove(Cell at)
        {
            var result = new MoveResult { Outcome = Outcome };
            if (Outcome != Outcome.Playing) { result.Message = "Партия завершена"; return result; }
            var invalid = InvalidReason(at);
            if (invalid != null) { result.Message = invalid; return result; }
            board.Add(at, Turn); LastMove = at; Ply++; result.Accepted = true;
            if (ResolveLines()) return Finish(result);

            bool newFall = Turn == Mark.X && !FallUnlocked && FindFour(at, Mark.X, out _);
            bool newBlast = Turn == Mark.X && !BlastUnlocked && FindSquare(at, Mark.X, out _);
            if (newFall) { FallUnlocked = true; result.UnlockedFall = true; }
            if (newBlast) { BlastUnlocked = true; result.UnlockedBlast = true; }
            var effectBoard = new Dictionary<Cell, Mark>(board);
            try
            {
                if (FallUnlocked && FindFour(at, Turn, out var four))
                {
                    int drop = four[0].Y;
                    foreach (var cell in four)
                    {
                        int support = -1;
                        foreach (var pair in board)
                            if (!four.Contains(pair.Key) && pair.Key.X == cell.X && pair.Key.Y < cell.Y)
                                support = Math.Max(support, pair.Key.Y);
                        drop = Math.Min(drop, cell.Y - support - 1);
                    }
                    if (drop > 0)
                    {
                        result.FallFrom = four;
                        result.FallTo = four.Select(cell => new Cell(cell.X, cell.Y - drop)).ToArray();
                        foreach (var cell in four) board.Remove(cell);
                        foreach (var cell in four) board.Add(new Cell(cell.X, cell.Y - drop), Turn);
                        at = new Cell(at.X, at.Y - drop); LastMove = at; result.Fell = true;
                    }
                    if (ResolveLines()) return Finish(result);
                }
                if (BlastUnlocked && board.TryGetValue(at, out var current) && current == Turn &&
                    FindSquare(at, Turn, out var corner))
                {
                    result.BlastCorner = corner;
                    var removed = board.Keys.Where(c => c.X >= corner.X - Rules.ExplosionRadius &&
                        c.X <= corner.X + 1 + Rules.ExplosionRadius && c.Y >= corner.Y - Rules.ExplosionRadius &&
                        c.Y <= corner.Y + 1 + Rules.ExplosionRadius).ToArray();
                    foreach (var cell in removed) board.Remove(cell);
                    result.Removed = removed.Length; result.Exploded = true;
                    if (ResolveLines()) return Finish(result);
                }
            }
            catch (Exception ex)
            {
                board.Clear(); foreach (var pair in effectBoard) board.Add(pair.Key, pair.Value);
                result.Message = "Эффект отменён: " + ex.Message;
            }
            if (Ply >= Rules.TurnLimit) Outcome = Outcome.Draw;
            else Turn = Turn == Mark.X ? Mark.O : Mark.X;
            return Finish(result);
        }
        private MoveResult Finish(MoveResult result) { result.Outcome = Outcome; return result; }

        private bool FindFour(Cell at, Mark mark, out Cell[] cells)
        {
            cells = null;
            for (int x = at.X - 3; x <= at.X; x++)
            {
                var test = new Cell[4]; bool found = true;
                for (int i = 0; i < 4; i++)
                {
                    test[i] = new Cell(x + i, at.Y);
                    if (!board.TryGetValue(test[i], out var owner) || owner != mark) { found = false; break; }
                }
                if (found) { cells = test; return true; }
            }
            return false;
        }
        private bool FindSquare(Cell at, Mark mark, out Cell corner)
        {
            for (int x = at.X - 1; x <= at.X; x++)
                for (int y = at.Y - 1; y <= at.Y; y++)
                {
                    if (y < 0) continue;
                    bool found = true;
                    for (int dx = 0; dx <= 1; dx++) for (int dy = 0; dy <= 1; dy++)
                        if (!board.TryGetValue(new Cell(x + dx, y + dy), out var owner) || owner != mark) found = false;
                    if (found) { corner = new Cell(x, y); return true; }
                }
            corner = default; return false;
        }
        private bool ResolveLines()
        {
            bool x = false, o = false;
            int[,] axes = { { 1, 0 }, { 0, 1 }, { 1, 1 }, { 1, -1 } };
            foreach (var pair in board)
                for (int i = 0; i < 4; i++)
                {
                    int count = 1;
                    for (int sign = -1; sign <= 1; sign += 2)
                        for (int n = 1; n < 5; n++)
                        {
                            var next = new Cell(pair.Key.X + axes[i, 0] * n * sign,
                                pair.Key.Y + axes[i, 1] * n * sign);
                            if (!board.TryGetValue(next, out var owner) || owner != pair.Value) break;
                            count++;
                        }
                    if (count >= 5) { if (pair.Value == Mark.X) x = true; else o = true; }
                }
            if (x || o) Outcome = x && o ? Outcome.Draw : x ? Outcome.XWins : Outcome.OWins;
            return Outcome != Outcome.Playing;
        }
        public IEnumerable<Cell> Candidates()
        {
            if (board.Count == 0)
            {
                for (int y = 0; y <= Rules.StartMaxHeight; y++)
                    for (int x = -Rules.StartHalfWidth; x <= Rules.StartHalfWidth; x++) yield return new Cell(x, y);
                yield break;
            }
            var seen = new HashSet<Cell>();
            foreach (var at in board.Keys)
                for (int y = Math.Max(0, at.Y - Rules.MoveReach); y <= at.Y + Rules.MoveReach; y++)
                    for (int x = at.X - Rules.MoveReach; x <= at.X + Rules.MoveReach; x++)
                    {
                        var cell = new Cell(x, y);
                        if (!board.ContainsKey(cell) && seen.Add(cell)) yield return cell;
                    }
        }
    }
}
