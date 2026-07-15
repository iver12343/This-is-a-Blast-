using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace ThisIsBlast
{
    public class ProgressBar : MonoBehaviour
    {
        public static ProgressBar Instance;

        [Header("UI Reference")]
        public Slider slider;            // ← CHANGED to Slider

        [Header("Fill Settings")]
        public float fillSpeed = 3f;

        private int totalBlocks = 0;
        private int destroyedBlocks = 0;
        private float targetFill = 0f;
        private float currentFill = 0f;

        void Awake()
        {
            Instance = this;
        }

        public void InitBar(int total)
        {
            totalBlocks = total;
            destroyedBlocks = 0;
            targetFill = 0f;
            currentFill = 0f;

            if (slider != null)
            {
                slider.minValue = 0f;
                slider.maxValue = 1f;
                slider.value = 0f;
            }
        }

        public void OnBlockDestroyed()
        {
            if (totalBlocks == 0) return;

            destroyedBlocks++;
            destroyedBlocks = Mathf.Clamp(destroyedBlocks, 0, totalBlocks);
            targetFill = (float)destroyedBlocks / totalBlocks;

            StopAllCoroutines();
            StartCoroutine(AnimateFill());
        }

        IEnumerator AnimateFill()
        {
            while (Mathf.Abs(currentFill - targetFill) > 0.001f)
            {
                currentFill = Mathf.Lerp(
                    currentFill, targetFill, fillSpeed * Time.deltaTime);

                if (slider != null)
                    slider.value = currentFill;

                yield return null;
            }

            currentFill = targetFill;
            if (slider != null)
                slider.value = currentFill;
        }
    }
}