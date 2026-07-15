using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;

namespace ThisIsBlast
{
    public class LevelCompleteUI : MonoBehaviour
    {
        public static LevelCompleteUI Instance;

        [Header("Panel")]
        public GameObject panel;

        [Header("UI Elements")]
        public TextMeshProUGUI levelCompleteText;
        public Button nextLevelButton;
        public Button retryButton;

        [Header("Confetti VFX")]
        public GameObject confettiPrefab;
        public Transform confettiSpawnPoint;
        [Header("Canvas Reference")]
        public Canvas mainCanvas; // drag your Canvas here

        void Awake()
        {
            Instance = this;
            panel.SetActive(false);
        }

        public void ShowLevelComplete(int levelNumber)
        {
            StartCoroutine(LevelCompleteRoutine(levelNumber));
        }

        IEnumerator LevelCompleteRoutine(int levelNumber)
        {
            yield return new WaitForSeconds(0.5f);

            // Spawn confetti first
            SpawnConfetti();

            // Activate panel
            panel.SetActive(true);

            // Start panel fully transparent
            Image panelImage = panel.GetComponent<Image>();
            if (panelImage != null)
            {
                Color c = panelImage.color;
                panelImage.color = new Color(c.r, c.g, c.b, 0f);

                // Fade panel in
                panelImage.DOFade(0.95f, 0.5f)
                    .SetEase(Ease.OutQuad);
            }

            // Scale panel from zero
            panel.transform.localScale = Vector3.zero;
            panel.transform
                .DOScale(Vector3.one, 0.5f)
                .SetEase(Ease.OutBack);

            // Animate text
            if (levelCompleteText != null)
            {
                levelCompleteText.text = $"Level {levelNumber} Complete!";
                levelCompleteText.transform.localScale = Vector3.zero;
                levelCompleteText.transform
                    .DOScale(Vector3.one, 0.6f)
                    .SetEase(Ease.OutBounce)
                    .SetDelay(0.3f);
            }

            // Animate next button
            if (nextLevelButton != null)
            {
                nextLevelButton.transform.localScale = Vector3.zero;
                nextLevelButton.transform
                    .DOScale(Vector3.one, 0.4f)
                    .SetEase(Ease.OutBack)
                    .SetDelay(0.6f);
            }

            // Animate retry button
            if (retryButton != null)
            {
                retryButton.transform.localScale = Vector3.zero;
                retryButton.transform
                    .DOScale(Vector3.one, 0.4f)
                    .SetEase(Ease.OutBack)
                    .SetDelay(0.7f);
            }
        }

        void SpawnConfetti()
        {
            if (confettiPrefab == null) return;

            Vector3 spawnPos = confettiSpawnPoint != null
                ? confettiSpawnPoint.position
                : Vector3.zero;

            GameObject confetti = Instantiate(
                confettiPrefab, spawnPos, Quaternion.identity);

            // Parent confetti to Canvas so it renders on top
            if (mainCanvas != null)
                confetti.transform.SetParent(mainCanvas.transform, true);

            // Make sure it renders on top
            ParticleSystemRenderer[] renderers =
                confetti.GetComponentsInChildren<ParticleSystemRenderer>();

            foreach (var r in renderers)
            {
                r.sortingLayerName = "UI";
                r.sortingOrder = 999;
            }

            Destroy(confetti, 4f);
        }
        public void HidePanel()
        {
            panel.transform
                .DOScale(Vector3.zero, 0.3f)
                .SetEase(Ease.InBack)
                .OnComplete(() => panel.SetActive(false));
        }
    }
}