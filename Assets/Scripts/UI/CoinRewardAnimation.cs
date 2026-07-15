using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

namespace ThisIsBlast
{
    public class CoinRewardAnimation : MonoBehaviour
    {
        public static CoinRewardAnimation Instance;

        [Header("References")]
        public GameObject coinPrefab;
        public RectTransform spawnArea;
        public RectTransform coinTarget;
        public TextMeshProUGUI youWinText;
        public TextMeshProUGUI rewardAmountText;
        public TextMeshProUGUI coinCounterText;

        [Header("Settings")]
        public int coinCount = 8;
        public int rewardAmount = 100;
        public float spawnDelay = 0.1f;
        public float flyDuration = 0.8f;

        [Header("Audio")]
        public AudioClip coinSpawnSFX;
        public AudioClip coinCollectSFX;
        private AudioSource audioSource;

        private Canvas rootCanvas;

        void Awake()
        {
            Instance = this;
            audioSource = gameObject.AddComponent<AudioSource>();

            // Cache root canvas
            rootCanvas = GetComponentInParent<Canvas>();
            while (rootCanvas != null && !rootCanvas.isRootCanvas)
                rootCanvas = rootCanvas.transform.parent?
                    .GetComponentInParent<Canvas>();
        }

        public IEnumerator PlayCoinAnimation(int reward)
        {
            rewardAmount = reward;

            // Show You Win text
            if (youWinText != null)
            {
                youWinText.gameObject.SetActive(true);
                youWinText.transform.localScale = Vector3.zero;
                youWinText.transform
                    .DOScale(1f, 0.3f)
                    .SetEase(Ease.OutBack);
            }

            // Show reward amount
            if (rewardAmountText != null)
            {
                rewardAmountText.gameObject.SetActive(true);
                rewardAmountText.text = $"+{reward}";
                rewardAmountText.transform.localScale = Vector3.zero;
                rewardAmountText.transform
                    .DOScale(1f, 0.3f)
                    .SetEase(Ease.OutBack)
                    .SetDelay(0.1f);
            }

            yield return new WaitForSeconds(0.4f);

            // Play spawn SFX
            if (coinSpawnSFX != null)
                audioSource.PlayOneShot(coinSpawnSFX);

            // Get spawn position in canvas space
            Vector2 spawnCanvasPos = WorldToCanvasPos(spawnArea);

            // Spawn coins
            List<RectTransform> coins = new List<RectTransform>();

            for (int i = 0; i < coinCount; i++)
            {
                if (coinPrefab == null) break;

                // Spawn coin as child of root canvas
                GameObject coin = Instantiate(
                    coinPrefab, rootCanvas.transform);
                RectTransform rt = coin.GetComponent<RectTransform>();

                // Place at spawn position
                rt.anchoredPosition = spawnCanvasPos + new Vector2(
                    Random.Range(-60f, 60f),
                    Random.Range(-30f, 30f));

                rt.localScale = Vector3.one;
                coins.Add(rt);

                // Burst outward
                Vector2 burstTarget = rt.anchoredPosition + new Vector2(
                    Random.Range(-50f, 50f),
                    Random.Range(30f, 100f));

                rt.DOAnchorPos(burstTarget, 0.25f)
                    .SetEase(Ease.OutQuad);

                yield return new WaitForSeconds(spawnDelay);
            }

            yield return new WaitForSeconds(0.3f);

            // Get target position ONCE in canvas space
            Vector2 targetCanvasPos = WorldToCanvasPos(coinTarget);

            Debug.Log($"Coin target canvas pos: {targetCanvasPos}");

            // Fly all coins to target
            int collected = 0;
            int total = coins.Count;

            foreach (var coin in coins)
            {
                if (coin == null) { total--; continue; }

                coin.DOAnchorPos(targetCanvasPos, flyDuration)
                    .SetEase(Ease.InQuad)
                    .OnComplete(() =>
                    {
                        collected++;

                        if (collected >= total)
                        {
                            if (coinCollectSFX != null)
                                audioSource.PlayOneShot(coinCollectSFX);

                            if (CoinManager.Instance != null)
                                CoinManager.Instance.AddCoins(rewardAmount);

                            // Punch scale on target
                            if (coinTarget != null)
                                coinTarget.DOPunchScale(
                                    Vector3.one * 0.3f, 0.3f, 5, 0.5f);
                        }

                        if (coin != null)
                            Destroy(coin.gameObject);
                    });

                coin.DOScale(0.4f, flyDuration);

                yield return new WaitForSeconds(0.05f);
            }

            yield return new WaitForSeconds(flyDuration + 0.3f);
        }

        // Convert any RectTransform world position to
        // local anchored position within root canvas
        Vector2 WorldToCanvasPos(RectTransform target)
        {
            if (target == null || rootCanvas == null)
                return Vector2.zero;

            // Get screen position of target
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);

            // Center of the rect in world space
            Vector3 worldCenter = (corners[0] + corners[2]) / 2f;

            // Convert to screen space
            Camera cam = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : rootCanvas.worldCamera;

            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(
                cam, worldCenter);

            // Convert screen pos to canvas local pos
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rootCanvas.GetComponent<RectTransform>(),
                screenPos,
                cam,
                out localPos);

            return localPos;
        }
    }
}