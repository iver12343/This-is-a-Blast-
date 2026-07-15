using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

namespace ThisIsBlast
{
    public class MergeSystem : MonoBehaviour
    {
        public static MergeSystem Instance;

        [Header("Merge Settings")]
        public bool enableMergeSystem = true;
        public float mergeDuration = 0.4f;
        public float mergeScaleAmount = 1.2f;

        [Header("Audio")]
        public AudioClip mergeSound;
        private AudioSource audioSource;

        [Header("VFX")]
        public ParticleSystem mergeParticles;

        [Header("Screen Shake")]
        public float shakeStrength = 0.3f;
        public float shakeDuration = 0.3f;

        void Awake()
        {
            Instance = this;
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        public bool AllSameColor(List<SelectableCube> cubes)
        {
            if (cubes == null || cubes.Count == 0) return false;
            ColorType first = cubes[0].data.colorType;
            foreach (var c in cubes)
                if (c.data.colorType != first) return false;
            return true;
        }

        public void MergeThreeCubes(
            List<SelectableCube> cubes,
            List<Transform> slotTransforms,
            System.Action<SelectableCube, int> onComplete)
        {
            if (!enableMergeSystem || cubes.Count != 3)
            {
                onComplete?.Invoke(cubes[0], GetTotalBalls(cubes));
                return;
            }

            StartCoroutine(MergeRoutine(cubes, slotTransforms, onComplete));
        }

        IEnumerator MergeRoutine(
     List<SelectableCube> cubes,
     List<Transform> slotTransforms,
     System.Action<SelectableCube, int> onComplete)
        {
            int totalBalls = GetTotalBalls(cubes);
            Vector3 centerPos = slotTransforms[1].position;

            // Store original scale from first cube
            Vector3 originalScale = cubes[0].transform.localScale;

            // Step 1 — Kill all tweens, reset to original scale
            foreach (var cube in cubes)
            {
                cube.transform.DOKill();
                cube.transform.localScale = originalScale;
            }

            // Step 2 — Scale up slightly FROM original scale
            Vector3 scaledUp = originalScale * mergeScaleAmount;
            Sequence scaleUp = DOTween.Sequence();
            foreach (var cube in cubes)
                scaleUp.Join(
                    cube.transform
                        .DOScale(scaledUp, mergeDuration * 0.5f)
                        .SetEase(Ease.OutBack));
            yield return scaleUp.WaitForCompletion();

            // Step 3 — Move all toward center
            Sequence moveToCenter = DOTween.Sequence();
            foreach (var cube in cubes)
                moveToCenter.Join(
                    cube.transform
                        .DOMove(centerPos, mergeDuration)
                        .SetEase(Ease.InBack));
            yield return moveToCenter.WaitForCompletion();

            // Step 4 — Kill all tweens, reset to original scale
            foreach (var cube in cubes)
            {
                cube.transform.DOKill();
                cube.transform.position = centerPos;
                cube.transform.localScale = originalScale; // ← original not Vector3.one
            }

            // Step 5 — Spawn particles
            if (mergeParticles != null)
            {
                ParticleSystem ps = Instantiate(
                    mergeParticles, centerPos, Quaternion.identity);
                ps.Play();
                Destroy(ps.gameObject, 2f);
            }

            // Step 6 — Play merge sound
            if (mergeSound != null)
                audioSource.PlayOneShot(mergeSound);

            // Step 7 — Screen shake
            Camera.main.transform
                .DOShakePosition(shakeDuration, shakeStrength, 10, 90f);

            // Step 8 — Destroy side cubes
            Destroy(cubes[0].gameObject);
            Destroy(cubes[2].gameObject);

            // Step 9 — Surviving cube
            SelectableCube survivingCube = cubes[1];

            survivingCube.transform.DOKill();
            survivingCube.transform.position = centerPos;
            survivingCube.transform.localScale = originalScale; // ← original not Vector3.one

            yield return new WaitForSeconds(0.3f);

            survivingCube.transform.DOKill();
            survivingCube.transform.localScale = originalScale; // ← original not Vector3.one
            survivingCube.transform.position = centerPos;

            // Step 10 — Update ball count
            survivingCube.data.ballCount = totalBalls;
            survivingCube.SetBallCount(totalBalls);

            yield return new WaitForSeconds(0.05f);

            onComplete?.Invoke(survivingCube, totalBalls);
        }
        int GetTotalBalls(List<SelectableCube> cubes)
        {
            int total = 0;
            foreach (var c in cubes)
                total += c.data.ballCount;
            return total;
        }
    }
}