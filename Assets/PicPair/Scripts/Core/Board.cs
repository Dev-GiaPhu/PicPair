using System;
using System.Collections.Generic;

namespace PicPair.Core
{
    /// <summary>A position on the padded grid. Row 0 / column 0 and the last row / column are the empty border.</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int R;
        public readonly int C;

        public Cell(int r, int c) { R = r; C = c; }

        public bool Equals(Cell other) => R == other.R && C == other.C;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => (R * 397) ^ C;
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
        public override string ToString() => "(" + R + "," + C + ")";
    }

    /// <summary>One tile moved by a shift rule after a match.</summary>
    public readonly struct TileMove
    {
        public readonly Cell From;
        public readonly Cell To;
        public TileMove(Cell from, Cell to) { From = from; To = to; }
    }

    /// <summary>
    /// Pure game model for the pair-connect puzzle (no UnityEngine dependency, unit-testable).
    /// Two free tiles of the same type can be removed when a path of at most 3 straight segments (2 turns)
    /// connects them through empty cells. The one-cell border around the play area is always empty.
    /// Stones block paths and never move. Frozen tiles block paths and can't be picked until a match
    /// happens next to them. After each match the board's <see cref="ShiftMode"/> slides tiles.
    /// </summary>
    public sealed class Board
    {
        public const int Empty = -1;
        public const int Stone = -2;
        public const int MaxSegments = 3;

        private static readonly int[] DirR = { -1, 1, 0, 0 };
        private static readonly int[] DirC = { 0, 0, -1, 1 };

        private readonly int[,] grid;
        private readonly bool[,] ice;

        public int Rows { get; }
        public int Cols { get; }
        public int PaddedRows => Rows + 2;
        public int PaddedCols => Cols + 2;
        public int Remaining { get; private set; }
        public ShiftMode Shift { get; set; }

        public Board(int rows, int cols)
        {
            if (rows <= 0 || cols <= 0) throw new ArgumentOutOfRangeException(nameof(rows));
            Rows = rows;
            Cols = cols;
            grid = new int[rows + 2, cols + 2];
            ice = new bool[rows + 2, cols + 2];
            Clear();
        }

        public Board Clone()
        {
            var b = new Board(Rows, Cols) { Shift = Shift, Remaining = Remaining };
            Array.Copy(grid, b.grid, grid.Length);
            Array.Copy(ice, b.ice, ice.Length);
            return b;
        }

        public int Get(int r, int c) => grid[r, c];
        public int Get(Cell cell) => grid[cell.R, cell.C];
        public bool IsFrozen(Cell cell) => ice[cell.R, cell.C];
        public bool IsTile(Cell cell) => grid[cell.R, cell.C] >= 0;
        public bool IsStone(Cell cell) => grid[cell.R, cell.C] == Stone;
        public bool IsPlayable(Cell cell) => cell.R >= 1 && cell.R <= Rows && cell.C >= 1 && cell.C <= Cols;
        public bool CanPick(Cell cell) => IsPlayable(cell) && IsTile(cell) && !IsFrozen(cell);

        private bool InBounds(int r, int c) => r >= 0 && r < PaddedRows && c >= 0 && c < PaddedCols;

        private void Clear()
        {
            for (int r = 0; r < PaddedRows; r++)
                for (int c = 0; c < PaddedCols; c++)
                {
                    grid[r, c] = Empty;
                    ice[r, c] = false;
                }
            Remaining = 0;
        }

        /// <summary>Sets the playable area. Values: &gt;=0 tile type, -1 empty, -2 stone. Optional frozen mask.</summary>
        public void SetLayout(int[,] playable, bool[,] frozen = null)
        {
            if (playable == null) throw new ArgumentNullException(nameof(playable));
            if (playable.GetLength(0) != Rows || playable.GetLength(1) != Cols)
                throw new ArgumentException("Layout size does not match board size.");
            Clear();
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    int v = playable[r, c];
                    if (v < Stone) v = Empty;
                    grid[r + 1, c + 1] = v;
                    if (v >= 0)
                    {
                        Remaining++;
                        ice[r + 1, c + 1] = frozen != null && frozen[r, c];
                    }
                }
        }

        public List<Cell> TileCells()
        {
            var list = new List<Cell>(Remaining);
            for (int r = 1; r <= Rows; r++)
                for (int c = 1; c <= Cols; c++)
                    if (grid[r, c] >= 0) list.Add(new Cell(r, c));
            return list;
        }

        /// <summary>
        /// Corner points of a valid path (start, turns..., end) or null. BFS by segment count, so the path
        /// found uses the fewest turns.
        /// </summary>
        public List<Cell> FindPath(Cell a, Cell b)
        {
            if (a == b) return null;
            if (!CanPick(a) || !CanPick(b)) return null;
            if (Get(a) != Get(b)) return null;

            var seen = new bool[PaddedRows, PaddedCols];
            var parent = new Cell[PaddedRows, PaddedCols];
            seen[a.R, a.C] = true;
            var frontier = new List<Cell> { a };

            for (int s = 1; s <= MaxSegments && frontier.Count > 0; s++)
            {
                var next = new List<Cell>();
                foreach (var from in frontier)
                {
                    for (int d = 0; d < 4; d++)
                    {
                        int r = from.R + DirR[d];
                        int c = from.C + DirC[d];
                        while (InBounds(r, c))
                        {
                            if (r == b.R && c == b.C)
                            {
                                parent[r, c] = from;
                                return BuildPath(parent, a, b);
                            }
                            if (grid[r, c] != Empty) break;
                            if (!seen[r, c])
                            {
                                seen[r, c] = true;
                                parent[r, c] = from;
                                next.Add(new Cell(r, c));
                            }
                            r += DirR[d];
                            c += DirC[d];
                        }
                    }
                }
                frontier = next;
            }
            return null;
        }

        private static List<Cell> BuildPath(Cell[,] parent, Cell a, Cell b)
        {
            var path = new List<Cell> { b };
            var cur = b;
            int guard = 0;
            while (cur != a && guard++ < 8)
            {
                cur = parent[cur.R, cur.C];
                path.Add(cur);
            }
            path.Reverse();
            return path;
        }

        public bool CanConnect(Cell a, Cell b) => FindPath(a, b) != null;

        /// <summary>
        /// Removes a connectable pair, thaws frozen neighbours and applies the shift rule.
        /// Returns null when the pair can't be removed.
        /// </summary>
        public MatchResult TryMatch(Cell a, Cell b)
        {
            var path = FindPath(a, b);
            if (path == null) return null;
            var result = new MatchResult { Path = path };
            grid[a.R, a.C] = Empty;
            grid[b.R, b.C] = Empty;
            Remaining -= 2;
            Thaw(a, result.Thawed);
            Thaw(b, result.Thawed);
            result.Moves.AddRange(ApplyShift());
            return result;
        }

        private void Thaw(Cell around, List<Cell> thawed)
        {
            for (int d = 0; d < 4; d++)
            {
                int r = around.R + DirR[d];
                int c = around.C + DirC[d];
                if (!InBounds(r, c) || !ice[r, c]) continue;
                ice[r, c] = false;
                thawed.Add(new Cell(r, c));
            }
        }

        // ---------------------------------------------------------------- shifting

        /// <summary>Slides tiles according to <see cref="Shift"/>. Stones split lines into segments.</summary>
        public List<TileMove> ApplyShift()
        {
            var moves = new List<TileMove>();
            if (Shift == ShiftMode.None) return moves;
            foreach (var line in Lines(Shift)) CompactLine(line, moves);
            return moves;
        }

        /// <summary>Each line is ordered from the destination end outward.</summary>
        private IEnumerable<List<Cell>> Lines(ShiftMode mode)
        {
            int midC = Cols / 2;
            int midR = Rows / 2;
            switch (mode)
            {
                case ShiftMode.Down:
                    for (int c = 1; c <= Cols; c++) yield return Column(c, Rows, 1);
                    break;
                case ShiftMode.Up:
                    for (int c = 1; c <= Cols; c++) yield return Column(c, 1, Rows);
                    break;
                case ShiftMode.Left:
                    for (int r = 1; r <= Rows; r++) yield return Row(r, 1, Cols);
                    break;
                case ShiftMode.Right:
                    for (int r = 1; r <= Rows; r++) yield return Row(r, Cols, 1);
                    break;
                case ShiftMode.CenterH:
                    for (int r = 1; r <= Rows; r++) { yield return Row(r, midC, 1); yield return Row(r, midC + 1, Cols); }
                    break;
                case ShiftMode.OutwardH:
                    for (int r = 1; r <= Rows; r++) { yield return Row(r, 1, midC); yield return Row(r, Cols, midC + 1); }
                    break;
                case ShiftMode.CenterV:
                    for (int c = 1; c <= Cols; c++) { yield return Column(c, midR, 1); yield return Column(c, midR + 1, Rows); }
                    break;
                case ShiftMode.OutwardV:
                    for (int c = 1; c <= Cols; c++) { yield return Column(c, 1, midR); yield return Column(c, Rows, midR + 1); }
                    break;
            }
        }

        private static List<Cell> Row(int r, int from, int to)
        {
            var list = new List<Cell>();
            int step = to >= from ? 1 : -1;
            for (int c = from; c != to + step; c += step) list.Add(new Cell(r, c));
            return list;
        }

        private static List<Cell> Column(int c, int from, int to)
        {
            var list = new List<Cell>();
            int step = to >= from ? 1 : -1;
            for (int r = from; r != to + step; r += step) list.Add(new Cell(r, c));
            return list;
        }

        private void CompactLine(List<Cell> line, List<TileMove> moves)
        {
            int write = 0;
            for (int read = 0; read < line.Count; read++)
            {
                var cell = line[read];
                int v = grid[cell.R, cell.C];
                if (v == Stone)
                {
                    write = read + 1; // new segment starts after the stone
                    continue;
                }
                if (v == Empty) continue;
                if (read != write)
                {
                    var to = line[write];
                    grid[to.R, to.C] = v;
                    ice[to.R, to.C] = ice[cell.R, cell.C];
                    grid[cell.R, cell.C] = Empty;
                    ice[cell.R, cell.C] = false;
                    moves.Add(new TileMove(cell, to));
                }
                write++;
            }
        }

        // ---------------------------------------------------------------- queries

        /// <summary>All removable pairs right now.</summary>
        public List<(Cell, Cell)> AllPairs(bool stopAtFirst = false)
        {
            var pairs = new List<(Cell, Cell)>();
            var byType = new Dictionary<int, List<Cell>>();
            for (int r = 1; r <= Rows; r++)
                for (int c = 1; c <= Cols; c++)
                {
                    int t = grid[r, c];
                    if (t < 0 || ice[r, c]) continue;
                    if (!byType.TryGetValue(t, out var list)) byType[t] = list = new List<Cell>();
                    list.Add(new Cell(r, c));
                }

            foreach (var list in byType.Values)
                for (int i = 0; i < list.Count; i++)
                    for (int j = i + 1; j < list.Count; j++)
                        if (FindPath(list[i], list[j]) != null)
                        {
                            pairs.Add((list[i], list[j]));
                            if (stopAtFirst) return pairs;
                        }
            return pairs;
        }

        /// <summary>A random removable pair (types visited in random order). False when stuck.</summary>
        /// <param name="spread">Prefer two tiles that are not right next to each other (level building), so a fresh
        /// board doesn't start with lots of easy side-by-side pairs.</param>
        public bool RandomPair(Random rng, out Cell first, out Cell second, bool spread = false)
        {
            Cell? nearA = null, nearB = null;
            int budget = 400;
            var byType = new Dictionary<int, List<Cell>>();
            for (int r = 1; r <= Rows; r++)
                for (int c = 1; c <= Cols; c++)
                {
                    int t = grid[r, c];
                    if (t < 0 || ice[r, c]) continue;
                    if (!byType.TryGetValue(t, out var list)) byType[t] = list = new List<Cell>();
                    list.Add(new Cell(r, c));
                }
            var lists = new List<List<Cell>>(byType.Values);
            ShuffleList(lists, rng);
            foreach (var list in lists)
            {
                if (list.Count < 2) continue;
                ShuffleList(list, rng);
                for (int i = 0; i < list.Count; i++)
                    for (int j = i + 1; j < list.Count; j++)
                    {
                        bool next = Math.Abs(list[i].R - list[j].R) + Math.Abs(list[i].C - list[j].C) == 1;
                        if (spread && next && nearA.HasValue) continue;
                        if (spread && nearA.HasValue && --budget <= 0) goto done;
                        if (FindPath(list[i], list[j]) == null) continue;
                        if (spread && next) { nearA = list[i]; nearB = list[j]; continue; }
                        first = list[i];
                        second = list[j];
                        return true;
                    }
            }
        done:
            if (nearA.HasValue)
            {
                first = nearA.Value;
                second = nearB.Value;
                return true;
            }
            first = second = default;
            return false;
        }

        public bool FindAnyPair(out Cell first, out Cell second)
        {
            var pairs = AllPairs(true);
            if (pairs.Count > 0)
            {
                first = pairs[0].Item1;
                second = pairs[0].Item2;
                return true;
            }
            first = second = default;
            return false;
        }

        public bool HasAnyMove() => AllPairs(true).Count > 0;

        /// <summary>How many side-by-side (row or column neighbour) tiles share a picture: easy pairs.</summary>
        public int AdjacentSame()
        {
            int n = 0;
            for (int r = 1; r <= Rows; r++)
                for (int c = 1; c <= Cols; c++)
                {
                    int t = grid[r, c];
                    if (t < 0) continue;
                    if (c < Cols && grid[r, c + 1] == t) n++;
                    if (r < Rows && grid[r + 1, c] == t) n++;
                }
            return n;
        }

        // ---------------------------------------------------------------- constructive solving

        /// <summary>
        /// Plays the board to the end ignoring picture types (path finding only depends on which cells
        /// are occupied). Returns the removal order as pairs of cells in the CURRENT layout, or null if
        /// the random play-through got stuck. Giving each returned pair the same picture makes a board
        /// that is solvable by construction.
        /// </summary>
        public List<(Cell, Cell)> ConstructPairs(Random rng)
        {
            var occ = Clone();
            var ids = new int[PaddedRows, PaddedCols];
            var origin = new List<Cell>();
            for (int r = 0; r < PaddedRows; r++)
                for (int c = 0; c < PaddedCols; c++)
                {
                    ids[r, c] = -1;
                    if (occ.grid[r, c] >= 0)
                    {
                        occ.grid[r, c] = 0; // every tile looks the same
                        ids[r, c] = origin.Count;
                        origin.Add(new Cell(r, c));
                    }
                }

            var pairs = new List<(Cell, Cell)>(origin.Count / 2);
            while (occ.Remaining > 0)
            {
                if (!occ.RandomPair(rng, out var a, out var b, true)) return null;
                int ia = ids[a.R, a.C], ib = ids[b.R, b.C];
                var res = occ.TryMatch(a, b);
                if (res == null) return null;
                ids[a.R, a.C] = -1;
                ids[b.R, b.C] = -1;
                foreach (var m in res.Moves)
                {
                    ids[m.To.R, m.To.C] = ids[m.From.R, m.From.C];
                    ids[m.From.R, m.From.C] = -1;
                }
                pairs.Add((origin[ia], origin[ib]));
            }
            return pairs;
        }

        /// <summary>Gives each constructed pair one picture from <paramref name="pairTypes"/>.</summary>
        internal void AssignPairs(List<(Cell, Cell)> pairs, IList<int> pairTypes)
        {
            for (int i = 0; i < pairs.Count; i++)
            {
                var (a, b) = pairs[i];
                grid[a.R, a.C] = pairTypes[i];
                grid[b.R, b.C] = pairTypes[i];
            }
        }

        /// <summary>
        /// Rearranges the remaining pictures (ice stays on its cells) so that the board is solvable by
        /// construction. If the ice makes that impossible, thaws everything and tries again.
        /// </summary>
        public bool ShuffleSolvable(Random rng, int attempts = 40)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (Remaining == 0) return true;
            var cells = TileCells();
            var values = new List<int>(cells.Count);
            foreach (var cell in cells) values.Add(grid[cell.R, cell.C]);

            // Remaining pictures always come in pairs (they are removed two at a time).
            var counts = new Dictionary<int, int>();
            foreach (var v in values) counts[v] = counts.TryGetValue(v, out var n) ? n + 1 : 1;
            var pairTypes = new List<int>();
            foreach (var kv in counts)
                for (int i = 0; i < kv.Value / 2; i++) pairTypes.Add(kv.Key);

            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1)
                    foreach (var cell in cells) ice[cell.R, cell.C] = false;

                for (int attempt = 0; attempt < attempts; attempt++)
                {
                    var pairs = ConstructPairs(rng);
                    if (pairs == null || pairs.Count != pairTypes.Count) continue;
                    ShuffleList(pairTypes, rng);
                    AssignPairs(pairs, pairTypes);
                    return true;
                }
            }
            // Extremely unlikely: keep any arrangement that at least has a move.
            for (int attempt = 0; attempt < 200; attempt++)
            {
                ShuffleList(values, rng);
                for (int i = 0; i < cells.Count; i++) grid[cells[i].R, cells[i].C] = values[i];
                if (HasAnyMove()) return true;
            }
            return false;
        }

        internal static void ShuffleList<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }

    public sealed class MatchResult
    {
        public List<Cell> Path;
        public readonly List<Cell> Thawed = new List<Cell>();
        public readonly List<TileMove> Moves = new List<TileMove>();
    }
}
