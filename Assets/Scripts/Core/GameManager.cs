using TMPro;
using UnityEngine;

namespace ThisIsBlast
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        [Header("Levels")]
        public LevelData[] levels;
        private int currentIndex = 0;

        [Header("Debug")]
        [Tooltip("Set to -1 to use saved progress, or 0+ to force a specific level")]
        public int startLevelIndex = -1;

        [Header("UI")]
        public TextMeshProUGUI levelText;

        private const string SAVED_LEVEL_KEY = "SavedLevelIndex";

        void Awake() => Instance = this;

        void Start()
        {
            // If startLevelIndex is -1, load from saved progress
            // Otherwise use the debug override value
            int indexToLoad = startLevelIndex >= 0
                ? startLevelIndex
                : PlayerPrefs.GetInt(SAVED_LEVEL_KEY, 0);

            // Clamp in case saved value exceeds current level count
            indexToLoad = Mathf.Clamp(indexToLoad, 0, levels.Length - 1);

            LoadLevel(indexToLoad);
        }

        public void LoadLevel(int index)
        {
            if (index >= levels.Length) return;
            currentIndex = index;
            LevelData data = levels[index];

            BoardManager.Instance.LoadLevel(data);
            CubeQueueManager.Instance.InitForLevel(data);

            int total = BoardManager.Instance.GetTotalBlockCount();
            ProgressBar.Instance.InitBar(total);

            if (levelText != null)
                levelText.text = $"LEVEL {index + 1}";

            // Debug
            Debug.Log($"=== LoadLevel {index + 1} ===");
            Debug.Log($"FeatureIndex    = {PlayerPrefs.GetInt("FeatureIndex", 0)}");
            Debug.Log($"FeatureProgress = {PlayerPrefs.GetInt("FeatureProgress", 0)}");
            Debug.Log($"PendingAdvance  = {PlayerPrefs.GetInt("PendingFeatureAdvance", 0)}");

            if (FeatureRevealSystem.Instance != null)
            {
                Debug.Log("✅ Calling FeatureRevealSystem.Init()");
                FeatureRevealSystem.Instance.Init();
            }
            else
            {
         //       Debug.LogError("❌ FeatureRevealSystem.Instance is NULL!");
            }
        }

        public void OnLevelComplete()
        {
            Debug.Log($"✅ Level {currentIndex + 1} Complete!");

            // Save the NEXT level as progress so on relaunch we continue forward
            int nextIndex = currentIndex + 1;

            // Don't save beyond the last level
            if (nextIndex < levels.Length)
            {
                PlayerPrefs.SetInt(SAVED_LEVEL_KEY, nextIndex);
                PlayerPrefs.Save();
                Debug.Log($"💾 Saved progress: next level = {nextIndex + 1}");
            }
            else
            {
                // All levels complete — reset to 0 or keep at last
                PlayerPrefs.SetInt(SAVED_LEVEL_KEY, 0);
                PlayerPrefs.Save();
                Debug.Log("🏆 All levels complete — resetting save to level 1");
            }

            if (VictoryScreenManager.Instance != null)
            {
                Debug.Log("✅ Calling ShowVictory!");
                VictoryScreenManager.Instance.ShowVictory(currentIndex + 1);
            }
            else
            {
                Debug.LogError("❌ VictoryScreenManager.Instance is NULL!");
            }
        }

        public void OnLevelFailed()
        {
            Debug.Log($"❌ Level {currentIndex + 1} Failed!");
        }

        public void NextLevel() => LoadLevel(currentIndex + 1);
        public void RetryLevel() => LoadLevel(currentIndex);

        // Call this from settings if you want to wipe progress
        public void ResetProgress()
        {
            PlayerPrefs.DeleteKey(SAVED_LEVEL_KEY);
            PlayerPrefs.Save();
            Debug.Log("🗑️ Level progress reset");
        }
    }
}