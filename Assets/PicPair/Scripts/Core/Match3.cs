using System;
using System.Collections.Generic;

namespace PicPair.Core
{
    /// <summary>Special pieces made by bigger matches.</summary>
    public enum M3Special { None, LineH, LineV, Bomb, Rainbow }

    public enum M3Goal { Score, Collect, Ice, Lock }

    /// <summary>One piece on the swap board. Type is the picture id; a rainbow has no type (-1).</summary>
    public struct M3Piece : IEquatable<M3Piece>
    {
        public int Type;
        public M3Special Special;

        public M3Piece(int type, M3Special special = M3Special.None) { Type = type; Special = special; }
        public static readonly M3Piece Empty = new M3Piece(-2);
        /// <summary>An ice block: not a piece at all. It never moves, nothing falls through it, and it breaks when
        /// pieces next to it are cleared.</summary>
        public static readonly M3Piece Block = new M3Piece(-3);
        public bool IsEmpty => Type == -2;
        public bool IsBlock => Type == -3;
        public bool Matchable => Type >= 0;
        public bool Equals(M3Piece o) => Type == o.Type && Special == o.Special;
        public override bool Equals(object obj) => obj is M3Piece p && Equals(p);
        public override int GetHashCode() => Type * 8 + (int)Special;
        public override string ToString() => Special == M3Special.None ? Type.ToString() : Type + Special.ToString();
    }

    public struct M3Cell : IEquatable<M3Cell>
    {
        public int R, C;
        public M3Cell(int r, int c) { R = r; C = c; }
        public bool Equals(M3Cell o) => R == o.R && C == o.C;
        public override bool Equals(object obj) => obj is M3Cell c && Equals(c);
        public override int GetHashCode() => R * 97 + C;
        public override string ToString() => $"({R},{C})";
        public bool IsNextTo(M3Cell o) => Math.Abs(R - o.R) + Math.Abs(C - o.C) == 1;
    }

    /// <summary>A piece sliding down (or a new one dropping in from above when From.R &lt; 0).</summary>
    public struct M3Fall
    {
        public M3Cell From, To;
        public M3Piece Piece;
    }

    /// <summary>One wave of a move: what was cleared, which specials appeared, and how pieces then fell.</summary>
    public sealed class M3Cascade
    {
        public readonly List<(M3Cell cell, M3Piece piece)> Cleared = new List<(M3Cell, M3Piece)>();
        public readonly List<(M3Cell cell, M3Piece piece)> Created = new List<(M3Cell, M3Piece)>();
        public readonly List<(M3Cell cell, M3Special kind)> Triggered = new List<(M3Cell, M3Special)>();
        /// <summary>Ice blocks that were hit, with the layers left (0 = broken, the cell is free now).</summary>
        public readonly List<(M3Cell cell, int ice)> Ice = new List<(M3Cell, int)>();
        /// <summary>Locked pieces that were matched, with the locks left (0 = unlocked and cleared).</summary>
        public readonly List<(M3Cell cell, int locks)> Locks = new List<(M3Cell, int)>();
        public readonly List<M3Fall> Falls = new List<M3Fall>();
        public int Score;
    }

    /// <summary>Everything that happened after a swap (or a hammer hit), in order, for the view to animate.</summary>
    public sealed class M3Result
    {
        public bool Valid;
        public M3Cell A, B;
        public readonly List<M3Cascade> Cascades = new List<M3Cascade>();
        public bool Shuffled;
        public int Score;
    }

    /// <summary>The rules of one swap-and-match level.</summary>
    public sealed class M3Spec
    {
        public int Level, Rows = 8, Cols = 8, Types, Moves, Seed;
        public M3Goal Goal;
        public int TargetScore;
        public int[] CollectTypes = new int[0];
        public int[] CollectCounts = new int[0];
        public int IceCount, IceDouble, LockCount, LockDouble;
        public int Star2, Star3;

        public static M3Spec For(int level, int maxTypes)
        {
            level = Math.Max(1, level);
            var s = new M3Spec { Level = level, Seed = unchecked(level * 92821 + 7) };
            var rng = new Random(s.Seed);
            // 0 at level 1, 1 from level 60 on: every goal gets tighter along this curve.
            float d = Math.Min(level - 1, 59) / 59f;
            s.Types = Math.Min(Math.Max(3, maxTypes), level < 10 ? 5 : 6);
            s.Moves = 24 - (int)Math.Round(6 * d);
            // Points per move of a casual player (measured with the balance simulation).
            float ppm = s.Types == 5 ? 190f : 140f;

            switch (level % 3)
            {
                case 1:
                    s.Goal = M3Goal.Score;
                    s.TargetScore = Round(s.Moves * ppm * (0.7f + 0.45f * d));
                    break;
                case 2:
                    s.Goal = M3Goal.Collect;
                    int kinds = level >= 12 ? 3 : 2;
                    s.CollectTypes = new int[kinds];
                    s.CollectCounts = new int[kinds];
                    var pool = new List<int>();
                    for (int t = 0; t < s.Types; t++) pool.Add(t);
                    float rate = (1.6f + 1.2f * d) * (s.Types == 5 ? 1f : 0.9f);
                    for (int k = 0; k < kinds; k++)
                    {
                        int i = rng.Next(pool.Count);
                        s.CollectTypes[k] = pool[i];
                        pool.RemoveAt(i);
                        s.CollectCounts[k] = Math.Max(8, (int)Math.Round(s.Moves * rate / kinds));
                    }
                    break;
                default:
                    // Obstacle levels alternate: locks first (level 3, 9, 15...), ice blocks next (6, 12, 18...).
                    s.Moves += 4;
                    if (level < 30) s.Types = Math.Min(s.Types, 5);
                    if ((level / 3) % 2 == 1)
                    {
                        s.Goal = M3Goal.Lock;
                        s.Types = Math.Min(s.Types, 5); // locked pieces need lines through them: keep pictures fewer
                        s.LockCount = Math.Min(15, 8 + level / 8);
                        s.LockDouble = level >= 24 ? Math.Min(s.LockCount / 4, 1 + (level - 24) / 10) : 0;
                    }
                    else
                    {
                        s.Goal = M3Goal.Ice;
                        s.IceCount = Math.Min(16, 6 + level / 6);
                        s.IceDouble = level >= 18 ? Math.Min(s.IceCount / 3, 1 + (level - 18) / 6) : 0;
                    }
                    break;
            }
            ppm = s.Types == 5 ? 190f : 140f;
            int expected = (int)(s.Moves * ppm);
            s.Star2 = Round(expected * 1.15f);
            s.Star3 = Round(expected * 1.6f);
            if (s.Goal == M3Goal.Score)
            {
                s.Star2 = Math.Max(s.Star2, Round(s.TargetScore * 1.3f));
                s.Star3 = Math.Max(s.Star3, Round(s.TargetScore * 1.8f));
            }
            return s;
        }

        private static int Round(float v) => (int)Math.Round(v / 50f) * 50;
    }

    /// <summary>
    /// Swap two neighbouring pieces to line up 3 or more of the same picture. Pure game logic (no Unity), so it is
    /// unit-tested. Row 0 is the top row; pieces fall towards higher rows.
    /// Two obstacles:
    /// - Ice block: a cell with no piece. It never moves, pieces can't fall through it (they slide around it
    ///   diagonally) and it breaks when a piece right next to it is cleared (a thick block needs two hits).
    /// - Lock: a normal piece with a padlock. It can't be swapped and doesn't fall, but it still counts in lines;
    ///   matching it opens the lock (a double lock needs two matches) and clears the piece.
    /// </summary>
    public sealed class M3Board
    {
        public readonly int Rows, Cols, Types;
        private readonly M3Piece[,] cells;
        private readonly int[,] ice;
        private readonly int[,] locks;
        private readonly Random rng;

        public M3Board(int rows, int cols, int types, int seed)
        {
            Rows = rows;
            Cols = cols;
            Types = Math.Max(3, types);
            cells = new M3Piece[rows, cols];
            ice = new int[rows, cols];
            locks = new int[rows, cols];
            rng = new Random(seed);
        }

        public M3Piece this[int r, int c] => cells[r, c];
        public M3Piece this[M3Cell p] => cells[p.R, p.C];
        public int IceAt(int r, int c) => ice[r, c];
        public int LockAt(int r, int c) => locks[r, c];
        public bool InBounds(M3Cell p) => p.R >= 0 && p.C >= 0 && p.R < Rows && p.C < Cols;
        /// <summary>Ice blocks and locked pieces stay where they are.</summary>
        public bool IsFixed(int r, int c) => cells[r, c].IsBlock || locks[r, c] > 0;
        public bool IsFixed(M3Cell p) => IsFixed(p.R, p.C);

        public int IceLeft
        {
            get { int n = 0; foreach (var v in ice) if (v > 0) n++; return n; }
        }

        public int LockLeft
        {
            get { int n = 0; foreach (var v in locks) if (v > 0) n++; return n; }
        }

        /// <summary>Copy of the board with its own random refills (used to try a move without playing it).</summary>
        public M3Board Clone(int seed)
        {
            var b = new M3Board(Rows, Cols, Types, seed);
            Array.Copy(cells, b.cells, cells.Length);
            Array.Copy(ice, b.ice, ice.Length);
            Array.Copy(locks, b.locks, locks.Length);
            return b;
        }

        /// <summary>Testing aid: set a piece directly.</summary>
        public void Set(int r, int c, M3Piece p) => cells[r, c] = p;

        /// <summary>Testing aid: put an ice block (layers &gt; 0) or remove it (0).</summary>
        public void SetIce(int r, int c, int layers)
        {
            ice[r, c] = layers;
            cells[r, c] = layers > 0 ? M3Piece.Block : new M3Piece(rng.Next(Types));
        }

        /// <summary>Testing aid: lock the piece in a cell.</summary>
        public void SetLock(int r, int c, int layers) => locks[r, c] = layers;

        // ------------------------------------------------------------ setup

        /// <summary>Random start with no ready-made lines and at least one possible move.</summary>
        public void Fill()
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                    cells[r, c] = new M3Piece(SafeType(r, c));
                if (FindMove() != null) return;
            }
        }

        /// <summary>Turns cells into ice blocks (no piece). Never on the top row, and every row keeps at least
        /// three free cells so pieces can always find a way down.</summary>
        public void AddIce(int count, int doubles = 0)
        {
            int placed = 0;
            foreach (var s in ObstacleSpots(1))
            {
                if (placed >= count) break;
                if (!RowHasRoom(s.R)) continue;
                cells[s.R, s.C] = M3Piece.Block;
                ice[s.R, s.C] = placed < doubles ? 2 : 1;
                placed++;
            }
            EnsureMove();
        }

        /// <summary>Puts padlocks on pieces (they keep their picture).</summary>
        public void AddLocks(int count, int doubles = 0)
        {
            int placed = 0;
            foreach (var s in ObstacleSpots(0))
            {
                if (placed >= count) break;
                if (!RowHasRoom(s.R) || cells[s.R, s.C].IsBlock) continue;
                locks[s.R, s.C] = placed < doubles ? 2 : 1;
                placed++;
            }
            EnsureMove();
        }

        private bool RowHasRoom(int r)
        {
            int fixedCount = 0;
            for (int c = 0; c < Cols; c++) if (IsFixed(r, c)) fixedCount++;
            return fixedCount < Cols - 3;
        }

        /// <summary>Cells ordered by preference: around the middle of the board (a bit low).</summary>
        private List<M3Cell> ObstacleSpots(int fromRow)
        {
            var spots = new List<M3Cell>();
            for (int r = fromRow; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
                spots.Add(new M3Cell(r, c));
            var w = new double[Rows, Cols];
            foreach (var s in spots) w[s.R, s.C] = Weight(s);
            spots.Sort((a, b) => w[b.R, b.C].CompareTo(w[a.R, a.C]));
            return spots;
        }

        private void EnsureMove()
        {
            if (FindGroups().Count > 0 || FindMove() == null) Shuffle();
        }

        private double Weight(M3Cell p)
        {
            double centre = 1.0 - Math.Abs(p.C - (Cols - 1) / 2.0) / Cols;
            double low = 1.0 - Math.Abs(p.R - (Rows - 1) * 0.55) / Rows;
            return centre * 0.6 + low * 0.8 + rng.NextDouble() * 0.5;
        }

        private int SafeType(int r, int c)
        {
            for (int tries = 0; tries < 20; tries++)
            {
                int t = rng.Next(Types);
                bool h = c >= 2 && cells[r, c - 1].Type == t && cells[r, c - 2].Type == t;
                bool v = r >= 2 && cells[r - 1, c].Type == t && cells[r - 2, c].Type == t;
                if (!h && !v) return t;
            }
            return rng.Next(Types);
        }

        // ------------------------------------------------------------ moves

        /// <summary>A swap that does something, or null if there is none.</summary>
        public (M3Cell a, M3Cell b)? FindMove()
        {
            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
            {
                var a = new M3Cell(r, c);
                foreach (var b in new[] { new M3Cell(r, c + 1), new M3Cell(r + 1, c) })
                    if (InBounds(b) && IsUseful(a, b)) return (a, b);
            }
            return null;
        }

        public bool IsUseful(M3Cell a, M3Cell b)
        {
            if (!InBounds(a) || !InBounds(b) || !a.IsNextTo(b)) return false;
            var pa = this[a]; var pb = this[b];
            if (pa.IsEmpty || pb.IsEmpty || IsFixed(a) || IsFixed(b)) return false;
            if (pa.Special == M3Special.Rainbow || pb.Special == M3Special.Rainbow) return true;
            if (pa.Special != M3Special.None && pb.Special != M3Special.None) return true;
            Swap(a, b);
            bool ok = MakesLine(a) || MakesLine(b);
            Swap(a, b);
            return ok;
        }

        private void Swap(M3Cell a, M3Cell b) => (cells[a.R, a.C], cells[b.R, b.C]) = (cells[b.R, b.C], cells[a.R, a.C]);

        private bool MakesLine(M3Cell p)
        {
            int t = this[p].Type;
            if (t < 0) return false;
            int h = 1, v = 1;
            for (int c = p.C - 1; c >= 0 && cells[p.R, c].Type == t; c--) h++;
            for (int c = p.C + 1; c < Cols && cells[p.R, c].Type == t; c++) h++;
            for (int r = p.R - 1; r >= 0 && cells[r, p.C].Type == t; r--) v++;
            for (int r = p.R + 1; r < Rows && cells[r, p.C].Type == t; r++) v++;
            return h >= 3 || v >= 3;
        }

        /// <summary>Swap two neighbours and resolve everything. An invalid swap changes nothing.</summary>
        public M3Result Swap(M3Cell a, M3Cell b, int[] collected = null)
        {
            var result = new M3Result { A = a, B = b };
            if (!IsUseful(a, b)) return result;
            result.Valid = true;
            var pa = this[a]; var pb = this[b];
            Swap(a, b); // pa now at b, pb now at a

            var first = new M3Cascade();
            var clear = new HashSet<M3Cell>();
            var pending = new Queue<M3Cell>();
            bool special = false;

            if (pa.Special == M3Special.Rainbow || pb.Special == M3Special.Rainbow)
            {
                special = true;
                var rainbowAt = pa.Special == M3Special.Rainbow ? b : a;
                var other = pa.Special == M3Special.Rainbow ? pb : pa;
                var otherAt = pa.Special == M3Special.Rainbow ? a : b;
                clear.Add(rainbowAt);
                first.Triggered.Add((rainbowAt, M3Special.Rainbow));
                if (other.Special == M3Special.Rainbow)
                {
                    for (int r = 0; r < Rows; r++) for (int c = 0; c < Cols; c++) clear.Add(new M3Cell(r, c));
                }
                else
                {
                    int t = other.Type;
                    for (int r = 0; r < Rows; r++)
                    for (int c = 0; c < Cols; c++)
                    {
                        if (cells[r, c].Type != t) continue;
                        var p = new M3Cell(r, c);
                        // Rainbow + line/bomb: every piece of that picture becomes that special and goes off.
                        if (other.Special == M3Special.LineH || other.Special == M3Special.LineV)
                            cells[r, c].Special = rng.Next(2) == 0 ? M3Special.LineH : M3Special.LineV;
                        else if (other.Special == M3Special.Bomb) cells[r, c].Special = M3Special.Bomb;
                        clear.Add(p);
                        if (cells[r, c].Special != M3Special.None) pending.Enqueue(p);
                    }
                    clear.Add(otherAt);
                }
            }
            else if (pa.Special != M3Special.None && pb.Special != M3Special.None)
            {
                special = true;
                // Two specials together make a bigger blast centred on where the swap landed.
                var centre = b;
                bool bombA = pa.Special == M3Special.Bomb, bombB = pb.Special == M3Special.Bomb;
                cells[a.R, a.C].Special = M3Special.None;
                cells[b.R, b.C].Special = M3Special.None;
                clear.Add(a); clear.Add(b);
                if (bombA && bombB)
                {
                    AddArea(clear, centre, 2);
                    first.Triggered.Add((centre, M3Special.Bomb));
                }
                else if (bombA || bombB)
                {
                    for (int d = -1; d <= 1; d++) { AddRow(clear, centre.R + d); AddCol(clear, centre.C + d); }
                    first.Triggered.Add((centre, M3Special.Bomb));
                    first.Triggered.Add((centre, M3Special.LineH));
                    first.Triggered.Add((centre, M3Special.LineV));
                }
                else
                {
                    AddRow(clear, centre.R);
                    AddCol(clear, centre.C);
                    first.Triggered.Add((centre, M3Special.LineH));
                    first.Triggered.Add((centre, M3Special.LineV));
                }
                foreach (var p in clear) if (!p.Equals(a) && !p.Equals(b) && this[p].Special != M3Special.None) pending.Enqueue(p);
            }

            int wave = 1;
            if (special)
            {
                Explode(first, clear, pending);
                FinishWave(first, clear, wave, collected);
                result.Cascades.Add(first);
                wave++;
            }
            Resolve(result, wave, collected, special ? (M3Cell?)null : b, special ? (M3Cell?)null : a);
            return result;
        }

        /// <summary>Hammer: break one piece (and set off its special).</summary>
        public M3Result Smash(M3Cell p, int[] collected = null)
        {
            var result = new M3Result { A = p, B = p };
            if (!InBounds(p) || this[p].IsEmpty) return result;
            result.Valid = true;
            var first = new M3Cascade();
            var clear = new HashSet<M3Cell> { p };
            var pending = new Queue<M3Cell>();
            if (this[p].Special != M3Special.None) pending.Enqueue(p);
            if (this[p].Special == M3Special.Rainbow)
            {
                int t = MostCommonType();
                for (int r = 0; r < Rows; r++) for (int c = 0; c < Cols; c++) if (cells[r, c].Type == t) clear.Add(new M3Cell(r, c));
            }
            Explode(first, clear, pending);
            FinishWave(first, clear, 1, collected);
            result.Cascades.Add(first);
            Resolve(result, 2, collected, null, null);
            return result;
        }

        /// <summary>Clear lines wave after wave until the board is still, then make sure a move exists.</summary>
        private void Resolve(M3Result result, int wave, int[] collected, M3Cell? swapA, M3Cell? swapB)
        {
            for (int guard = 0; guard < 60; guard++)
            {
                var groups = FindGroups();
                if (groups.Count == 0) break;
                var cascade = new M3Cascade();
                var clear = new HashSet<M3Cell>();
                var pending = new Queue<M3Cell>();
                var keep = new Dictionary<M3Cell, M3Piece>();
                foreach (var g in groups)
                {
                    foreach (var p in g.Cells)
                    {
                        clear.Add(p);
                        if (this[p].Special != M3Special.None) pending.Enqueue(p);
                    }
                    var made = SpecialFor(g);
                    if (made == M3Special.None) continue;
                    // The new special appears where the player moved, if that cell is part of the line.
                    M3Cell at = g.Cells[g.Cells.Count / 2];
                    if (swapA.HasValue && g.Cells.Contains(swapA.Value)) at = swapA.Value;
                    else if (swapB.HasValue && g.Cells.Contains(swapB.Value)) at = swapB.Value;
                    if (keep.ContainsKey(at)) continue;
                    keep[at] = new M3Piece(made == M3Special.Rainbow ? -1 : g.Type, made);
                    cascade.Score += made == M3Special.Rainbow ? 200 : made == M3Special.Bomb ? 120 : 80;
                }
                Explode(cascade, clear, pending);
                foreach (var kv in keep)
                {
                    // A special that was itself blown up in this wave still forms (it is placed after the clear).
                    clear.Remove(kv.Key);
                    cascade.Created.Add((kv.Key, kv.Value));
                }
                FinishWave(cascade, clear, wave, collected, keep);
                result.Cascades.Add(cascade);
                wave++;
                swapA = swapB = null;
            }
            foreach (var c in result.Cascades) result.Score += c.Score;
            if (FindMove() == null)
            {
                Shuffle();
                result.Shuffled = true;
            }
        }

        /// <summary>Set off every special in the queue, adding what it destroys (and chaining into other specials).</summary>
        private void Explode(M3Cascade cascade, HashSet<M3Cell> clear, Queue<M3Cell> pending)
        {
            var done = new HashSet<M3Cell>();
            while (pending.Count > 0)
            {
                var p = pending.Dequeue();
                if (!done.Add(p)) continue;
                var kind = this[p].Special;
                if (kind == M3Special.None) continue;
                cascade.Triggered.Add((p, kind));
                var hit = new HashSet<M3Cell>();
                switch (kind)
                {
                    case M3Special.LineH: AddRow(hit, p.R); break;
                    case M3Special.LineV: AddCol(hit, p.C); break;
                    case M3Special.Bomb: AddArea(hit, p, 1); break;
                    case M3Special.Rainbow:
                        int t = MostCommonType();
                        for (int r = 0; r < Rows; r++) for (int c = 0; c < Cols; c++) if (cells[r, c].Type == t) hit.Add(new M3Cell(r, c));
                        break;
                }
                foreach (var h in hit)
                {
                    clear.Add(h);
                    if (!done.Contains(h) && this[h].Special != M3Special.None) pending.Enqueue(h);
                }
            }
        }

        private void FinishWave(M3Cascade cascade, HashSet<M3Cell> clear, int wave, int[] collected, Dictionary<M3Cell, M3Piece> keep = null)
        {
            var hitIce = new HashSet<M3Cell>();
            foreach (var p in clear)
            {
                var piece = this[p];
                if (piece.IsEmpty) continue;
                if (piece.IsBlock) { hitIce.Add(p); continue; } // a blast reached the block itself
                if (locks[p.R, p.C] > 0)
                {
                    locks[p.R, p.C]--;
                    cascade.Locks.Add((p, locks[p.R, p.C]));
                    cascade.Score += 40;
                    if (locks[p.R, p.C] > 0)
                    {
                        // A double lock: the piece stays with one lock left (a special on it has already gone off).
                        cells[p.R, p.C].Special = M3Special.None;
                        continue;
                    }
                }
                cascade.Cleared.Add((p, piece));
                if (collected != null && piece.Type >= 0 && piece.Type < collected.Length) collected[piece.Type]++;
                cells[p.R, p.C] = M3Piece.Empty;
                AddIceNeighbours(p, hitIce);
            }
            if (keep != null)
                foreach (var kv in keep)
                {
                    // The cell that turns into a special was matched too: it cracks ice next to it, and if it was
                    // locked the new special breaks free of every lock (a special must never be stuck).
                    if (locks[kv.Key.R, kv.Key.C] > 0)
                    {
                        locks[kv.Key.R, kv.Key.C] = 0;
                        cascade.Locks.Add((kv.Key, 0));
                    }
                    AddIceNeighbours(kv.Key, hitIce);
                    if (collected != null && kv.Value.Type >= 0 && kv.Value.Type < collected.Length) collected[kv.Value.Type]++;
                    cells[kv.Key.R, kv.Key.C] = kv.Value;
                }
            // Each ice block takes at most one hit per wave, however many pieces next to it were cleared.
            foreach (var p in hitIce)
            {
                if (ice[p.R, p.C] <= 0) continue;
                ice[p.R, p.C]--;
                cascade.Ice.Add((p, ice[p.R, p.C]));
                cascade.Score += 40;
                if (ice[p.R, p.C] == 0) cells[p.R, p.C] = M3Piece.Empty;
            }
            cascade.Score += cascade.Cleared.Count * 20 * Math.Min(wave, 6);
            Gravity(cascade);
        }

        private void AddIceNeighbours(M3Cell p, HashSet<M3Cell> hit)
        {
            foreach (var n in new[] { new M3Cell(p.R + 1, p.C), new M3Cell(p.R - 1, p.C), new M3Cell(p.R, p.C + 1), new M3Cell(p.R, p.C - 1) })
                if (InBounds(n) && cells[n.R, n.C].IsBlock) hit.Add(n);
        }

        /// <summary>
        /// Pieces fall straight down; ice blocks and locked pieces stay put. A free cell right under a fixed one is
        /// filled by a piece sliding in diagonally from the column next to it. New pieces drop in at the top.
        /// </summary>
        private void Gravity(M3Cascade cascade)
        {
            // Where each piece started this wave (spawned pieces start above the board).
            var origin = new M3Cell?[Rows, Cols];
            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
                if (!cells[r, c].IsEmpty && !IsFixed(r, c)) origin[r, c] = new M3Cell(r, c);
            var spawned = new int[Cols];

            for (int guard = 0; guard < Rows * Cols * 4; guard++)
            {
                bool changed = false;
                // 1) straight falls and new pieces, bottom-up
                for (int c = 0; c < Cols; c++)
                for (int r = Rows - 1; r >= 0; r--)
                {
                    if (!cells[r, c].IsEmpty) continue;
                    if (r == 0)
                    {
                        spawned[c]++;
                        cells[0, c] = new M3Piece(rng.Next(Types));
                        origin[0, c] = new M3Cell(-spawned[c], c);
                        changed = true;
                    }
                    else if (Movable(r - 1, c))
                    {
                        Move(r - 1, c, r, c, origin);
                        changed = true;
                    }
                }
                if (changed) continue;
                // 2) nothing falls straight any more: fill holes under fixed cells diagonally
                for (int r = Rows - 1; r >= 1 && !changed; r--)
                for (int c = 0; c < Cols && !changed; c++)
                {
                    if (!cells[r, c].IsEmpty) continue;
                    foreach (int dc in new[] { -1, 1 })
                    {
                        int sc = c + dc;
                        if (sc < 0 || sc >= Cols || !Movable(r - 1, sc)) continue;
                        Move(r - 1, sc, r, c, origin);
                        changed = true;
                        break;
                    }
                }
                if (!changed) break;
            }

            // Safety net: a hole nothing can reach gets a fresh piece in place.
            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
                if (cells[r, c].IsEmpty)
                {
                    spawned[c]++;
                    cells[r, c] = new M3Piece(rng.Next(Types));
                    origin[r, c] = new M3Cell(-spawned[c], c);
                }

            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
            {
                var o = origin[r, c];
                if (o == null || (o.Value.R == r && o.Value.C == c)) continue;
                cascade.Falls.Add(new M3Fall { From = o.Value, To = new M3Cell(r, c), Piece = cells[r, c] });
            }
        }

        private bool Movable(int r, int c) => !cells[r, c].IsEmpty && !IsFixed(r, c);

        private void Move(int fr, int fc, int tr, int tc, M3Cell?[,] origin)
        {
            cells[tr, tc] = cells[fr, fc];
            cells[fr, fc] = M3Piece.Empty;
            origin[tr, tc] = origin[fr, fc];
            origin[fr, fc] = null;
        }

        private sealed class Group
        {
            public int Type;
            public readonly List<M3Cell> Cells = new List<M3Cell>();
            public int LongestH, LongestV;
        }

        private List<Group> FindGroups()
        {
            var inH = new int[Rows, Cols];
            var inV = new int[Rows, Cols];
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols;)
                {
                    int t = cells[r, c].Type, e = c + 1;
                    while (e < Cols && t >= 0 && cells[r, e].Type == t) e++;
                    if (t >= 0 && e - c >= 3) for (int k = c; k < e; k++) inH[r, k] = e - c;
                    c = e;
                }
            for (int c = 0; c < Cols; c++)
                for (int r = 0; r < Rows;)
                {
                    int t = cells[r, c].Type, e = r + 1;
                    while (e < Rows && t >= 0 && cells[e, c].Type == t) e++;
                    if (t >= 0 && e - r >= 3) for (int k = r; k < e; k++) inV[k, c] = e - r;
                    r = e;
                }

            // Join touching run cells of the same picture into groups (L and T shapes become one group).
            var groups = new List<Group>();
            var seen = new bool[Rows, Cols];
            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
            {
                if (seen[r, c] || (inH[r, c] == 0 && inV[r, c] == 0)) continue;
                var g = new Group { Type = cells[r, c].Type };
                var stack = new Stack<M3Cell>();
                stack.Push(new M3Cell(r, c));
                seen[r, c] = true;
                while (stack.Count > 0)
                {
                    var p = stack.Pop();
                    g.Cells.Add(p);
                    g.LongestH = Math.Max(g.LongestH, inH[p.R, p.C]);
                    g.LongestV = Math.Max(g.LongestV, inV[p.R, p.C]);
                    foreach (var n in new[] { new M3Cell(p.R + 1, p.C), new M3Cell(p.R - 1, p.C), new M3Cell(p.R, p.C + 1), new M3Cell(p.R, p.C - 1) })
                    {
                        if (!InBounds(n) || seen[n.R, n.C] || cells[n.R, n.C].Type != g.Type) continue;
                        if (inH[n.R, n.C] == 0 && inV[n.R, n.C] == 0) continue;
                        seen[n.R, n.C] = true;
                        stack.Push(n);
                    }
                }
                g.Cells.Sort((x, y) => x.R != y.R ? x.R.CompareTo(y.R) : x.C.CompareTo(y.C));
                groups.Add(g);
            }
            return groups;
        }

        private static M3Special SpecialFor(Group g)
        {
            if (g.LongestH >= 5 || g.LongestV >= 5) return M3Special.Rainbow;
            if (g.LongestH >= 3 && g.LongestV >= 3) return M3Special.Bomb;
            if (g.LongestH == 4) return M3Special.LineH;
            if (g.LongestV == 4) return M3Special.LineV;
            return M3Special.None;
        }

        private void AddRow(HashSet<M3Cell> set, int r) { if (r < 0 || r >= Rows) return; for (int c = 0; c < Cols; c++) set.Add(new M3Cell(r, c)); }
        private void AddCol(HashSet<M3Cell> set, int c) { if (c < 0 || c >= Cols) return; for (int r = 0; r < Rows; r++) set.Add(new M3Cell(r, c)); }

        private void AddArea(HashSet<M3Cell> set, M3Cell p, int radius)
        {
            for (int r = p.R - radius; r <= p.R + radius; r++)
            for (int c = p.C - radius; c <= p.C + radius; c++)
                if (InBounds(new M3Cell(r, c))) set.Add(new M3Cell(r, c));
        }

        private int MostCommonType()
        {
            var count = new int[Types];
            foreach (var p in cells) if (p.Type >= 0 && p.Type < Types) count[p.Type]++;
            int best = 0;
            for (int t = 1; t < Types; t++) if (count[t] > count[best]) best = t;
            return best;
        }

        /// <summary>Rearrange the free pieces (specials kept; ice and locked pieces stay) until there is a move
        /// and no ready-made line.</summary>
        public void Shuffle()
        {
            var spots = new List<M3Cell>();
            var all = new List<M3Piece>();
            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
                if (!IsFixed(r, c)) { spots.Add(new M3Cell(r, c)); all.Add(cells[r, c]); }
            for (int attempt = 0; attempt < 300; attempt++)
            {
                for (int i = all.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (all[i], all[j]) = (all[j], all[i]);
                }
                if (attempt >= 150) // still stuck: new pictures for the free cells
                    for (int i = 0; i < all.Count; i++) if (all[i].Special == M3Special.None) all[i] = new M3Piece(rng.Next(Types));
                for (int i = 0; i < spots.Count; i++) cells[spots[i].R, spots[i].C] = all[i];
                if (FindGroups().Count == 0 && FindMove() != null) return;
            }
        }
    }
}
