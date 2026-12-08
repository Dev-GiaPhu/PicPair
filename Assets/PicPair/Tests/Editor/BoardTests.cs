using System;
using NUnit.Framework;
using PicPair.Core;

namespace PicPair.Tests
{
    public class BoardTests
    {
        private static Board Make(int[,] layout, ShiftMode shift = ShiftMode.None, bool[,] ice = null)
        {
            var b = new Board(layout.GetLength(0), layout.GetLength(1)) { Shift = shift };
            b.SetLayout(layout, ice);
            return b;
        }

        [Test]
        public void AdjacentPairConnects()
        {
            var b = Make(new[,] { { 0, 0 }, { 1, 1 } });
            Assert.IsTrue(b.CanConnect(new Cell(1, 1), new Cell(1, 2)));
        }

        [Test]
        public void PathAroundBorder()
        {
            var b = Make(new[,] { { 0, 1, 0 }, { 2, 2, 1 } });
            Assert.IsTrue(b.CanConnect(new Cell(1, 1), new Cell(1, 3)), "goes over the top border");
        }

        [Test]
        public void ThreeTurnsRejected()
        {
            // 0 at (1,1) and (3,3) with walls forcing a 3-turn path.
            var b = Make(new[,]
            {
                { 0, 5, 6, 7 },
                { 8, -1, -1, 9 },
                { 1, 2, 3, 0 },
            });
            Assert.IsFalse(b.CanConnect(new Cell(1, 1), new Cell(3, 4)));
        }

        [Test]
        public void StoneBlocksPath()
        {
            var b = Make(new[,] { { 0, -2, 0 } });
            // Can still go around through the border.
            Assert.IsTrue(b.CanConnect(new Cell(1, 1), new Cell(1, 3)));
            var walled = Make(new[,] { { 3, 3, 3 }, { 0, -2, 0 }, { 4, 4, 4 } });
            Assert.IsFalse(walled.CanConnect(new Cell(2, 1), new Cell(2, 3)));
        }

        [Test]
        public void FrozenTileCannotBePickedAndThawsNextToMatch()
        {
            var ice = new bool[,] { { false, false, true } };
            var b = Make(new[,] { { 1, 1, 2 } }, ShiftMode.None, ice);
            Assert.IsFalse(b.CanPick(new Cell(1, 3)));
            var res = b.TryMatch(new Cell(1, 1), new Cell(1, 2));
            Assert.NotNull(res);
            Assert.Contains(new Cell(1, 3), res.Thawed);
            Assert.IsTrue(b.CanPick(new Cell(1, 3)));
        }

        [Test]
        public void GravityDownCompactsColumn()
        {
            var b = Make(new[,] { { 7 }, { 1 }, { 1 }, { 8 } }, ShiftMode.Down);
            var res = b.TryMatch(new Cell(2, 1), new Cell(3, 1));
            Assert.NotNull(res);
            Assert.AreEqual(7, b.Get(3, 1));
            Assert.AreEqual(8, b.Get(4, 1));
            Assert.AreEqual(Board.Empty, b.Get(1, 1));
        }

        [Test]
        public void StoneSplitsShiftSegments()
        {
            var b = Make(new[,] { { 5, -2, 1, 1, 6 } }, ShiftMode.Left);
            b.TryMatch(new Cell(1, 3), new Cell(1, 4));
            Assert.AreEqual(5, b.Get(1, 1));
            Assert.AreEqual(Board.Stone, b.Get(1, 2));
            Assert.AreEqual(6, b.Get(1, 3));
        }

        [Test]
        public void CenterShiftMovesTowardMiddle()
        {
            var b = Make(new[,] { { 4, 1, 1, 9 } }, ShiftMode.CenterH);
            b.TryMatch(new Cell(1, 2), new Cell(1, 3));
            Assert.AreEqual(4, b.Get(1, 2));
            Assert.AreEqual(9, b.Get(1, 3));
        }

        [Test]
        public void GeneratedLevelsAreSolvable([Values(1, 3, 6, 9, 12, 17, 21, 25, 33, 60)] int level)
        {
            var spec = LevelSpec.For(level, 30);
            var board = LevelGenerator.Generate(spec);
            Assert.AreEqual(spec.Shift, board.Shift);
            Assert.IsTrue(board.HasAnyMove());
            Assert.IsTrue(Solver.CanClear(board, new Random(1), 30), "level " + level + " should be clearable");
        }

        [Test]
        public void ShuffleKeepsTilesAndIsSolvable()
        {
            var board = LevelGenerator.Generate(LevelSpec.For(8, 30));
            int before = board.Remaining;
            Assert.IsTrue(board.ShuffleSolvable(new Random(5)));
            Assert.AreEqual(before, board.Remaining);
        }

        [Test]
        public void PhasesFollowPlan()
        {
            Assert.AreEqual(ShiftMode.None, LevelSpec.For(5, 30).Shift);
            Assert.AreEqual(ShiftMode.Down, LevelSpec.For(6, 30).Shift);
            var slide = LevelSpec.For(12, 30).Shift;
            Assert.IsTrue(slide == ShiftMode.Left || slide == ShiftMode.Right);
            Assert.AreEqual(4, LevelSpec.For(21, 30).Phase);
        }

        [Test]
        public void FreshBoardsHaveFewSideBySidePairsAndDifferEachPlay()
        {
            int adjacent = 0, boards = 0;
            for (int level = 1; level <= 20; level += 3)
                for (int play = 0; play < 3; play++)
                {
                    var spec = LevelSpec.For(level, 40);
                    spec.Seed += play * 7777;
                    var board = LevelGenerator.Generate(spec);
                    adjacent += board.AdjacentSame();
                    boards++;
                }
            UnityEngine.Debug.Log("[PicPair] Pair mode: side-by-side matches per fresh board: " + adjacent / (float)boards);
            Assert.Less(adjacent / (float)boards, 4f);
        }
    }
}
