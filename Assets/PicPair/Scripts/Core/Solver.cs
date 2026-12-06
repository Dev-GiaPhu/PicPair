using System;
using System.Collections.Generic;

namespace PicPair.Core
{
    /// <summary>How tiles slide after every match.</summary>
    public enum ShiftMode
    {
        None,
        Down,
        Up,
        Left,
        Right,
        CenterH,
        OutwardH,
        CenterV,
        OutwardV
    }

    /// <summary>
    /// Depth-first search with random move order and a node budget. Finding one full clear proves the
    /// board is solvable; running out of budget means "unknown", and callers re-roll.
    /// </summary>
    public static class Solver
    {
        /// <param name="attempts">Independent searches; each gets <paramref name="budget"/> nodes.</param>
        public static bool CanClear(Board board, Random rng, int attempts, int budget = 400)
        {
            for (int i = 0; i < attempts; i++)
            {
                int left = budget;
                if (Search(board.Clone(), rng, ref left)) return true;
            }
            return false;
        }

        private static bool Search(Board b, Random rng, ref int budget)
        {
            if (b.Remaining == 0) return true;
            foreach (var (x, y) in Pairs(b, rng))
            {
                if (--budget < 0) return false;
                var next = b.Clone();
                if (next.TryMatch(x, y) == null) continue;
                if (Search(next, rng, ref budget)) return true;
                if (budget < 0) return false;
            }
            return false;
        }

        /// <summary>Connectable pairs, lazily, types in random order (types with fewer tiles first).</summary>
        private static IEnumerable<(Cell, Cell)> Pairs(Board b, Random rng)
        {
            var byType = new Dictionary<int, List<Cell>>();
            for (int r = 1; r <= b.Rows; r++)
                for (int c = 1; c <= b.Cols; c++)
                {
                    var cell = new Cell(r, c);
                    if (!b.CanPick(cell)) continue;
                    int t = b.Get(cell);
                    if (!byType.TryGetValue(t, out var list)) byType[t] = list = new List<Cell>();
                    list.Add(cell);
                }
            var lists = new List<List<Cell>>(byType.Values);
            Board.ShuffleList(lists, rng);
            foreach (var list in lists)
            {
                if (list.Count < 2) continue;
                Board.ShuffleList(list, rng);
                for (int i = 0; i < list.Count; i++)
                    for (int j = i + 1; j < list.Count; j++)
                        if (b.CanConnect(list[i], list[j]))
                            yield return (list[i], list[j]);
            }
        }
    }
}
