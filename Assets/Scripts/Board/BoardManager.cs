using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace ThisIsBlast
{
    public class BoardManager : MonoBehaviour
    {
        public static BoardManager Instance;

        [Header("Config")]
        public GameConfig gameConfig;
        public BlockConfig blockConfig;

        [Header("Prefab")]
        public GameObject blockPrefab;

        [Header("Fall Settings")]
        public float fallSpeed = 8f;

        [Header("VFX")]
        public GameObject ballTrailPrefab;
        public GameObject blockHitVFX;
        public GameObject blockDestroyVFX;

        private LevelData currentLevel;
        private Block[,] grid;

        [HideInInspector] public int rows;
        [HideInInspector] public int cols;
        [HideInInspector] public int totalRows;

        private Vector2 boardOrigin;

        void Awake()
        {
            Instance = this;
        }

        public void LoadLevel(LevelData data)
        {
            foreach (Transform child in transform)
                Destroy(child.gameObject);

            currentLevel = data;
            rows = data.rows;
            cols = data.cols;
            totalRows = data.TotalRows;

            Debug.Log($"=== LEVEL {data.levelNumber} ===");
            Debug.Log($"rows={rows}, extraRowsAbove={data.extraRowsAbove}, totalRows={totalRows}");
            Debug.Log($"layout length={data.layout?.Length ?? 0}");
            Debug.Log($"expected layout length={totalRows * cols}");

            CalculateOrigin();
            SpawnBlocks();

            Debug.Log($"Blocks spawned. Total in grid={GetTotalBlockCount()}");
        }
        void CalculateOrigin()
        {
            float totalW = (cols - 1) * gameConfig.cellSizeX;
            float totalH = (rows - 1) * gameConfig.cellSizeY;

            boardOrigin = new Vector2(
                gameConfig.boardOffset.x - totalW / 2f,
                gameConfig.boardOffset.y - totalH / 100f
            );
        }

        void SpawnBlocks()
        {
            grid = new Block[totalRows, cols];

            for (int r = 0; r < totalRows; r++)
                for (int c = 0; c < cols; c++)
                {
                    ColorType color = currentLevel.GetColorAt(r, c);
                    if (color == ColorType.None) continue;
                    SpawnBlock(r, c, color);
                }
        }

        void SpawnBlock(int r, int c, ColorType color)
        {
            Sprite sprite = blockConfig.GetSprite(color);
            if (sprite == null) return;

            Vector2 pos = GetWorldPos(r, c);
            GameObject obj = Instantiate(
                blockPrefab, pos, Quaternion.identity, transform);

            SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
            sr.sortingOrder = r;

            // Hide extra rows above frame
            if (r >= rows)
                sr.enabled = false;

            Block block = obj.GetComponent<Block>();
            block.Init(color, sprite, GetStartHP(), r, c);
            grid[r, c] = block;
        }
        int GetStartHP()
        {
            int lvl = currentLevel.levelNumber;
            if (lvl <= 5) return Random.Range(1, 3);
            if (lvl <= 10) return Random.Range(2, 5);
            if (lvl <= 15) return Random.Range(3, 8);
            return Random.Range(5, 12);
        }

        public Vector2 GetWorldPos(int r, int c)
        {
            return new Vector2(
                boardOrigin.x + c * gameConfig.cellSizeX,
                boardOrigin.y + r * gameConfig.cellSizeY
            );
        }

        public Block GetBlock(int r, int c)
        {
            if (r < 0 || r >= totalRows || c < 0 || c >= cols) return null;
            return grid[r, c];
        }

        public void ClearCell(int r, int c)
        {
            if (r < 0 || r >= totalRows || c < 0 || c >= cols) return;
            grid[r, c] = null;
            StartCoroutine(ProcessColumnFall(c));
        }

        IEnumerator ProcessColumnFall(int col)
        {
            yield return new WaitForSeconds(0.1f);

            bool anyMoved = true;

            while (anyMoved)
            {
                anyMoved = false;

                for (int r = 0; r < totalRows - 1; r++)
                {
                    if (grid[r, col] == null &&
                        grid[r + 1, col] != null &&
                        grid[r + 1, col].gameObject != null)
                    {
                        Block block = grid[r + 1, col];

                        if (block == null || block.gameObject == null)
                        {
                            grid[r + 1, col] = null;
                            continue;
                        }

                        grid[r, col] = block;
                        grid[r + 1, col] = null;

                        Vector2 targetPos = GetWorldPos(r, col);
                        yield return StartCoroutine(
                            block.FallTo(targetPos, r, fallSpeed));

                        anyMoved = true;
                    }
                }
            }

            CheckWin();
        }

        public void BlastBlocks(int r, int c, ColorType color, int damage)
        {
            Block block = GetBlock(r, c);
            if (block != null)
                block.TakeDamage(damage);
        }

        void CheckWin()
        {
            for (int r = 0; r < totalRows; r++)
                for (int c = 0; c < cols; c++)
                    if (grid[r, c] != null) return;

            GameManager.Instance.OnLevelComplete();
        }

        public bool HasBlocks()
        {
            for (int r = 0; r < totalRows; r++)
                for (int c = 0; c < cols; c++)
                    if (grid[r, c] != null) return true;
            return false;
        }

        public int GetTotalBlockCount()
        {
            int count = 0;
            for (int r = 0; r < totalRows; r++)
                for (int c = 0; c < cols; c++)
                    if (grid[r, c] != null) count++;
            return count;
        }

        public bool HasColorAnywhere(ColorType color)
        {
            for (int r = 0; r < totalRows; r++)
                for (int c = 0; c < cols; c++)
                    if (grid[r, c] != null &&
                        grid[r, c].colorType == color)
                        return true;
            return false;
        }

        public int GetBottomRowIndex()
        {
            for (int r = 0; r < totalRows; r++)
                for (int c = 0; c < cols; c++)
                    if (grid[r, c] != null) return r;
            return -1;
        }

        public bool BottomRowHasColor(ColorType color)
        {
            int bottomRow = GetBottomRowIndex();
            if (bottomRow == -1) return false;

            for (int c = 0; c < cols; c++)
                if (grid[bottomRow, c] != null &&
                    grid[bottomRow, c].colorType == color)
                    return true;

            return false;
        }

        public Block GetSmartTarget(ColorType color, Vector2 fromPos)
        {
            int bottomRow = GetBottomRowIndex();
            if (bottomRow == -1) return null;

            List<Block> bottomTargets = new List<Block>();
            for (int c = 0; c < cols; c++)
                if (grid[bottomRow, c] != null &&
                    grid[bottomRow, c].colorType == color)
                    bottomTargets.Add(grid[bottomRow, c]);

            if (bottomTargets.Count == 0) return null;

            Block bestBlock = null;
            int mostBlocks = -1;

            foreach (Block b in bottomTargets)
            {
                int count = 0;
                for (int r = 0; r < totalRows; r++)
                    if (grid[r, b.col] != null &&
                        grid[r, b.col].colorType == color)
                        count++;

                if (count > mostBlocks)
                {
                    mostBlocks = count;
                    bestBlock = b;
                }
                else if (count == mostBlocks && bestBlock != null)
                {
                    float distNew = Vector2.Distance(
                        fromPos, GetWorldPos(b.row, b.col));
                    float distOld = Vector2.Distance(
                        fromPos, GetWorldPos(bestBlock.row, bestBlock.col));
                    if (distNew < distOld)
                        bestBlock = b;
                }
            }

            return bestBlock;
        }

        public bool IsProcessingFall() => false;
    }
}