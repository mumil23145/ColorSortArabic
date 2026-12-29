using NUnit.Framework;
using ColorSortArabic.Runtime;

namespace ColorSortArabic.Tests
{
    public class SortBoardStateTests
    {
        private static int[][][] Levels()
        {
            return new[]
            {
                new[] { new[] { 0, 1 }, new[] { 1, 0 }, new int[0], new int[0] },
                new[] { new[] { 0, 0 }, new[] { 1, 1 }, new int[0], new int[0] }
            };
        }

        [Test]
        public void RejectsDifferentColorAndFullTubeMoves()
        {
            var board = new SortBoardState(2, Levels());
            Assert.IsFalse(board.TryMoveTop(0, 1));
            Assert.IsTrue(board.TryMoveTop(0, 2));
            Assert.IsFalse(board.TryMoveTop(0, 1));
            Assert.AreEqual(1, board.MoveCount);
        }

        [Test]
        public void UndoRestoresThePreviousBoard()
        {
            var board = new SortBoardState(2, Levels());
            Assert.IsTrue(board.TryMoveTop(0, 2));
            Assert.IsTrue(board.Undo());
            Assert.AreEqual(2, board.CountInTube(0));
            Assert.AreEqual(0, board.CountInTube(2));
            Assert.AreEqual(0, board.MoveCount);
        }

        [Test]
        public void RestartRestoresTheCurrentLevel()
        {
            var board = new SortBoardState(2, Levels());
            board.TryMoveTop(0, 2);
            board.Restart();
            Assert.AreEqual(2, board.CountInTube(0));
            Assert.AreEqual(0, board.MoveCount);
        }

        [Test]
        public void NextLevelRequiresSolvedBoard()
        {
            var board = new SortBoardState(2, Levels());
            Assert.IsFalse(board.NextLevel());
            Assert.IsTrue(board.TryMoveTop(0, 2));
            Assert.IsTrue(board.TryMoveTop(1, 3));
            Assert.IsTrue(board.TryMoveTop(0, 3));
            Assert.IsTrue(board.TryMoveTop(1, 2));
            Assert.IsTrue(board.IsSolved);
            Assert.IsTrue(board.NextLevel());
            Assert.AreEqual(1, board.LevelIndex);
            Assert.AreEqual(0, board.MoveCount);
        }
    }
}