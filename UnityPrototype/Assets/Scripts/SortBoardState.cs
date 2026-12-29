using System;
using System.Collections.Generic;

namespace ColorSortArabic.Runtime
{
    public sealed class SortBoardState
    {
        private struct Move { public int source, target, color; }
        private readonly int capacity;
        private readonly int[][][] layouts;
        private readonly Stack<Move> history = new Stack<Move>();
        private int[][] tubes;
        private int level;

        public SortBoardState(int tubeCapacity, int[][][] authoredLayouts)
        {
            if (tubeCapacity < 2) throw new ArgumentOutOfRangeException(nameof(tubeCapacity));
            if (authoredLayouts == null || authoredLayouts.Length == 0)
                throw new ArgumentException("At least one level is required.", nameof(authoredLayouts));
            capacity = tubeCapacity;
            layouts = CloneLayouts(authoredLayouts);
            ValidateLayouts();
            LoadLevel(0);
        }

        public int TubeCount => tubes.Length;
        public int Capacity => capacity;
        public int LevelIndex => level;
        public int LevelCount => layouts.Length;
        public int MoveCount => history.Count;
        public bool CanUndo => history.Count > 0;
        public bool HasNextLevel => level + 1 < layouts.Length;

        public int CountInTube(int tube) { CheckTube(tube); return tubes[tube].Length; }
        public int ColorAt(int tube, int slot)
        {
            CheckTube(tube);
            if (slot < 0 || slot >= tubes[tube].Length) throw new ArgumentOutOfRangeException(nameof(slot));
            return tubes[tube][slot];
        }

        public bool TryMoveTop(int source, int target)
        {
            CheckTube(source); CheckTube(target);
            if (source == target || tubes[source].Length == 0 || tubes[target].Length >= capacity) return false;
            int sourceCount = tubes[source].Length, targetCount = tubes[target].Length;
            int color = tubes[source][sourceCount - 1];
            if (targetCount > 0 && tubes[target][targetCount - 1] != color) return false;
            Array.Resize(ref tubes[source], sourceCount - 1);
            Array.Resize(ref tubes[target], targetCount + 1);
            tubes[target][targetCount] = color;
            history.Push(new Move { source = source, target = target, color = color });
            return true;
        }

        public bool Undo()
        {
            if (history.Count == 0) return false;
            Move move = history.Pop();
            int sourceCount = tubes[move.source].Length, targetCount = tubes[move.target].Length;
            if (targetCount == 0 || tubes[move.target][targetCount - 1] != move.color)
                throw new InvalidOperationException("Move history does not match the board.");
            Array.Resize(ref tubes[move.target], targetCount - 1);
            Array.Resize(ref tubes[move.source], sourceCount + 1);
            tubes[move.source][sourceCount] = move.color;
            return true;
        }

        public void Restart() { LoadLevel(level); }
        public bool NextLevel()
        {
            if (!IsSolved || !HasNextLevel) return false;
            LoadLevel(level + 1);
            return true;
        }

        public bool IsSolved
        {
            get
            {
                foreach (int[] tube in tubes)
                {
                    if (tube.Length == 0) continue;
                    if (tube.Length != capacity) return false;
                    for (int slot = 1; slot < tube.Length; slot++)
                        if (tube[slot] != tube[0]) return false;
                }
                return true;
            }
        }

        private void LoadLevel(int index) { level = index; tubes = CloneLayout(layouts[index]); history.Clear(); }
        private void CheckTube(int tube)
        {
            if (tube < 0 || tube >= tubes.Length) throw new ArgumentOutOfRangeException(nameof(tube));
        }

        private void ValidateLayouts()
        {
            int tubeCount = layouts[0].Length;
            if (tubeCount < 2) throw new ArgumentException("A level needs at least two tubes.");
            int[] firstCounts = null;
            foreach (int[][] layout in layouts)
            {
                if (layout == null || layout.Length != tubeCount) throw new ArgumentException("Level tube counts differ.");
                int[] counts = new int[tubeCount * capacity];
                foreach (int[] tube in layout)
                {
                    if (tube == null || tube.Length > capacity) throw new ArgumentException("Invalid tube length.");
                    foreach (int color in tube)
                    {
                        if (color < 0 || color >= counts.Length) throw new ArgumentException("Invalid color index.");
                        counts[color]++;
                    }
                }
                if (firstCounts != null)
                    for (int i = 0; i < counts.Length; i++)
                        if (counts[i] != firstCounts[i]) throw new ArgumentException("Level color counts differ.");
                firstCounts = counts;
                foreach (int count in counts)
                    if (count != 0 && count != capacity)
                        throw new ArgumentException("Each used color must contain exactly one tube capacity of marbles.");
            }
        }

        private static int[][][] CloneLayouts(int[][][] source)
        {
            var result = new int[source.Length][][];
            for (int level = 0; level < source.Length; level++) result[level] = CloneLayout(source[level]);
            return result;
        }
        private static int[][] CloneLayout(int[][] source)
        {
            var result = new int[source.Length][];
            for (int tube = 0; tube < source.Length; tube++)
                result[tube] = source[tube] == null ? null : (int[])source[tube].Clone();
            return result;
        }
    }
}