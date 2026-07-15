// TutorialSpotlight.cs — full replacement
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

namespace ThisIsBlast
{
    public class TutorialSpotlight : MonoBehaviour
    {
        public static TutorialSpotlight Instance;

        [Header("References")]
        public RawImage overlayImage;
        public GameObject handObj;
        public GameObject tapToSelectText;

        [Header("Spotlight Settings")]
        public float spotlightRadius = 120f;
        public Color overlayColor = new Color(0f, 0f, 0f, 0.75f);

        [Header("Hand Settings")]
        public Vector2 handOffset = new Vector2(0f, 0f);
        public float handBobSpeed = 2f;
        public float handBobAmount = 20f;

        // ── Level 4 merge tutorial ────────────────
        [Header("Level 4 Tutorial")]
        public GameObject mergeTutorialPanel;       // the purple popup panel
        public TextMeshProUGUI mergePanelTitle;     // "Three identical shooters merge in the dock"
        public TextMeshProUGUI mergePanelSubtitle;  // "Tap the highlighted shooter"

        private bool isActive = false;
        private bool isDone = false;
        private Vector2 spotCenter;
        private Texture2D overlayTex;

        [Header("Rect Spotlight Settings")]
        public float rectHalfWidth = 80f;
        public float rectHalfHeight = 80f;
        public float rectPadding = 24f;

        private bool useRect = false;
        private Rect spotRect;

        void Awake()
        {
            Instance = this;
            HideAll();
        }

        // ─────────────────────────────────────────
        //  ORIGINAL circular spotlight (Level 1)
        // ─────────────────────────────────────────
        public void Show(Vector3 worldPos)
        {
            if (isDone) return;

            isActive = true;
            useRect = false;
            spotCenter = Camera.main.WorldToScreenPoint(worldPos);

            StartCoroutine(ShowRoutine());
        }

        // ─────────────────────────────────────────
        //  NEW: rectangular spotlight (Level 4)
        // ─────────────────────────────────────────
        // Call this to highlight a single world-space object with a rect glow.
        // handWorldPos  — where the hand icon should point
        // showPanel     — show the merge tutorial panel on first step only
        public void ShowRect(Vector3 targetWorldPos,
                             Vector3 handWorldPos,
                             bool showPanel = false)
        {
            isActive = true;
            useRect = true;
            isDone = false;

            // Convert world position to screen rect using renderer bounds
            spotCenter = Camera.main.WorldToScreenPoint(targetWorldPos);

            // In ShowRect — replace the spotRect building block:
            float halfW = rectHalfWidth;
            float halfH = rectHalfHeight;
            spotRect = new Rect(
                spotCenter.x - halfW,
                spotCenter.y - halfH,
                halfW * 2f,
                halfH * 2f);

            StopAllCoroutines();
            StartCoroutine(ShowRectRoutine(handWorldPos, showPanel));
        }

        // Move the highlight rect + hand to a new target without hiding
        public void MoveRectTo(Vector3 targetWorldPos, Vector3 handWorldPos)
        {
            spotCenter = Camera.main.WorldToScreenPoint(targetWorldPos);
            float halfW = rectHalfWidth;
            float halfH = rectHalfHeight;
            spotRect = new Rect(
                spotCenter.x - halfW,
                spotCenter.y - halfH,
                halfW * 2f,
                halfH * 2f);

            // Rebuild overlay for new position
            if (overlayImage != null && overlayImage.gameObject.activeSelf)
                BuildOverlayTexture();

            // Stop old hand animation and restart at new position
            StopCoroutine("AnimateHand");
            Vector2 handScreen = Camera.main.WorldToScreenPoint(handWorldPos);
            Vector3 handBase = new Vector3(
                handScreen.x + handOffset.x,
                handScreen.y + handOffset.y,
                0f);

            if (handObj != null)
            {
                handObj.transform.position = handBase;
                StartCoroutine(AnimateHand(handBase));
            }
        }

        IEnumerator ShowRectRoutine(Vector3 handWorldPos, bool showPanel)
        {
            yield return null; // wait one frame for layout

            BuildOverlayTexture();

            if (overlayImage != null)
                overlayImage.gameObject.SetActive(true);

            // Position hand
            Vector2 handScreen = Camera.main.WorldToScreenPoint(handWorldPos);
            if (handObj != null)
            {
                handObj.SetActive(true);
                handObj.transform.position = new Vector3(
                    handScreen.x + handOffset.x,
                    handScreen.y + handOffset.y,
                    0f);
                StartCoroutine(AnimateHand(
                    new Vector3(handScreen.x + handOffset.x,
                                handScreen.y + handOffset.y, 0f)));
            }

            if (showPanel && mergeTutorialPanel != null)
                mergeTutorialPanel.SetActive(true);
        }

        // ─────────────────────────────────────────
        //  SHARED
        // ─────────────────────────────────────────
        IEnumerator ShowRoutine()
        {
            yield return null;
            BuildOverlayTexture();

            if (overlayImage != null)
                overlayImage.gameObject.SetActive(true);

            if (handObj != null)
            {
                handObj.SetActive(true);
                handObj.transform.position = new Vector3(
                    spotCenter.x + handOffset.x,
                    spotCenter.y + handOffset.y,
                    0f);
                StartCoroutine(AnimateHand(
                    new Vector3(spotCenter.x + handOffset.x,
                                spotCenter.y + handOffset.y, 0f)));
            }

            if (tapToSelectText != null)
                tapToSelectText.SetActive(true);
        }

        void BuildOverlayTexture()
        {
            int w = Screen.width;
            int h = Screen.height;
            if (w == 0 || h == 0) return;

            if (overlayTex != null) Destroy(overlayTex);
            overlayTex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            Color dark = overlayColor;
            Color clear = Color.clear;

            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    if (useRect)
                    {
                        // Rectangular highlight with soft edge
                        float dx = Mathf.Max(spotRect.xMin - x,
                                             x - spotRect.xMax, 0f);
                        float dy = Mathf.Max(spotRect.yMin - y,
                                             y - spotRect.yMax, 0f);
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);

                        if (dist <= 0f)
                            overlayTex.SetPixel(x, y, clear);
                        else if (dist < rectPadding)
                            overlayTex.SetPixel(x, y,
                                Color.Lerp(clear, dark, dist / rectPadding));
                        else
                            overlayTex.SetPixel(x, y, dark);
                    }
                    else
                    {
                        // Original circular highlight
                        float dist = Vector2.Distance(
                            new Vector2(x, y), spotCenter);

                        if (dist < spotlightRadius)
                            overlayTex.SetPixel(x, y, clear);
                        else if (dist < spotlightRadius + 40f)
                            overlayTex.SetPixel(x, y,
                                Color.Lerp(clear, dark,
                                    (dist - spotlightRadius) / 40f));
                        else
                            overlayTex.SetPixel(x, y, dark);
                    }
                }
            }

            overlayTex.Apply();
            overlayImage.texture = overlayTex;
        }

        IEnumerator AnimateHand(Vector3 basePos)
        {
            while (isActive)
            {
                float bobOffset = Mathf.Sin(Time.time * handBobSpeed)
                                  * handBobAmount;
                if (handObj != null)
                    handObj.transform.position =
                        basePos + new Vector3(0f, bobOffset, 0f);
                yield return null;
            }
        }

        public void Hide()
        {
            isActive = false;
            isDone = true;
            HideAll();
        }

        // Hide everything but don't set isDone — used between steps
        public void HideOverlayOnly()
        {
            isActive = false;
            StopAllCoroutines();

            if (overlayImage != null)
                overlayImage.gameObject.SetActive(false);
            if (handObj != null)
                handObj.SetActive(false);
            if (mergeTutorialPanel != null)
                mergeTutorialPanel.SetActive(false);

            if (overlayTex != null)
            {
                Destroy(overlayTex);
                overlayTex = null;
            }
        }

        void HideAll()
        {
            StopAllCoroutines();
            isActive = false;

            if (overlayImage != null)
                overlayImage.gameObject.SetActive(false);
            if (handObj != null)
                handObj.SetActive(false);
            if (tapToSelectText != null)
                tapToSelectText.SetActive(false);
            if (mergeTutorialPanel != null)
                mergeTutorialPanel.SetActive(false);

            if (overlayTex != null)
            {
                Destroy(overlayTex);
                overlayTex = null;
            }
        }

        public bool IsActive() => isActive;
    }
}