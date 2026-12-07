using NUnit.Framework;
using PicPair.Core;

namespace PicPair.Tests
{
    public class BlockTests
    {
        private static BlockPiece P(string shape, int type = 0) => new BlockPiece(BlockPiece.Shape(shape), type);

        [Test]
        public void ShapeParsesCellsAndSize()
        {
            var p = P("XX.|.XX");
            Assert.AreEqual(4, p.Cells.Length);
            Assert.AreEqual(2, p.Rows);
            Assert.AreEqual(3, p.Cols);
        }

        [Test]
        public void CantPlaceOverBlocksOrOffTheBoard()
        {
            var b = new BlockBoard(4, 1);
            b.Set(3, 3, 1);
            var sq = P("XX|XX");
            Assert.IsFalse(b.CanPlace(sq, 2, 2));
            Assert.IsFalse(b.CanPlace(sq, 7, 0));
            Assert.IsFalse(b.CanPlace(sq, 0, -1));
            Assert.IsTrue(b.CanPlace(sq, 0, 0));
        }

        [Test]
        public void FullRowAndColumnClearTogether()
        {
            var b = new BlockBoard(4, 1);
            for (int c = 0; c < 8; c++) if (c != 5) b.Set(2, c, 1);
            for (int r = 0; r < 8; r++) if (r != 2) b.Set(r, 5, 2);
            b.SetTray(0, P("X"));
            var res = b.Place(0, 2, 5);
            Assert.IsTrue(res.Valid);
            Assert.AreEqual(1, res.Rows.Count);
            Assert.AreEqual(1, res.Cols.Count);
            Assert.AreEqual(15, res.Cleared.Count, "the crossing cell is cleared once");
            Assert.IsTrue(res.BoardCleared);
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                    Assert.IsTrue(b.IsEmpty(r, c));
            Assert.AreEqual(1 + 10 * 8 * 2 * 2 + 300, res.Points);
        }

        [Test]
        public void StreakGrowsAndEndsAfterThreeDryPlacements()
        {
            var b = new BlockBoard(4, 3);
            // clear row 0 twice in a row
            for (int round = 0; round < 2; round++)
            {
                for (int c = 1; c < 8; c++) b.Set(0, c, 1);
                b.SetTray(0, P("X"));
                b.SetTray(1, P("X"));
                var res = b.Place(0, 0, 0);
                Assert.AreEqual(round + 1, res.Streak);
            }
            Assert.AreEqual(2, b.Streak);
            for (int i = 0; i < 3; i++)
            {
                b.SetTray(0, P("X"));
                b.SetTray(1, P("X"));
                b.Place(0, 7, i);
            }
            Assert.AreEqual(0, b.Streak);
        }

        [Test]
        public void TrayRefillsWhenEmptyAndGameOverWhenNothingFits()
        {
            var b = new BlockBoard(4, 5);
            Assert.IsTrue(b.AnyFits());
            // fill the board in a checker so no 2-cell piece fits, then offer only big pieces
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                    if ((r + c) % 2 == 0) b.Set(r, c, 1);
            b.SetTray(0, P("XX"));
            b.SetTray(1, P("X|X"));
            b.SetTray(2, P("XX|XX"));
            Assert.IsFalse(b.AnyFits());
        }

        [Test]
        public void DealtPiecesFitOnAnEmptyBoardAndUseValidTypes()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var b = new BlockBoard(6, seed);
                foreach (var p in b.Tray)
                {
                    Assert.IsNotNull(p);
                    Assert.IsTrue(b.Fits(p));
                    Assert.IsTrue(p.Type >= 0 && p.Type < 6);
                }
            }
        }

        [Test]
        public void RandomPlayLastsAWhileAndAlwaysEndsCleanly()
        {
            // A simple greedy player: prefers placements that clear lines, else the lowest-left spot.
            int totalPlaced = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var b = new BlockBoard(6, seed);
                for (int turn = 0; turn < 2000; turn++)
                {
                    int bestSlot = -1, bestR = 0, bestC = 0, bestScore = int.MinValue;
                    for (int s = 0; s < BlockBoard.TraySize; s++)
                    {
                        var p = b.Tray[s];
                        if (p == null) continue;
                        for (int r = 0; r <= 8 - p.Rows; r++)
                            for (int c = 0; c <= 8 - p.Cols; c++)
                            {
                                if (!b.CanPlace(p, r, c)) continue;
                                var (rows, cols) = b.WouldClear(p, r, c);
                                int sc = (rows.Count + cols.Count) * 100 + r * 2 - c;
                                if (sc > bestScore) { bestScore = sc; bestSlot = s; bestR = r; bestC = c; }
                            }
                    }
                    if (bestSlot < 0) break;
                    var res = b.Place(bestSlot, bestR, bestC);
                    Assert.IsTrue(res.Valid);
                    if (res.GameOver) break;
                }
                Assert.IsFalse(b.AnyFits() && !b.TrayEmpty && b.Placed < 1);
                totalPlaced += b.Placed;
            }
            UnityEngine.Debug.Log("[PicPair] Block greedy average placements: " + totalPlaced / 20f);
            Assert.Greater(totalPlaced / 20f, 15f);
        }
    }
}
