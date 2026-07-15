using UnityEngine;
using TMPro;
using System.Collections;

namespace ThisIsBlast
{
    public class CoinManager : MonoBehaviour
    {
        public static CoinManager Instance;

        [Header("UI")]
        public TextMeshProUGUI coinText;

        [Header("Settings")]
        public int coinsPerLevel = 100;

        private int totalCoins = 0;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            // Load saved coins
            totalCoins = PlayerPrefs.GetInt("TotalCoins", 300);
            UpdateUI();
        }

        public void AddCoins(int amount)
        {
            totalCoins += amount;
            PlayerPrefs.SetInt("TotalCoins", totalCoins);
            PlayerPrefs.Save();
            StartCoroutine(AnimateCoinCount(totalCoins - amount, totalCoins));
        }

        public void AddLevelCompleteCoins()
        {
            AddCoins(coinsPerLevel);
        }

        IEnumerator AnimateCoinCount(int from, int to)
        {
            float duration = 0.5f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                int current = Mathf.RoundToInt(Mathf.Lerp(from, to, t));
                coinText.text = current.ToString();
                yield return null;
            }

            coinText.text = to.ToString();
        }

        void UpdateUI()
        {
            if (coinText != null)
                coinText.text = totalCoins.ToString();
        }

        public int GetCoins() => totalCoins;
    }
}