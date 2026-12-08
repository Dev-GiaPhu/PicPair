using System;
using System.Collections.Generic;

namespace PicPair.Core
{
    /// <summary>A block shape: cells as (row, col) offsets from its top-left corner, plus the picture it shows.</summary>
    public sealed class BlockPiece
    {
        public readonly (int r, int c)[] Cells;
        public readonly int Rows, Cols;
        public int Type;

        public BlockPiece((int r, int c)[] cells, int type)
        {
            Cells = cells;
            Type = type;
            foreach (var (r, c) in cells)
            {
                Rows = Math.Max(Rows, r + 1);
                Cols = Math.Max(Cols, c + 1);
            }
        }

        /// <summary>Parses rows like "XX.|.XX" ('X' = cell).</summary>
        public static (int r, int c)[] Shape(string rows)
        {
            var list = new List<(int, int)>();
            var lines = rows.Split('|');
            for (int r = 0; r < lines.Length; r++)
                for (int c = 0; c < lines[r].Length; c++)
                    if (lines[r][c] == 'X') list.Add((r, c));
            return list.ToArray();
        }
    }

    /// <summary>What one placement did.</summary>
    public sealed class BlockResult
    {
        public bool Valid;
        public readonly List<int> Rows = new List<int>();
        public readonly List<int> Cols = new List<int>();
        /// <summary>Cleared cells with the picture each one had (a cell on a cleared row and column is listed once).</summary>
        public readonly List<(int r, int c, int type)> Cleared = new List<(int, int, int)>();
        public int Lines => Rows.Count + Cols.Count;
        public int Points;
        /// <summary>Clears in a row (1 = this is the first one); 0 when nothing was cleared.</summary>
        public int Streak;
        public bool BoardCleared;
        /// <summary>A new tray was dealt after this placement.</summary>
        public bool Dealt;
        /// <summary>No piece left in the tray fits anywhere: the game is over.</summary>
        public bool GameOver;
    }

    /// <summary>
    /// Endless block puzzle: drop the offered pieces on an 8x8 board; a full row or column clears. Clearing again
    /// within three placements keeps a streak going for bonus points. The game ends when no offered piece fits.
    /// Pure logic (no Unity) so it is unit-tested.
    /// </summary>
    public sealed class BlockBoard
    {
        public const int Size = 8, TraySize = 3;
        /// <summary>Placements without a clear before the streak is lost.</summary>
        public const int StreakGrace = 3;

        private static readonly (string shape, int weight)[] Shapes =
        {
            ("X", 3),
            ("XX", 4), ("X|X", 4),
            ("XXX", 4), ("X|X|X", 4),
            ("XXXX", 3), ("X|X|X|X", 3),
            ("XXXXX", 1), ("X|X|X|X|X", 1),
            ("XX|XX", 5),
            ("XXX|XXX|XXX", 3),
            ("XX|X.", 3), ("XX|.X", 3), ("X.|XX", 3), (".X|XX", 3),
            ("X..|XXX", 2), ("..X|XXX", 2), ("XXX|X..", 2), ("XXX|..X", 2),
            ("XX|X.|X.", 2), ("XX|.X|.X", 2), ("X.|X.|XX", 2), (".X|.X|XX", 2),
            ("XXX|.X.", 2), (".X.|XXX", 2), ("X.|XX|X.", 2), (".X|XX|.X", 2),
            ("XX.|.XX", 2), (".XX|XX.", 2), ("X.|XX|.X", 2), (".X|XX|X.", 2),
            ("XXX|X..|X..", 1), ("XXX|..X|..X", 1), ("X..|X..|XXX", 1), ("..X|..X|XXX", 1),
            ("XXX|XXX", 2), ("XX|XX|XX", 2),
        };

        private readonly int[,] cells = new int[Size, Size];
        private readonly Random rng;
        private readonly int types;
        private int sinceClear;

        public readonly BlockPiece[] Tray = new BlockPiece[TraySize];
        public int Score { get; private set; }
        public int Streak { get; private set; }
        public int LinesCleared { get; private set; }
        public int Placed { get; private set; }
        /// <summary>Placements left to clear again before the streak is lost (0 when there is no streak).</summary>
        public int StreakMovesLeft => Streak > 0 ? StreakGrace - sinceClear : 0;

        public BlockBoard(int types, int seed)
        {
            this.types = Math.Max(1, types);
            rng = new Random(seed);
            for (int r = 0; r < Size; r++)
                for (int c = 0; c < Size; c++)
                    cells[r, c] = -1;
            Deal();
        }

        /// <summary>-1 = empty, otherwise the picture type.</summary>
        public int this[int r, int c] => cells[r, c];
        public bool IsEmpty(int r, int c) => cells[r, c] < 0;

        /// <summary>Testing aid.</summary>
        public void Set(int r, int c, int type) => cells[r, c] = type;
        /// <summary>Testing aid.</summary>
        public void SetTray(int slot, BlockPiece piece) => Tray[slot] = piece;

        public bool CanPlace(BlockPiece p, int row, int col)
        {
            if (p == null) return false;
            foreach (var (r, c) in p.Cells)
            {
                int rr = row + r, cc = col + c;
                if (rr < 0 || cc < 0 || rr >= Size || cc >= Size || cells[rr, cc] >= 0) return false;
            }
            return true;
        }

        public bool Fits(BlockPiece p)
        {
            if (p == null) return false;
            for (int r = 0; r <= Size - p.Rows; r++)
                for (int c = 0; c <= Size - p.Cols; c++)
                    if (CanPlace(p, r, c)) return true;
            return false;
        }

        public bool AnyFits()
        {
            foreach (var p in Tray) if (Fits(p)) return true;
            return false;
        }

        public bool TrayEmpty
        {
            get { foreach (var p in Tray) if (p != null) return false; return true; }
        }

        /// <summary>Rows and columns that would be full after placing (for the drag preview).</summary>
        public (List<int> rows, List<int> cols) WouldClear(BlockPiece p, int row, int col)
        {
            var rows = new List<int>();
            var cols = new List<int>();
            if (!CanPlace(p, row, col)) return (rows, cols);
            var filled = new bool[Size, Size];
            for (int r = 0; r < Size; r++)
                for (int c = 0; c < Size; c++)
                    filled[r, c] = cells[r, c] >= 0;
            foreach (var (r, c) in p.Cells) filled[row + r, col + c] = true;
            for (int r = 0; r < Size; r++)
            {
                bool full = true;
                for (int c = 0; c < Size && full; c++) full = filled[r, c];
                if (full) rows.Add(r);
            }
            for (int c = 0; c < Size; c++)
            {
                bool full = true;
                for (int r = 0; r < Size && full; r++) full = filled[r, c];
                if (full) cols.Add(c);
            }
            return (rows, cols);
        }

        /// <summary>Places the piece in tray slot <paramref name="slot"/> with its top-left cell at (row, col).</summary>
        public BlockResult Place(int slot, int row, int col)
        {
            var res = new BlockResult();
            if (slot < 0 || slot >= TraySize) return res;
            var p = Tray[slot];
            if (!CanPlace(p, row, col)) return res;
            res.Valid = true;
            var (rows, cols) = WouldClear(p, row, col);
            foreach (var (r, c) in p.Cells) cells[row + r, col + c] = p.Type;
            Tray[slot] = null;
            Placed++;
            res.Points = p.Cells.Length;

            res.Rows.AddRange(rows);
            res.Cols.AddRange(cols);
            var seen = new HashSet<int>();
            foreach (var r in rows)
                for (int c = 0; c < Size; c++)
                    if (seen.Add(r * Size + c)) res.Cleared.Add((r, c, cells[r, c]));
            foreach (var c in cols)
                for (int r = 0; r < Size; r++)
                    if (seen.Add(r * Size + c)) res.Cleared.Add((r, c, cells[r, c]));
            foreach (var (r, c, _) in res.Cleared) cells[r, c] = -1;

            int lines = res.Lines;
            if (lines > 0)
            {
                Streak++;
                sinceClear = 0;
                LinesCleared += lines;
                res.Streak = Streak;
                // Several lines at once are worth much more; a streak multiplies it.
                int linePoints = 10 * Size * lines * lines;
                float streakMul = 1f + 0.5f * Math.Min(Streak - 1, 6);
                res.Points += (int)Math.Round(linePoints * streakMul);
                res.BoardCleared = true;
                for (int r = 0; r < Size && res.BoardCleared; r++)
                    for (int c = 0; c < Size && res.BoardCleared; c++)
                        if (cells[r, c] >= 0) res.BoardCleared = false;
                if (res.BoardCleared) res.Points += 300;
            }
            else if (++sinceClear >= StreakGrace) Streak = 0;

            Score += res.Points;
            if (TrayEmpty)
            {
                Deal();
                res.Dealt = true;
            }
            res.GameOver = !AnyFits();
            return res;
        }

        /// <summary>
        /// Three new random pieces, like the classic game: nothing promises that all three fit. Only a set where none
        /// fits at all is redrawn (a few times), so a loss comes from the board, not from one unlucky deal. Big pieces
        /// get more common as the score climbs.
        /// </summary>
        public void Deal()
        {
            BlockPiece[] set = null;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                set = new BlockPiece[TraySize];
                for (int i = 0; i < TraySize; i++) set[i] = RandomPiece();
                bool any = false;
                foreach (var p in set) if (Fits(p)) { any = true; break; }
                if (any) break;
            }
            for (int i = 0; i < TraySize; i++) Tray[i] = set[i];
        }

        /// <summary>0 at the start, 1 from 4000 points on.</summary>
        private double Pressure => Math.Min(1.0, Score / 4000.0);

        private double WeightOf((string shape, int weight) s)
        {
            int n = 0;
            foreach (char ch in s.shape) if (ch == 'X') n++;
            if (n >= 5) return s.weight * (1.5 + 1.5 * Pressure);
            if (n <= 2) return s.weight * (0.8 - 0.4 * Pressure);
            return s.weight;
        }

        private BlockPiece RandomPiece()
        {
            double total = 0;
            foreach (var s in Shapes) total += WeightOf(s);
            double pick = rng.NextDouble() * total;
            foreach (var s in Shapes)
            {
                double w = WeightOf(s);
                if (pick < w) return new BlockPiece(BlockPiece.Shape(s.shape), rng.Next(types));
                pick -= w;
            }
            return new BlockPiece(BlockPiece.Shape("XXX|XXX|XXX"), rng.Next(types));
        }
    }
}
