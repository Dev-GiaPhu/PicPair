using System;
using System.Collections.Generic;

namespace PicPair.Core
{
    /// <summary>Everything needed to build one level. Deterministic for a given level number.</summary>
    public sealed class LevelSpec
    {
        public int Level;
        public int Rows;
        public int Cols;
        public int Types;
        public int Seconds;
        public ShiftMode Shift;
        public int Stones;
        public int Ice;
        public int Seed;
        public int Phase; // 0 static, 1 fall, 2 slide, 3 squeeze, 4 mixed

        /// <summary>Phase name key for localisation.</summary>
        public string PhaseKey => "phase_" + Phase;

        public static int PhaseOf(int level)
        {
            if (level <= 5) return 0;
            if (level <= 10) return 1;
            if (level <= 15) return 2;
            if (level <= 20) return 3;
            return 4;
        }

        private static readonly (int r, int c)[] Sizes =
        {
            (6, 10), (7, 10), (7, 12), (8, 12), (8, 14),   // 1-5
            (7, 12), (8, 12), (8, 14), (8, 14), (9, 14),   // 6-10
            (8, 14), (8, 14), (9, 14), (9, 16), (9, 16),   // 11-15
            (8, 14), (9, 14), (9, 16), (9, 16), (9, 18),   // 16-20
        };

        private static readonly ShiftMode[] MixedModes =
        {
            ShiftMode.None, ShiftMode.Down, ShiftMode.Up, ShiftMode.Left, ShiftMode.Right,
            ShiftMode.CenterH, ShiftMode.OutwardH, ShiftMode.CenterV, ShiftMode.OutwardV
        };

        /// <param name="level">1-based, unbounded.</param>
        /// <param name="maxTypes">How many distinct pictures are available.</param>
        public static LevelSpec For(int level, int maxTypes)
        {
            if (level < 1) level = 1;
            var rng = new Random(level * 7919 + 13);
            var spec = new LevelSpec { Level = level, Seed = level * 104729 + 7, Phase = PhaseOf(level) };

            if (level <= Sizes.Length)
            {
                (spec.Rows, spec.Cols) = Sizes[level - 1];
            }
            else
            {
                // Endless: alternate between the largest boards.
                int k = (level - 21) % 3;
                spec.Rows = 9;
                spec.Cols = k == 0 ? 16 : 18;
            }

            switch (spec.Phase)
            {
                case 0: spec.Shift = ShiftMode.None; break;
                case 1: spec.Shift = ShiftMode.Down; break;
                case 2: spec.Shift = level % 2 == 0 ? ShiftMode.Left : ShiftMode.Right; break;
                case 3:
                    spec.Shift = (level % 4) switch
                    {
                        0 => ShiftMode.CenterH,
                        1 => ShiftMode.OutwardH,
                        2 => ShiftMode.CenterV,
                        _ => ShiftMode.OutwardV
                    };
                    break;
                default:
                    spec.Shift = MixedModes[rng.Next(MixedModes.Length)];
                    break;
            }

            int cells = spec.Rows * spec.Cols;
            if (spec.Phase >= 4)
            {
                int extra = Math.Min(10, (level - 21) / 4);
                spec.Stones = 2 + rng.Next(3) + extra / 2;
                spec.Ice = 4 + rng.Next(5) + extra;
            }
            else if (level >= 16)
            {
                spec.Stones = 2 + rng.Next(2);
                spec.Ice = 3 + rng.Next(3);
            }
            else if (level >= 11)
            {
                spec.Ice = 2 + rng.Next(3); // a taste of ice before the mixed phase
            }

            // Keep an even number of tiles.
            if ((cells - spec.Stones) % 2 != 0) spec.Stones++;
            int tiles = cells - spec.Stones;
            // Many different pictures (each one only 2-4 times) makes pairs harder to spot.
            spec.Types = Math.Max(4, Math.Min(maxTypes, tiles / 3));

            // Time: tight from the start, tightening steadily, never below 1.5s per pair.
            double perPair = Math.Max(1.5, 3.0 - level * 0.06);
            if (spec.Shift != ShiftMode.None) perPair += 0.3;
            spec.Seconds = (int)Math.Round(tiles / 2.0 * perPair * 1.1 + 10);
            return spec;
        }
    }

    public static class LevelGenerator
    {
        /// <summary>
        /// Builds a board that is solvable by construction: the layout (stones, ice, tile cells) is
        /// played to the end ignoring pictures, and each removed pair then gets the same picture.
        /// </summary>
        public static Board Generate(LevelSpec spec)
        {
            var rng = new Random(spec.Seed);
            int stones = spec.Stones;
            int ice = spec.Ice;

            for (int round = 0; round < 4; round++)
            {
                for (int attempt = 0; attempt < 30; attempt++)
                {
                    var board = Layout(spec, stones, ice, rng);
                    var pairs = board.ConstructPairs(rng);
                    if (pairs == null) continue;
                    var types = new List<int>(pairs.Count);
                    int typeCount = Math.Max(1, Math.Min(spec.Types, pairs.Count));
                    for (int i = 0; i < pairs.Count; i++) types.Add(i % typeCount);
                    // Pick the picture order with the fewest side-by-side matches, so the board isn't full of
                    // easy neighbour pairs.
                    List<int> best = null;
                    int bestAdj = int.MaxValue;
                    for (int t = 0; t < 150 && bestAdj > 0; t++)
                    {
                        Board.ShuffleList(types, rng);
                        board.AssignPairs(pairs, types);
                        int adj = board.AdjacentSame();
                        if (adj < bestAdj) { bestAdj = adj; best = new List<int>(types); }
                    }
                    board.AssignPairs(pairs, best);
                    if (board.HasAnyMove()) return board;
                }
                stones = Math.Max(0, stones - 2);
                ice /= 2;
            }

            var fallback = Layout(spec, 0, 0, rng);
            fallback.ShuffleSolvable(rng);
            return fallback;
        }

        /// <summary>Places stones and ice; every tile gets picture 0 for now.</summary>
        private static Board Layout(LevelSpec spec, int stones, int ice, Random rng)
        {
            int rows = spec.Rows, cols = spec.Cols;
            int cells = rows * cols;
            var order = new List<int>(cells);
            for (int i = 0; i < cells; i++) order.Add(i);
            Board.ShuffleList(order, rng);

            // Stones avoid the outer ring so paths around the edge stay open.
            var stoneSet = new HashSet<int>();
            foreach (int idx in order)
            {
                if (stoneSet.Count >= stones) break;
                int r = idx / cols, c = idx % cols;
                if (r == 0 || c == 0 || r == rows - 1 || c == cols - 1) continue;
                stoneSet.Add(idx);
            }
            if ((cells - stoneSet.Count) % 2 != 0 && stoneSet.Count > 0)
            {
                foreach (var s in stoneSet) { stoneSet.Remove(s); break; }
            }

            var layout = new int[rows, cols];
            var frozen = new bool[rows, cols];
            for (int i = 0; i < cells; i++)
                layout[i / cols, i % cols] = stoneSet.Contains(i) ? Board.Stone : 0;

            int placed = 0;
            foreach (int idx in order)
            {
                if (placed >= ice) break;
                int r = idx / cols, c = idx % cols;
                if (layout[r, c] < 0) continue;
                frozen[r, c] = true;
                placed++;
            }

            var board = new Board(rows, cols) { Shift = spec.Shift };
            board.SetLayout(layout, frozen);
            return board;
        }
    }
}
