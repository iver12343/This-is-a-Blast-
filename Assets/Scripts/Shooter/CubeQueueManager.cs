using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

namespace ThisIsBlast
{
    public class CubeQueueManager : MonoBehaviour
    {
        public static CubeQueueManager Instance;

        [Header("References")]
        public GameObject cubePrefab;
        public BlockConfig blockConfig;
        public GameConfig gameConfig;

        [Header("Slot Settings")]
        public int slotCount = 5;
        public Vector2 firstSlotPos = new Vector2(-2.2f, -2.5f);
        public float slotSpacing = 1.1f;
        public Sprite slotSprite;
        public Vector3 slotScale = new Vector3(0.6f, 0.6f, 1f);

        [Header("Queue Settings (Level 1)")]
        public Vector2 queueStartPos = new Vector2(0f, -4f);
        public float cubeSpacing = 1.1f;

        [Header("Grid Settings (Level 2+)")]
        public Vector2 gridTopLeft = new Vector2(-1.1f, -3.5f);
        public float gridSpacingX = 1.1f;
        public float gridSpacingY = 1.1f;

        [Header("Level 4 Settings")]
        public Vector2 level4QueueStartPos = new Vector2(0f, -3.5f);
        public float level4CubeSpacingY = 1.1f;
        public int level4SlotCount = 3;

        [Header("Level 4 Cube Sequence")]
        public ColorType[] level4ColorSequence = new ColorType[]
        {
            ColorType.Blue,   ColorType.Blue,   ColorType.Blue,
            ColorType.Red,    ColorType.Red,    ColorType.Red,
            ColorType.Yellow, ColorType.Yellow, ColorType.Yellow,
        };
       
        // Slots
        private Transform[] slots;
        private SelectableCube[] slotOccupants;

        // Level 1
        private List<SelectableCube> activeQueue = new List<SelectableCube>();

        // Level 2-3 grid
        private SelectableCube[][] grid;
        private int currentGridRows = 0;
        private int currentGridCols = 0;

        // Level 4
        private List<SelectableCube> level4Queue = new List<SelectableCube>();
        private List<SelectableCube> level4Slots = new List<SelectableCube>();
        private bool level4MergeInProgress = false;
        private bool level4FiringInProgress = false;
        private Coroutine pendingMergeFireCoroutine = null;

        private int currentLevelNumber = 1;
        private LevelData currentLevelData;


        // Track slots that are currently firing — don't fire them again
        private HashSet<int> activelyFiringSlots = new HashSet<int>();


        void Awake() => Instance = this;

        // ─────────────────────────────────────────
        //  LEVEL CONFIG
        // ─────────────────────────────────────────
        int GetGridRowsForLevel(int levelNumber)
        {
            // Use level data value if set
            if (currentLevelData != null && currentLevelData.queueRows > 0)
                return currentLevelData.queueRows;
            if (levelNumber == 2) return 2;
            if (levelNumber == 3) return 3;
            if (levelNumber == 4) return 3;
            if (levelNumber == 5) return 4;
          //  if (levelNumber <= 10) return 4;
            return 4;
        }

        int GetGridColsForLevel(int levelNumber) => 3;

        // ─────────────────────────────────────────
        //  INIT
        // ─────────────────────────────────────────
        public void InitForLevel(LevelData data)
        {
            currentLevelData = data;
            currentLevelNumber = data.levelNumber;

            foreach (var c in activeQueue)
                if (c != null) Destroy(c.gameObject);
            activeQueue.Clear();

            ClearGrid();
            ClearLevel4();

            if (slotOccupants != null)
                foreach (var c in slotOccupants)
                    if (c != null) Destroy(c.gameObject);

            if (currentLevelNumber == 1)
            {
                List<ColorType> colors = GetColorsFromLevel(data);
                ShuffleList(colors);
                slotCount = colors.Count;
                BuildSlots();

                for (int i = 0; i < colors.Count; i++)
                {
                    int balls = data.GetBallCountAt(i, GetBallCountForLevel(data.levelNumber));
                    Sprite sprite = blockConfig.GetSprite(colors[i]);
                    CubeData cd = new CubeData(colors[i], balls, sprite);
                    Vector2 pos = queueStartPos + Vector2.right * i * cubeSpacing;
                    SpawnLevel1Cube(cd, pos);
                }
            }
            else if (currentLevelNumber == 4)
            {
                slotCount = level4SlotCount;
                BuildSlots();
                BuildLevel4Queue(data);
            }
            else
            {
                slotCount = 5;
                BuildSlots();
                BuildGrid(data);
            }
        }

        // ─────────────────────────────────────────
        //  LEVEL 4 — VERTICAL QUEUE
        // ─────────────────────────────────────────
        void BuildLevel4Queue(LevelData data)
        {
            List<ColorType> level4Colors = new List<ColorType>(level4ColorSequence);

            for (int i = 0; i < level4Colors.Count; i++)
            {
                ColorType color = level4Colors[i];
                int balls = data.GetBallCountAt(i, GetBallCountForLevel(currentLevelNumber));
                Sprite sprite = blockConfig.GetSprite(color);
                CubeData cd = new CubeData(color, balls, sprite);

                Vector2 pos = new Vector2(
                    level4QueueStartPos.x,
                    level4QueueStartPos.y - i * level4CubeSpacingY);

                GameObject obj = Instantiate(cubePrefab, pos, Quaternion.identity);
                SelectableCube sc = obj.GetComponent<SelectableCube>();
                sc.Init(cd, OnLevel4CubeSelected);
                SetCubeInteractable(sc, i == 0);
                level4Queue.Add(sc);
                if (level4Queue.Count > 0 &&
       Level4TutorialController.Instance != null)
                {
                    Level4TutorialController.Instance.StartTutorial(level4Queue[0]);
                }
            }
        }

        // Change 2: in OnLevel4CubeSelected — notify tutorial on each tap
        void OnLevel4CubeSelected(SelectableCube cube)
        {
            if (level4MergeInProgress) return;
            if (GetFirstEmptySlot() == -1) return;

            int slotIndex = GetFirstEmptySlot();
            if (slotIndex == -1) return;

            // ── Tutorial notification ──────────────────
            if (Level4TutorialController.Instance != null)
            {
                // Next cube is index 1 in queue (index 0 is the one being tapped)
                SelectableCube nextCube = level4Queue.Count > 1
                    ? level4Queue[1]
                    : null;
                Level4TutorialController.Instance.OnCubeTapped(cube, nextCube);
            }
            // ──────────────────────────────────────────

            level4Queue.Remove(cube);
            cube.SetInteractable(false);
            slotOccupants[slotIndex] = cube;

            cube.MoveTo(slots[slotIndex].position, () =>
            {
                OnLevel4CubeArrivedInSlot();
            });

            PromoteLevel4Queue();
        }

        void PromoteLevel4Queue()
        {
            level4Queue.RemoveAll(c => c == null);

            for (int i = 0; i < level4Queue.Count; i++)
            {
                Vector2 targetPos = new Vector2(
                    level4QueueStartPos.x,
                    level4QueueStartPos.y - i * level4CubeSpacingY);
                level4Queue[i].MoveTo(targetPos, null);
            }

            // Only gate on merge — firing should not block cube selection
            if (level4Queue.Count > 0 && !level4MergeInProgress)
                SetCubeInteractable(level4Queue[0], true);
        }

        void OnLevel4CubeArrivedInSlot()
        {
            // If merge is happening ignore everything
            if (level4MergeInProgress) return;

            List<SelectableCube> occupied = GetOccupiedCubes();
            int occupiedCount = occupied.Count;

            Debug.Log($"[ARRIVE] occupiedCount={occupiedCount}");

            if (occupiedCount == 1) return;

            if (occupiedCount == 2)
            {
                ColorType c1 = occupied[0].data.colorType;
                ColorType c2 = occupied[1].data.colorType;
                Debug.Log($"[2-SLOT] c1={c1} c2={c2} same={c1 == c2}");

                if (c1 != c2)
                {
                    Debug.Log("🔫 2 different colors — fire both!");
                    FireAllOccupiedSlots();
                }
                // Same color — wait for 3rd
                return;
            }

            if (occupiedCount >= 3)
            {
                bool allSame =
                    occupied[0].data.colorType == occupied[1].data.colorType &&
                    occupied[1].data.colorType == occupied[2].data.colorType;

                Debug.Log($"[3-SLOT] allSame={allSame}");

                if (allSame)
                {
                    Debug.Log("✨ MERGE START");
                    level4Slots = new List<SelectableCube>(occupied);
                    level4MergeInProgress = true;
                    StartMerge();
                }
                else
                {
                    Debug.Log("🔫 3 mixed colors — fire all!");
                    FireAllOccupiedSlots();
                }
            }
        }
        List<SelectableCube> GetOccupiedCubes()
        {
            var occupied = new List<SelectableCube>();
            for (int i = 0; i < slotOccupants.Length; i++)
                if (slotOccupants[i] != null)
                    occupied.Add(slotOccupants[i]);
            return occupied;
        }

        void FireAllOccupiedSlots()
        {
            if (level4MergeInProgress) return;

            List<(int slot, SelectableCube cube)> toFire =
                new List<(int, SelectableCube)>();

            for (int i = 0; i < slotOccupants.Length; i++)
            {
                if (slotOccupants[i] == null) continue;

                // ← Skip slots already firing
                if (activelyFiringSlots.Contains(i))
                {
                    Debug.Log($"⏭️ Slot {i} already firing — skip!");
                    continue;
                }

                toFire.Add((i, slotOccupants[i]));
            }

            if (toFire.Count == 0) return;

            level4Slots.Clear();

            int remaining = toFire.Count;

            foreach (var (capturedSlot, cube) in toFire)
            {
                activelyFiringSlots.Add(capturedSlot); // ← mark before firing

                Debug.Log($"🔫 Firing slot {capturedSlot} color={cube.data.colorType}");

                LauncherManager.Instance.LoadCubeAndFire(
                    cube.data,
                    slots[capturedSlot].position,
                    cube,
                    () =>
                    {
                        cube.PlayExitAndDestroy(capturedSlot > 0, () =>
                        {
                            slotOccupants[capturedSlot] = null;
                            activelyFiringSlots.Remove(capturedSlot); // ← unmark
                            remaining--;

                            Debug.Log($"✅ Slot {capturedSlot} done — remaining={remaining}");

                            if (remaining <= 0)
                            {
                                if (level4Queue.Count > 0 && !level4MergeInProgress)
                                    SetCubeInteractable(level4Queue[0], true);

                                int stillOccupied = GetOccupiedCubes().Count;
                                if (stillOccupied > 0)
                                    OnLevel4CubeArrivedInSlot();
                                else if (level4Queue.Count == 0 && AllSlotsEmpty())
                                    CheckEndCondition();
                            }
                        });
                    });
            }
        }

        void StartMerge()
        {
            // Kill stale coroutine from any previous merge
            if (pendingMergeFireCoroutine != null)
            {
                StopCoroutine(pendingMergeFireCoroutine);
                pendingMergeFireCoroutine = null;
            }

            List<Transform> slotTransforms = new List<Transform>();
            foreach (var s in slots) slotTransforms.Add(s);

            List<SelectableCube> cubesToMerge = new List<SelectableCube>(level4Slots);
            Vector3 storedScale = cubesToMerge[0].transform.localScale;
            // Capture the color for validation later
            ColorType mergeColor = cubesToMerge[0].data.colorType;

            level4Slots.Clear();
            LauncherManager.Instance.CancelAll();

            foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None))
                if (b != null) Destroy(b.gameObject);

            for (int i = 0; i < slotOccupants.Length; i++)
                slotOccupants[i] = null;

            MergeSystem.Instance.MergeThreeCubes(
                cubesToMerge,
                slotTransforms,
                (mergedCube, totalBalls) =>
                {
                    Debug.Log($"[MERGE-CALLBACK] color={mergedCube.data.colorType}");

                    // Hard cancel everything before firing merged cube
                    LauncherManager.Instance.CancelAll();

                    foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None))
                        if (b != null) Destroy(b.gameObject);

                    // Clear ALL slots — only merged cube should occupy center
                    for (int i = 0; i < slotOccupants.Length; i++)
                        slotOccupants[i] = null;

                    mergedCube.transform.position = slots[1].position;
                    mergedCube.transform.localScale = storedScale;
                    mergedCube.data.ballCount = totalBalls;
                    mergedCube.SetBallCount(totalBalls);
                    slotOccupants[1] = mergedCube;

                    StartCoroutine(ForceScaleReset(mergedCube));

                    level4MergeInProgress = false;

                    // Kill ALL pending merge fire coroutines on THIS object too
                    // StopAllCoroutines also kills ForceScaleReset so we cant use it
                    // Instead stop only pendingMergeFireCoroutine
                    if (pendingMergeFireCoroutine != null)
                    {
                        StopCoroutine(pendingMergeFireCoroutine);
                        pendingMergeFireCoroutine = null;
                    }

                    // Store the new one — only this coroutine should fire
                    pendingMergeFireCoroutine =
                        StartCoroutine(FireMergedAfterDelay(1, mergedCube, mergeColor));
                }
            );
        }

        IEnumerator FireMergedAfterDelay(int slotIndex, SelectableCube cube, ColorType expectedColor)
        {
            // Hard cancel any launcher sessions
            LauncherManager.Instance.CancelAll();
            yield return new WaitForSeconds(0.15f);
            LauncherManager.Instance.CancelAll();
            yield return null;

            // VALIDATION: only fire if this cube is still the one in the slot
            // and its color matches what we merged
            // This prevents stale coroutines from blue/red merges firing yellow
            if (cube == null || cube.gameObject == null)
            {
                Debug.LogWarning($"⚠️ Merged cube destroyed before firing — skip");
                pendingMergeFireCoroutine = null;
                yield break;
            }

            if (slotOccupants[slotIndex] != cube)
            {
                Debug.LogWarning($"⚠️ Slot {slotIndex} occupied by different cube — skip");
                pendingMergeFireCoroutine = null;
                yield break;
            }

            if (cube.data.colorType != expectedColor)
            {
                Debug.LogWarning($"⚠️ Color mismatch — expected {expectedColor} got {cube.data.colorType} — skip");
                pendingMergeFireCoroutine = null;
                yield break;
            }

            Debug.Log($"✅ Firing merged cube ({cube.data.colorType}) — validated");
            pendingMergeFireCoroutine = null;
            FireSingleLevel4Cube(slotIndex, cube);
        }

        void FireSingleLevel4Cube(int slotIndex, SelectableCube cube)
        {
            if (activelyFiringSlots.Contains(slotIndex))
            {
                Debug.LogWarning($"⚠️ Slot {slotIndex} already firing — skip!");
                return;
            }

            Debug.Log($"🔥 [FIRE-SINGLE] Color:{cube.data.colorType} Slot:{slotIndex}");

            level4FiringInProgress = true;
            slotOccupants[slotIndex] = cube;
            activelyFiringSlots.Add(slotIndex); // ← mark as firing

            LauncherManager.Instance.LoadCubeAndFire(
                cube.data,
                slots[slotIndex].position,
                cube,
                () =>
                {
                    cube.PlayExitAndDestroy(slotIndex > 0, () =>
                    {
                        slotOccupants[slotIndex] = null;
                        activelyFiringSlots.Remove(slotIndex); // ← unmark
                        level4FiringInProgress = false;

                        Debug.Log("✅ Merged cube done — unlocking queue");

                        if (level4Queue.Count > 0 && !level4MergeInProgress)
                            SetCubeInteractable(level4Queue[0], true);

                        if (level4Queue.Count == 0 &&
                            level4Slots.Count == 0 &&
                            AllSlotsEmpty())
                            CheckEndCondition();
                    });
                });
        }

        IEnumerator ForceScaleReset(SelectableCube cube)
        {
            Vector3 targetScale = cubePrefab.transform.localScale;
            for (int i = 0; i < 5; i++)
            {
                if (cube != null && cube.gameObject != null)
                {
                    cube.transform.DOKill(true);
                    cube.transform.localScale = targetScale;
                }
                yield return null;
            }
            Debug.Log($"✅ Scale reset to {targetScale}");
        }

        void ClearLevel4()
        {
            if (pendingMergeFireCoroutine != null)
            {
                StopCoroutine(pendingMergeFireCoroutine);
                pendingMergeFireCoroutine = null;
            }

            foreach (var c in level4Queue)
                if (c != null) Destroy(c.gameObject);

            level4Queue.Clear();
            level4Slots.Clear();
            activelyFiringSlots.Clear(); // ← ADD THIS
            level4MergeInProgress = false;
            level4FiringInProgress = false;
        }

        // ─────────────────────────────────────────
        //  LEVEL 2-3 GRID
        // ─────────────────────────────────────────
        void BuildGrid(LevelData data)
        {
            List<ColorType> colors = GetColorsFromLevel(data);
            ShuffleList(colors);

            currentGridRows = GetGridRowsForLevel(currentLevelNumber);
            currentGridCols = GetGridColsForLevel(currentLevelNumber);

            grid = new SelectableCube[currentGridRows][];
            for (int r = 0; r < currentGridRows; r++)
                grid[r] = new SelectableCube[currentGridCols];

            int cubeIndex = 0;
            for (int row = 0; row < currentGridRows; row++)
            {
                for (int col = 0; col < currentGridCols; col++)
                {
                    ColorType color = colors[cubeIndex % colors.Count];
                    int balls = data.GetBallCountAt(
                        cubeIndex, GetBallCountForLevel(currentLevelNumber));
                    cubeIndex++;

                    Sprite sprite = blockConfig.GetSprite(color);
                    CubeData cd = new CubeData(color, balls, sprite);
                    Vector2 pos = GetGridWorldPos(row, col);

                    GameObject obj = Instantiate(cubePrefab, pos, Quaternion.identity);
                    SelectableCube sc = obj.GetComponent<SelectableCube>();
                    sc.Init(cd, OnGridCubeSelected);
                    SetCubeInteractable(sc, row == 0);
                    grid[row][col] = sc;
                }
            }
        }

        Vector2 GetGridWorldPos(int row, int col)
        {
            return new Vector2(
                gridTopLeft.x + col * gridSpacingX,
                gridTopLeft.y - row * gridSpacingY);
        }

        void OnGridCubeSelected(SelectableCube cube)
        {
            int emptySlot = GetFirstEmptySlot();
            if (emptySlot == -1) return;

            int selectedCol = -1;
            for (int c = 0; c < currentGridCols; c++)
                if (grid[0][c] == cube) { selectedCol = c; break; }
            if (selectedCol == -1) return;

            grid[0][selectedCol] = null;
            slotOccupants[emptySlot] = cube;
            cube.SetInteractable(false);

            cube.MoveTo(slots[emptySlot].position, () =>
            {
                StartFiringFromSlot(emptySlot, cube);
            });

            PromoteColumnUp(selectedCol);
        }

        void PromoteColumnUp(int col)
        {
            for (int row = 0; row < currentGridRows - 1; row++)
            {
                grid[row][col] = grid[row + 1][col];
                grid[row + 1][col] = null;

                if (grid[row][col] == null) continue;

                SelectableCube cube = grid[row][col];
                Vector2 targetPos = GetGridWorldPos(row, col);
                int capturedRow = row;

                cube.MoveTo(targetPos, () =>
                {
                    if (capturedRow == 0)
                        SetCubeInteractable(cube, true);
                });
            }
        }

        // ─────────────────────────────────────────
        //  LEVEL 1
        // ─────────────────────────────────────────
        void SpawnLevel1Cube(CubeData data, Vector2 pos)
        {
            GameObject obj = Instantiate(cubePrefab, pos, Quaternion.identity);
            SelectableCube sc = obj.GetComponent<SelectableCube>();
            sc.Init(data, OnLevel1CubeSelected);
            activeQueue.Add(sc);

            if (activeQueue.Count == 1 && currentLevelNumber == 1)
                StartCoroutine(StartTutorialDelayed(pos));
        }

        IEnumerator StartTutorialDelayed(Vector2 cubePos)
        {
            yield return new WaitForSeconds(0.5f);
            if (TutorialSpotlight.Instance != null)
                TutorialSpotlight.Instance.Show(cubePos);
        }

        void OnLevel1CubeSelected(SelectableCube cube)
        {
            if (TutorialSpotlight.Instance != null &&
                TutorialSpotlight.Instance.IsActive())
                TutorialSpotlight.Instance.Hide();

            int emptySlot = GetFirstEmptySlot();
            if (emptySlot == -1) return;

            activeQueue.Remove(cube);
            slotOccupants[emptySlot] = cube;
            cube.SetInteractable(false);

            cube.MoveTo(slots[emptySlot].position, () =>
            {
                StartFiringFromSlot(emptySlot, cube);
            });
        }

        // ─────────────────────────────────────────
        //  SLOTS & FIRING (Level 1 / Grid levels)
        // ─────────────────────────────────────────
        void BuildSlots()
        {
            if (slots != null)
                foreach (var s in slots)
                    if (s != null) Destroy(s.gameObject);

            slots = new Transform[slotCount];
            slotOccupants = new SelectableCube[slotCount];

            float totalWidth = (slotCount - 1) * slotSpacing;
            float startX = -totalWidth / 2f;

            for (int i = 0; i < slotCount; i++)
            {
                GameObject slotObj = new GameObject($"Slot_{i}");
                slotObj.transform.SetParent(transform);
                slotObj.transform.position = new Vector3(
                    startX + i * slotSpacing, firstSlotPos.y, 0f);
                slotObj.transform.localScale = slotScale;

                SpriteRenderer sr = slotObj.AddComponent<SpriteRenderer>();
                sr.sprite = slotSprite;
                sr.color = new Color(1f, 1f, 1f, 0.4f);
                sr.sortingOrder = -1;

                slots[i] = slotObj.transform;
                slotOccupants[i] = null;
            }
        }

        void StartFiringFromSlot(int slotIndex, SelectableCube cube)
        {
            LauncherManager.Instance.LoadCubeAndFire(
                cube.data,
                slots[slotIndex].position,
                cube,
                () =>
                {
                    cube.PlayExitAndDestroy(slotIndex > 0, () =>
                    {
                        slotOccupants[slotIndex] = null;
                        CheckEndCondition();
                    });
                });
        }

        // ─────────────────────────────────────────
        //  END CONDITION
        // ─────────────────────────────────────────
        void CheckEndCondition()
        {
            bool queueEmpty;

            if (currentLevelNumber == 1)
                queueEmpty = activeQueue.Count == 0;
            else if (currentLevelNumber == 4)
                queueEmpty = level4Queue.Count == 0 && level4Slots.Count == 0;
            else
                queueEmpty = IsGridEmpty();

            if (queueEmpty && AllSlotsEmpty())
                if (BoardManager.Instance.HasBlocks())
                    GameManager.Instance.OnLevelFailed();
        }

        bool IsGridEmpty()
        {
            if (grid == null) return true;
            for (int r = 0; r < currentGridRows; r++)
                for (int c = 0; c < currentGridCols; c++)
                    if (grid[r][c] != null) return false;
            return true;
        }

        // ─────────────────────────────────────────
        //  HELPERS
        // ─────────────────────────────────────────
        void SetCubeInteractable(SelectableCube cube, bool interactable)
        {
            if (cube == null) return;
            cube.SetInteractable(interactable);
            SpriteRenderer sr = cube.GetComponent<SpriteRenderer>();
            if (sr != null)
                sr.color = interactable
                    ? Color.white
                    : new Color(1f, 1f, 1f, 0.4f);
        }

        void ClearGrid()
        {
            if (grid == null) return;
            for (int r = 0; r < currentGridRows; r++)
                for (int c = 0; c < currentGridCols; c++)
                    if (grid[r] != null && grid[r][c] != null)
                    {
                        Destroy(grid[r][c].gameObject);
                        grid[r][c] = null;
                    }
            grid = null;
            currentGridRows = 0;
            currentGridCols = 0;
        }

        int GetFirstEmptySlot()
        {
            for (int i = 0; i < slotCount; i++)
                if (slotOccupants[i] == null) return i;
            return -1;
        }

        bool AllSlotsEmpty()
        {
            foreach (var o in slotOccupants)
                if (o != null) return false;
            return true;
        }

        void ShuffleList(List<ColorType> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                ColorType tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        int GetBallCountForLevel(int levelNumber)
        {
            if (levelNumber <= 3) return 90;
            if (levelNumber <= 6) return 75;
            if (levelNumber <= 10) return 100;
            if (levelNumber <= 15) return 150;
            return 200;
        }

        List<ColorType> GetColorsFromLevel(LevelData data)
        {
            var set = new HashSet<ColorType>();
            foreach (int v in data.layout)
                if (v != 0) set.Add((ColorType)v);
            return new List<ColorType>(set);
        }
    }
}