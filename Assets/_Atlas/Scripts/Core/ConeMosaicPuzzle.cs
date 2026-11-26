using System;
using System.Collections.Generic;

namespace Atlas.Core
{
    /// <summary>The three cone colours of Uruk's clay cone mosaics.</summary>
    public enum ConeColor
    {
        Red,
        Black,
        White
    }

    /// <summary>
    /// The final puzzle: a wall section of clay cones in a zigzag pattern, with gaps. Pressing a gap cycles its
    /// cone (empty, red, black, white, red...). Solved when every gap matches the pattern; there is no fail state.
    /// Cells are indexed row by row from the top-left: <c>index = y * Width + x</c>.
    /// </summary>
    public sealed class ConeMosaicPuzzle
    {
        public int Width { get; }
        public int Height { get; }

        private readonly bool[] gap;
        private readonly ConeColor?[] placed;

        public ConeMosaicPuzzle(int width, int height, IEnumerable<int> gaps)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("The wall needs at least one cone.");
            Width = width;
            Height = height;
            gap = new bool[width * height];
            placed = new ConeColor?[width * height];
            if (gaps != null)
                foreach (var i in gaps)
                    if (i >= 0 && i < gap.Length) gap[i] = true;
        }

        /// <summary>
        /// Chevrons: bands two cones tall that rise and fall along the row, red, black and white in turn.
        /// </summary>
        public static ConeColor Pattern(int x, int y)
        {
            int rise = Math.Abs(x % 4 - 2); // 2,1,0,1,2,1,0,1...
            return (ConeColor)((y + rise) / 2 % 3);
        }

        /// <summary>About one cone in seven missing, spread over the wall the same way every time.</summary>
        public static List<int> DefaultGaps(int width, int height)
        {
            var gaps = new List<int>();
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if ((x * 5 + y * 3) % 7 == 0) gaps.Add(y * width + x);
            return gaps;
        }

        public int CellCount => gap.Length;
        public bool IsGap(int index) => index >= 0 && index < gap.Length && gap[index];
        public ConeColor Expected(int index) => Pattern(index % Width, index / Width);

        /// <summary>What the player sees in a cell: the pattern where nothing is missing, else what was placed (null = empty).</summary>
        public ConeColor? At(int index)
        {
            if (index < 0 || index >= gap.Length) return null;
            return gap[index] ? placed[index] : Expected(index);
        }

        /// <summary>Next cone in a gap. Returns false for a cell that is not a gap.</summary>
        public bool Cycle(int index)
        {
            if (!IsGap(index)) return false;
            placed[index] = placed[index] == null ? ConeColor.Red : (ConeColor)(((int)placed[index].Value + 1) % 3);
            return true;
        }

        public bool IsRight(int index) => !IsGap(index) || placed[index] == Expected(index);

        public int GapsLeft
        {
            get
            {
                int left = 0;
                for (int i = 0; i < gap.Length; i++)
                    if (!IsRight(i)) left++;
                return left;
            }
        }

        public bool IsSolved => GapsLeft == 0;
    }
}
