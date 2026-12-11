using System;
using NUnit.Framework;
using PicPair.Core;
using PicPair.Services;

namespace PicPair.Tests
{
    public class PairRunSaveTests
    {
        private static PairRunSave MakeSave()
        {
            var save = new PairRunSave
            {
                level = 1,
                rows = 6,
                cols = 10,
                shift = (int)ShiftMode.None,
                timeLeft = 120f,
                timeTotal = 300f,
                tiles = new int[60],
                frozen = new bool[60]
            };
            for (int i = 0; i < save.tiles.Length; i++) save.tiles[i] = Board.Empty;
            save.tiles[0] = 0;
            save.tiles[1] = 0;
            return save;
        }

        private static LevelSpec Expected() => LevelSpec.For(1, 60);

        [Test]
        public void RestorableRunAcceptsRemainingMatchedPair()
        {
            Assert.IsTrue(MakeSave().IsRestorable(Expected()));
        }

        [Test]
        public void RestorableRunRejectsEmptyBoard()
        {
            var save = MakeSave();
            save.tiles[0] = Board.Empty;
            save.tiles[1] = Board.Empty;
            Assert.IsFalse(save.IsRestorable(Expected()));
        }

        [Test]
        public void RestorableRunRejectsUnpairedType()
        {
            var save = MakeSave();
            save.tiles[2] = 1;
            Assert.IsFalse(save.IsRestorable(Expected()));
        }

        [Test]
        public void RestorableRunRejectsUnexpectedDimensions()
        {
            var save = MakeSave();
            save.rows++;
            Assert.IsFalse(save.IsRestorable(Expected()));
        }

        [Test]
        public void RestorableRunRejectsNonFiniteTimer()
        {
            var save = MakeSave();
            save.timeLeft = float.NaN;
            Assert.IsFalse(save.IsRestorable(Expected()));
        }

        [Test]
        public void RestorableRunRejectsInvalidTileType()
        {
            var save = MakeSave();
            save.tiles[2] = Expected().Types;
            Assert.IsFalse(save.IsRestorable(Expected()));
        }
    }
}
