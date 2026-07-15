using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;

namespace ThisIsBlast
{
    public class FeatureRevealSystem : MonoBehaviour
    {
        public static FeatureRevealSystem Instance;

        [Header("Feature Images")]
        public Sprite[] featureSprites;

        [Header("Silhouette Images")]
        [Tooltip("Must match featureSprites length — index matched.")]
        public Sprite[] silhouetteSprites;

        [Header("UI References")]
        public Image featureImage;
        public Image silhouetteOverlay;
        public TextMeshProUGUI percentText;
        public RectTransform featureContainer;

        [Header("Settings")]
        public int levelsPerFeature = 4;
        public float revealDuration = 1.5f;

        private const string KEY_FEATURE_INDEX = "FeatureIndex";
        private const string KEY_FEATURE_PROGRESS = "FeatureProgress";
        private const string KEY_PENDING_ADVANCE = "PendingFeatureAdvance";

        private int currentFeatureIndex;
        private int currentProgress;
        private bool hasRisenUp = false;
        // Add this temporary method
        [ContextMenu("Force Advance Feature")]
        void Awake()
        {
            Instance = this;
        }

        public void Init()
        {
            currentFeatureIndex =
                PlayerPrefs.GetInt(KEY_FEATURE_INDEX, 0);
            currentProgress =
                PlayerPrefs.GetInt(KEY_FEATURE_PROGRESS, 0);

            // Check saved pending advance flag
            bool pendingAdvance =
                PlayerPrefs.GetInt(KEY_PENDING_ADVANCE, 0) == 1;
            Debug.Log($"FeatureIndex={currentFeatureIndex} Progress={currentProgress} PendingAdvance={PlayerPrefs.GetInt(KEY_PENDING_ADVANCE, 0)}");

            if (pendingAdvance)
            {
                // Clear the flag
                PlayerPrefs.SetInt(KEY_PENDING_ADVANCE, 0);

                // Advance to next feature
                currentFeatureIndex++;
                currentProgress = 0;

                // Save new values
                PlayerPrefs.SetInt(KEY_FEATURE_INDEX, currentFeatureIndex);
                PlayerPrefs.SetInt(KEY_FEATURE_PROGRESS, 0);
                PlayerPrefs.Save();

                Debug.Log($"✅ Advanced to feature {currentFeatureIndex}");
            }

            hasRisenUp = false;
            LoadCurrentFeature();
        }

        void LoadCurrentFeature()
        {
            if (featureSprites == null || featureSprites.Length == 0) return;

            int idx = currentFeatureIndex % featureSprites.Length;

            Debug.Log($"Loading feature idx={idx} progress={currentProgress}%");

            // Feature image
            if (featureImage != null && idx < featureSprites.Length)
                featureImage.sprite = featureSprites[idx];

            // Silhouette image — same index
            if (silhouetteOverlay != null)
            {
                if (silhouetteSprites != null &&
                    idx < silhouetteSprites.Length &&
                    silhouetteSprites[idx] != null)
                    silhouetteOverlay.sprite = silhouetteSprites[idx];

                silhouetteOverlay.fillAmount =
                    1f - (currentProgress / 100f);
            }

            if (percentText != null)
                percentText.text = $"{currentProgress}%";
        }

        public IEnumerator AnimateReveal(int levelNumber)
        {
            int progressPerLevel = 100 / levelsPerFeature;
            int oldProgress = currentProgress;
            int newProgress = Mathf.Min(oldProgress + progressPerLevel, 100);
            bool featureComplete = newProgress >= 100;

            float startFill = 1f - (oldProgress / 100f);
            float endFill = 1f - (newProgress / 100f);

            // Rise from below only once
            if (!hasRisenUp && featureContainer != null)
            {
                hasRisenUp = true;
                featureContainer.anchoredPosition = new Vector2(0f, -500f);
                featureContainer
                    .DOAnchorPosY(0f, 0.5f)
                    .SetEase(Ease.OutBack);
                yield return new WaitForSeconds(0.6f);
            }
            else
            {
                yield return new WaitForSeconds(0.1f);
            }

            // Animate silhouette + percent
            float elapsed = 0f;
            while (elapsed < revealDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / revealDuration);

                if (silhouetteOverlay != null)
                    silhouetteOverlay.fillAmount =
                        Mathf.Lerp(startFill, endFill, t);

                if (percentText != null)
                    percentText.text =
                        $"{Mathf.RoundToInt(Mathf.Lerp(oldProgress, newProgress, t))}%";

                yield return null;
            }

            // Commit final values
            currentProgress = newProgress;

            if (silhouetteOverlay != null)
                silhouetteOverlay.fillAmount = endFill;

            if (percentText != null)
                percentText.text = $"{currentProgress}%";

            PlayerPrefs.SetInt(KEY_FEATURE_PROGRESS, currentProgress);
            PlayerPrefs.Save();

            if (featureComplete)
            {
                yield return new WaitForSeconds(0.3f);
                yield return StartCoroutine(PlayCompleteAnimation());

                // Save advance flag to PlayerPrefs so it
                // survives scene reload and game restart
                PlayerPrefs.SetInt(KEY_PENDING_ADVANCE, 1);
                PlayerPrefs.SetInt(KEY_FEATURE_PROGRESS, 100);
                PlayerPrefs.Save();

                Debug.Log("✅ Feature complete — advance flag saved!");
            }
        }

        IEnumerator PlayCompleteAnimation()
        {
            if (featureImage != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    featureImage.DOColor(Color.yellow, 0.15f);
                    yield return new WaitForSeconds(0.15f);
                    featureImage.DOColor(Color.white, 0.15f);
                    yield return new WaitForSeconds(0.15f);
                }
            }

            if (featureContainer != null)
            {
                featureContainer
                    .DOScale(1.1f, 0.2f)
                    .SetEase(Ease.OutBack);
                yield return new WaitForSeconds(0.2f);
                featureContainer.DOScale(1f, 0.2f);
                yield return new WaitForSeconds(0.2f);
            }
        }
        // Add this temporary method
        public void ForceAdvanceFeature()
        {
            PlayerPrefs.SetInt("PendingFeatureAdvance", 1);
            PlayerPrefs.SetInt("FeatureProgress", 100);
            PlayerPrefs.Save();
            Debug.Log("✅ Force advance saved!");
            Init();
        }
        public int GetCurrentProgress() => currentProgress;
        public int GetCurrentFeatureIdx() => currentFeatureIndex;
    }

}