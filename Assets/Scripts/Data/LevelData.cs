using UnityEngine;

namespace ThisIsBlast
{
    [CreateAssetMenu(fileName = "Level", menuName = "ThisIsBlast/LevelData")]
    public class LevelData : ScriptableObject
    {
        [Header("Level Settings")]
        public int levelNumber;
        public int rows = 10;
        public int cols = 10;
        public int moves = 20;
        [Header("Cube Queue Settings")]
        public int queueRows = 3; // how many rows of selectable cubes

        [Header("Extra Rows Above Frame")]
        [Tooltip("Extra rows generated above the visible frame. " +
                 "These scroll into view as lower rows are destroyed.")]
        public int extraRowsAbove = 0;

        [Header("Layout")]
        [Tooltip("Row by row, left to right. " +
                 "First rows*cols values = visible rows. " +
                 "Remaining = extra rows above frame.")]
        public int[] layout;

        [Header("Cube Ball Counts")]
        public int[] cubeBallCounts;

        // Total rows including extra
        public int TotalRows => rows + extraRowsAbove;

        public ColorType GetColorAt(int row, int col)
        {
            int index = row * cols + col;
            if (layout == null || index >= layout.Length)
                return ColorType.None;
            return (ColorType)layout[index];
        }

        public int GetBallCountAt(int cubeIndex, int fallback = 50)
        {
            if (cubeBallCounts == null || cubeIndex >= cubeBallCounts.Length)
                return fallback;
            if (cubeBallCounts[cubeIndex] <= 0)
                return fallback;
            return cubeBallCounts[cubeIndex];
        }

        public bool IsValid()
        {
            return layout != null && layout.Length == TotalRows * cols;
        }
    }
}