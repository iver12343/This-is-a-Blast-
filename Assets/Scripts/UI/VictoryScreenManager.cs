using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;

namespace ThisIsBlast
{
    public class VictoryScreenManager : MonoBehaviour
    {
        public static VictoryScreenManager Instance;

        [Header("Panel")]
        public GameObject panelRoot;
        public CanvasGroup panelCanvasGroup;
        public float panelFadeDuration = 0.8f;

        [Header("Victory Title")]
        public RectTransform victoryTitle;
        public TextMeshProUGUI levelCompleteText;

        [Header("Title Settings")]
        public Vector2 victoryTitleStartPos = new Vector2(0f, 50f);
        public Vector2 victoryTitleFinalPos = new Vector2(0f, 350f);

        public Vector2 levelTextStartPos = new Vector2(0f, -30f);
        public Vector2 levelTextFinalPos = new Vector2(0f, 270f);

        public float titleScaleDuration = 0.5f;
        public float levelTextScaleDuration = 0.4f;
        public float titleMoveDuration = 0.4f;

        [Header("Delays")]
        public float afterPanelDelay = 0.8f;
        public float afterTitleHoldDelay = 0.8f;
        public float beforeFeatureDelay = 0.5f;
        public float afterFeatureDelay = 0.3f;
        public float beforeCoinDelay = 0.3f;
        public float beforeButtonsDelay = 0.2f;

        [Header("Feature Reveal")]
        public FeatureRevealSystem featureReveal;
        public RectTransform featureContainer;
        public AudioClip featureRevealSFX;

        [Header("Coin Animation")]
        public CoinRewardAnimation coinAnimation;
        public int coinReward = 100;

        [Header("Buttons")]
        public RectTransform continueBtn;
        public RectTransform homeBtn;
        public Button continueBtnComp;
        public Button homeBtnComp;

        [Header("Buttons Animation")]
        public float buttonFadeDuration = 0.3f;

        [Header("Confetti")]
        public ParticleSystem[] confettiSystems;
        public float confettiDuration = 1f;

        [Header("Audio")]
        public AudioClip victorySFX;
        private AudioSource audioSource;

        private Vector2 continueBtnOriginalPos;
        private Vector2 homeBtnOriginalPos;

        void Awake()
        {
            Instance = this;
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        void Start()
        {
            if (continueBtnComp != null)
                continueBtnComp.onClick.AddListener(OnContinue);

            if (homeBtnComp != null)
                homeBtnComp.onClick.AddListener(OnHome);

            if (continueBtn != null)
                continueBtnOriginalPos = continueBtn.anchoredPosition;

            if (homeBtn != null)
                homeBtnOriginalPos = homeBtn.anchoredPosition;

            ResetAll();
        }

        void ResetAll()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (victoryTitle != null) victoryTitle.gameObject.SetActive(false);
            if (levelCompleteText != null) levelCompleteText.gameObject.SetActive(false);
            if (featureContainer != null) featureContainer.gameObject.SetActive(false);
            if (continueBtn != null) continueBtn.gameObject.SetActive(false);
            if (homeBtn != null) homeBtn.gameObject.SetActive(false);
        }

        public void ShowVictory(int levelNumber)
        {
            ResetAll();
            StartCoroutine(VictorySequence(levelNumber));
        }

        IEnumerator VictorySequence(int levelNumber)
        {
            // ── CONFETTI ──
            foreach (var c in confettiSystems)
            {
                if (c == null) continue;
                c.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                c.Play();
            }

            if (victorySFX != null)
                audioSource.PlayOneShot(victorySFX);

            yield return new WaitForSeconds(confettiDuration);

            // ── PANEL FADE ──
            panelRoot.SetActive(true);

            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.alpha = 0f;
                panelCanvasGroup.DOFade(1f, panelFadeDuration)
                    .SetEase(Ease.InOutQuad);
            }

            yield return new WaitForSeconds(afterPanelDelay);

            // ── TITLE POP IN ──
            if (victoryTitle != null)
            {
                victoryTitle.gameObject.SetActive(true);
                victoryTitle.localScale = Vector3.zero;
                victoryTitle.anchoredPosition = victoryTitleStartPos;

                victoryTitle.DOScale(1f, titleScaleDuration)
                    .SetEase(Ease.OutBack);
            }

            yield return new WaitForSeconds(0.3f);

            if (levelCompleteText != null)
            {
                levelCompleteText.gameObject.SetActive(true);
                levelCompleteText.text = $"Level {levelNumber} Complete";
                levelCompleteText.transform.localScale = Vector3.zero;
                levelCompleteText.rectTransform.anchoredPosition = levelTextStartPos;

                levelCompleteText.transform
                    .DOScale(1f, levelTextScaleDuration)
                    .SetEase(Ease.OutBack);
            }

            yield return new WaitForSeconds(afterTitleHoldDelay);

            // ── MOVE UP ──
            if (victoryTitle != null)
            {
                victoryTitle.DOAnchorPos(victoryTitleFinalPos, titleMoveDuration)
                    .SetEase(Ease.OutQuad);
            }

            if (levelCompleteText != null)
            {
                levelCompleteText.rectTransform
                    .DOAnchorPos(levelTextFinalPos, titleMoveDuration)
                    .SetEase(Ease.OutQuad);
            }

            yield return new WaitForSeconds(titleMoveDuration);

            // ── FEATURE REVEAL ──
            yield return new WaitForSeconds(beforeFeatureDelay);

            if (featureContainer != null)
                featureContainer.gameObject.SetActive(true);

            if (featureRevealSFX != null)
                audioSource.PlayOneShot(featureRevealSFX);

            if (featureReveal != null)
                yield return StartCoroutine(featureReveal.AnimateReveal(levelNumber));

            yield return new WaitForSeconds(afterFeatureDelay);

            // ── COIN ANIMATION ──
            yield return new WaitForSeconds(beforeCoinDelay);

            if (coinAnimation != null)
                yield return StartCoroutine(coinAnimation.PlayCoinAnimation(coinReward));

            // ── BUTTONS ──
            yield return new WaitForSeconds(beforeButtonsDelay);

            ShowButtons();
        }

        void ShowButtons()
        {
            if (continueBtn != null)
            {
                continueBtn.gameObject.SetActive(true);
                continueBtn.anchoredPosition = continueBtnOriginalPos;

                CanvasGroup cg = continueBtn.GetComponent<CanvasGroup>();
                if (cg == null) cg = continueBtn.gameObject.AddComponent<CanvasGroup>();

                cg.alpha = 0f;
                cg.DOFade(1f, buttonFadeDuration);
            }

            if (homeBtn != null)
            {
                homeBtn.gameObject.SetActive(true);
                homeBtn.anchoredPosition = homeBtnOriginalPos;

                CanvasGroup cg = homeBtn.GetComponent<CanvasGroup>();
                if (cg == null) cg = homeBtn.gameObject.AddComponent<CanvasGroup>();

                cg.alpha = 0f;
                cg.DOFade(1f, buttonFadeDuration)
                    .SetDelay(0.1f);
            }
        }

        void OnContinue()
        {
            Hide();
            GameManager.Instance.NextLevel();
        }

        void OnHome()
        {
            Hide();
            Debug.Log("Go to main menu");
        }

        public void Hide()
        {
            StopAllCoroutines();

            foreach (var c in confettiSystems)
            {
                if (c != null)
                    c.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            ResetAll();
        }
    }
}