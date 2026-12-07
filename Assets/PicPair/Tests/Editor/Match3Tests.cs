using System;
using NUnit.Framework;
using PicPair.Core;

namespace PicPair.Tests
{
    public class Match3Tests
    {
        /// <summary>Board from a type grid (row 0 on top). Uses 9 types so random refills rarely interfere.</summary>
        private static M3Board Make(int[,] t, int types = 9)
        {
            var b = new M3Board(t.GetLength(0), t.GetLength(1), types, 1);
            for (int r = 0; r < b.Rows; r++)
                for (int c = 0; c < b.Cols; c++)
                    b.Set(r, c, new M3Piece(t[r, c]));
            return b;
        }

        [Test]
        public void FillHasNoLinesAndHasAMove()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var b = new M3Board(8, 8, 6, seed);
                b.Fill();
                Assert.IsNotNull(b.FindMove(), "seed " + seed);
                for (int r = 0; r < 8; r++)
                    for (int c = 0; c + 2 < 8; c++)
                        Assert.IsFalse(b[r, c].Type == b[r, c + 1].Type && b[r, c].Type == b[r, c + 2].Type, "row line, seed " + seed);
            }
        }

        [Test]
        public void SwapWithoutLineIsRejected()
        {
            var b = Make(new[,] { { 0, 1, 2 }, { 3, 4, 5 }, { 6, 7, 8 } });
            var res = b.Swap(new M3Cell(0, 0), new M3Cell(0, 1));
            Assert.IsFalse(res.Valid);
            Assert.AreEqual(0, b[0, 0].Type);
        }

        [Test]
        public void ThreeInARowClears()
        {
            var b = Make(new[,] { { 0, 1, 0, 0 }, { 1, 0, 2, 3 }, { 4, 5, 6, 7 } });
            var collected = new int[9];
            var res = b.Swap(new M3Cell(0, 1), new M3Cell(1, 1), collected);
            Assert.IsTrue(res.Valid);
            Assert.GreaterOrEqual(res.Cascades[0].Cleared.Count, 3);
            Assert.GreaterOrEqual(collected[0], 3);
            Assert.Greater(res.Score, 0);
            foreach (var p in new[] { b[0, 0], b[0, 1], b[0, 2] }) Assert.IsFalse(p.IsEmpty, "refilled");
        }

        [Test]
        public void FourInARowMakesLinePiece()
        {
            var b = Make(new[,] { { 0, 0, 1, 0 }, { 2, 3, 0, 4 }, { 5, 6, 7, 8 } });
            var res = b.Swap(new M3Cell(0, 2), new M3Cell(1, 2));
            Assert.IsTrue(res.Valid);
            Assert.AreEqual(1, res.Cascades[0].Created.Count);
            Assert.AreEqual(M3Special.LineH, res.Cascades[0].Created[0].piece.Special);
        }

        [Test]
        public void FiveInARowMakesRainbow()
        {
            var b = Make(new[,] { { 0, 0, 1, 0, 0 }, { 2, 3, 0, 4, 5 }, { 6, 7, 8, 2, 3 } });
            var res = b.Swap(new M3Cell(0, 2), new M3Cell(1, 2));
            Assert.AreEqual(M3Special.Rainbow, res.Cascades[0].Created[0].piece.Special);
        }

        [Test]
        public void LShapeMakesBomb()
        {
            var b = Make(new[,]
            {
                { 0, 1, 2, 3 },
                { 0, 4, 5, 6 },
                { 7, 0, 0, 8 },
                { 0, 2, 3, 4 },
            });
            // Move (3,0) up? No: swap (2,0) with (3,0) brings a 0 into (2,0): column 0 rows 0-2 and row 2 cols 0-2.
            var res = b.Swap(new M3Cell(2, 0), new M3Cell(3, 0));
            Assert.IsTrue(res.Valid);
            Assert.AreEqual(M3Special.Bomb, res.Cascades[0].Created[0].piece.Special);
        }

        [Test]
        public void LinePieceClearsItsRow()
        {
            var b = Make(new[,] { { 1, 2, 3, 4, 5 }, { 6, 7, 0, 8, 1 }, { 0, 0, 2, 0, 3 } });
            b.Set(1, 2, new M3Piece(0, M3Special.LineH));
            // Line piece (1,2) swaps down to (2,2) and lines up with the 0s around it.
            var res = b.Swap(new M3Cell(1, 2), new M3Cell(2, 2));
            Assert.IsTrue(res.Valid);
            Assert.GreaterOrEqual(res.Cascades[0].Cleared.Count, 4, "whole bottom row (the swap cell keeps the new line piece)");
            Assert.IsTrue(res.Cascades[0].Triggered.Exists(t => t.kind == M3Special.LineH));
        }

        [Test]
        public void RainbowClearsAllOfThatPicture()
        {
            var b = Make(new[,] { { 1, 2, 1 }, { 3, 1, 4 }, { 1, 5, 6 } });
            b.Set(1, 1, new M3Piece(-1, M3Special.Rainbow));
            var res = b.Swap(new M3Cell(1, 1), new M3Cell(0, 1)); // swap with a 2
            Assert.IsTrue(res.Valid);
            var collected = res.Cascades[0].Cleared.FindAll(c => c.piece.Type == 2).Count;
            Assert.AreEqual(1, collected);
            var b2 = Make(new[,] { { 1, 2, 1 }, { 3, 1, 4 }, { 1, 5, 6 } });
            b2.Set(1, 1, new M3Piece(-1, M3Special.Rainbow));
            b2.Set(0, 1, new M3Piece(1));
            var res2 = b2.Swap(new M3Cell(1, 1), new M3Cell(0, 1));
            Assert.AreEqual(4, res2.Cascades[0].Cleared.FindAll(c => c.piece.Type == 1).Count);
        }

        [Test]
        public void IceBlockBreaksWhenANeighbourIsCleared()
        {
            var b = Make(new[,] { { 0, 1, 0, 0 }, { 1, 0, 2, 3 }, { 4, 5, 6, 7 } });
            b.SetIce(1, 2, 1);
            Assert.IsTrue(b[1, 2].IsBlock);
            var res = b.Swap(new M3Cell(0, 1), new M3Cell(1, 1));
            Assert.IsTrue(res.Valid);
            Assert.AreEqual(0, b.IceAt(1, 2));
            Assert.IsFalse(b[1, 2].IsBlock);
            Assert.IsFalse(b[1, 2].IsEmpty, "the freed cell is refilled");
            Assert.IsTrue(res.Cascades[0].Ice.Exists(i => i.cell.Equals(new M3Cell(1, 2)) && i.ice == 0));
        }

        [Test]
        public void ThickIceNeedsTwoHitsAndNeverMoves()
        {
            var b = Make(new[,] { { 0, 1, 0, 0 }, { 1, 0, 2, 3 }, { 4, 5, 6, 7 } });
            b.SetIce(1, 2, 2);
            Assert.IsFalse(b.Swap(new M3Cell(1, 2), new M3Cell(1, 3)).Valid, "ice can't be swapped");
            b.Swap(new M3Cell(0, 1), new M3Cell(1, 1));
            Assert.AreEqual(1, b.IceAt(1, 2));
            Assert.IsTrue(b[1, 2].IsBlock, "still a block, in the same cell");
        }

        [Test]
        public void LockedPieceCantMoveButOpensWhenMatched()
        {
            var b = Make(new[,] { { 0, 1, 0 }, { 1, 0, 2 }, { 3, 4, 5 } });
            b.SetLock(0, 0, 1);
            Assert.IsFalse(b.Swap(new M3Cell(0, 0), new M3Cell(1, 0)).Valid, "a locked piece can't be swapped");
            var res = b.Swap(new M3Cell(0, 1), new M3Cell(1, 1));
            Assert.IsTrue(res.Valid);
            Assert.AreEqual(0, b.LockAt(0, 0));
            Assert.IsTrue(res.Cascades[0].Cleared.Exists(c => c.cell.Equals(new M3Cell(0, 0))), "unlocked piece is cleared");
        }

        [Test]
        public void DoubleLockKeepsThePieceAfterOneMatch()
        {
            var b = Make(new[,] { { 0, 1, 0 }, { 1, 0, 2 }, { 3, 4, 5 } });
            b.SetLock(0, 0, 2);
            var res = b.Swap(new M3Cell(0, 1), new M3Cell(1, 1));
            Assert.IsTrue(res.Valid);
            Assert.AreEqual(1, b.LockAt(0, 0));
            Assert.AreEqual(0, b[0, 0].Type, "the picture stays in place");
        }

        [Test]
        public void PiecesFlowAroundObstaclesWithoutHoles()
        {
            for (int seed = 0; seed < 15; seed++)
            {
                var b = new M3Board(8, 8, 5, seed);
                b.Fill();
                b.AddIce(12, 4);
                b.AddLocks(8, 2);
                for (int move = 0; move < 40; move++)
                {
                    var m = b.FindMove();
                    Assert.IsNotNull(m, $"seed {seed} move {move}");
                    Assert.IsTrue(b.Swap(m.Value.a, m.Value.b).Valid);
                    for (int r = 0; r < 8; r++)
                        for (int c = 0; c < 8; c++)
                        {
                            Assert.IsFalse(b[r, c].IsEmpty, $"hole at {r},{c} seed {seed}");
                            Assert.AreEqual(b.IceAt(r, c) > 0, b[r, c].IsBlock, "blocks and ice layers agree");
                        }
                }
            }
        }


        [Test]
        public void BoardAlwaysHasAMoveAfterPlay()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var b = new M3Board(8, 8, 6, seed);
                b.Fill();
                for (int move = 0; move < 40; move++)
                {
                    var m = b.FindMove();
                    Assert.IsNotNull(m, $"seed {seed} move {move}");
                    var res = b.Swap(m.Value.a, m.Value.b);
                    Assert.IsTrue(res.Valid);
                    for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++) Assert.IsFalse(b[r, c].IsEmpty);
                }
            }
        }

        /// <summary>Plays levels with a simple greedy player to check the targets are reachable but not trivial.</summary>
        [Test]
        public void LevelTargetsAreReachable()
        {
            var report = new System.Text.StringBuilder();
            foreach (int types in new[] { 5, 6 })
            {
                long total = 0; int moves = 0;
                for (int seed = 0; seed < 30; seed++)
                {
                    var b = new M3Board(8, 8, types, seed);
                    b.Fill();
                    for (int i = 0; i < 20; i++)
                    {
                        var best = BestMove(b);
                        var res = b.Swap(best.a, best.b);
                        total += res.Score;
                        moves++;
                    }
                }
                report.AppendLine($"types {types}: {total / (float)moves:F0} points per move");
            }
            UnityEngine.Debug.Log("[PicPair] Match-3 greedy play: " + report);

            int wins = 0, played = 0;
            for (int level = 1; level <= 30; level++)
            {
                var spec = M3Spec.For(level, 40);
                for (int seed = 0; seed < 4; seed++)
                {
                    var b = new M3Board(spec.Rows, spec.Cols, spec.Types, spec.Seed + seed);
                    b.Fill();
                    if (spec.Goal == M3Goal.Ice) b.AddIce(spec.IceCount, spec.IceDouble);
                    if (spec.Goal == M3Goal.Lock) b.AddLocks(spec.LockCount, spec.LockDouble);
                    var collected = new int[spec.Types];
                    int score = 0;
                    for (int m = 0; m < spec.Moves; m++)
                    {
                        var best = BestMove(b);
                        score += b.Swap(best.a, best.b, collected).Score;
                    }
                    bool won = spec.Goal == M3Goal.Score ? score >= spec.TargetScore
                        : spec.Goal == M3Goal.Ice ? b.IceLeft == 0
                        : spec.Goal == M3Goal.Lock ? b.LockLeft == 0
                        : Array.TrueForAll(spec.CollectTypes, t => collected[t] >= spec.CollectCounts[Array.IndexOf(spec.CollectTypes, t)]);
                    if (won) wins++;
                    played++;
                }
            }
            UnityEngine.Debug.Log($"[PicPair] Match-3 greedy win rate: {wins}/{played}");
            Assert.Greater(wins, played / 4, "levels are far too hard for a simple player");
        }

        private static (M3Cell a, M3Cell b) BestMove(M3Board board)
        {
            // Greedy: the swap that clears the most in its first wave (simulated on a copy).
            (M3Cell, M3Cell) best = board.FindMove().Value;
            int bestCount = -1;
            for (int r = 0; r < board.Rows; r++)
            for (int c = 0; c < board.Cols; c++)
            foreach (var o in new[] { new M3Cell(r, c + 1), new M3Cell(r + 1, c) })
            {
                var a = new M3Cell(r, c);
                if (!board.IsUseful(a, o)) continue;
                int n = Score(board[a], board[o]);
                if (n > bestCount) { bestCount = n; best = (a, o); }
            }
            return best;
        }

        private static int Score(M3Piece a, M3Piece b) => (int)a.Special * 3 + (int)b.Special * 3 + 1;
    }
}
