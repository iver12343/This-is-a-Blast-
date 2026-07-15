// SelectableCube.cs
using UnityEngine;
using TMPro;
using System;
using System.Collections;

namespace ThisIsBlast
{
    public class SelectableCube : MonoBehaviour
    {
        [HideInInspector] public CubeData data;

        private SpriteRenderer sr;
        private TextMeshPro label;
        private Action<SelectableCube> onSelected;
        private bool isMoving = false;
        private bool isInteractable = true;
        private Vector3 targetPos;
        private float moveSpeed = 8f;
        private Action onArrived;

        [Header("Audio")]
        public AudioClip clickSound;
        [Range(0f, 1f)]
        public float clickVolume = 1f;

        [Header("Rotation")]
        [Tooltip("Degrees per second the cube rotates toward its aim target.")]
        public float rotateDegreesPerSec = 520f;

        [Header("Shot Punch")]
        [Tooltip("How much the cube squashes on the fire axis when a ball is fired.")]
        public float punchScale = 0.72f;
        [Tooltip("How quickly the punch recovers back to normal scale.")]
        public float punchRecovery = 18f;

        // Current desired aim angle in degrees (Z-axis)
        private float aimAngle = 0f;
        // Whether we are actively tracking a target
        private bool isAiming = false;
        // Scale punch state
        private Vector3 baseScale;
        private Vector3 currentScale;

        public bool IsInteractable() => isInteractable;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            label = GetComponentInChildren<TextMeshPro>();
            if (label != null)
            {
                MeshRenderer tmpRenderer = label.GetComponent<MeshRenderer>();
                if (tmpRenderer != null)
                    tmpRenderer.sortingOrder = 6;
            }
        }

        void Start()
        {
            baseScale = transform.localScale;
            currentScale = baseScale;
        }

        void Update()
        {
            // ── Smooth rotation chase ────────────────────────────────────
            if (isAiming)
            {
                float current = transform.eulerAngles.z;
                float next = Mathf.MoveTowardsAngle(
                    current, aimAngle, rotateDegreesPerSec * Time.deltaTime);
                transform.rotation = Quaternion.Euler(0f, 0f, next);
            }

            // ── Punch scale spring recovery ──────────────────────────────
            currentScale = Vector3.Lerp(
                currentScale, baseScale, punchRecovery * Time.deltaTime);
            transform.localScale = currentScale;

            // ── Position move ────────────────────────────────────────────
            if (!isMoving) return;
            transform.position = Vector3.MoveTowards(
                transform.position, targetPos, moveSpeed * Time.deltaTime);
            if (Vector3.Distance(transform.position, targetPos) < 0.05f)
            {
                transform.position = targetPos;
                isMoving = false;
                onArrived?.Invoke();
            }
        }

        // Called by LauncherManager each time a ball fires.
        // Sets the desired aim angle and triggers a scale punch.
        public void PointTowards(Vector3 worldTarget)
        {
            Vector2 dir = ((Vector2)worldTarget - (Vector2)transform.position).normalized;
            // atan2 gives angle from right; -90 offset because sprites face up at 0°
            aimAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            isAiming = true;

            // Punch: squash along the aim axis, stretch on the perpendicular
            // This gives a satisfying "kick" feel on every shot
            currentScale = new Vector3(
                baseScale.x * (2f - punchScale),   // stretch width
                baseScale.y * punchScale,            // squash height (fire direction)
                baseScale.z
            );
        }

        // Stop rotating (e.g. when firing is done, return upright)
        public void ResetAim(float returnDuration = 0.25f)
        {
            isAiming = false;
            StartCoroutine(ReturnToUpright(returnDuration));
        }

        IEnumerator ReturnToUpright(float duration)
        {
            float elapsed = 0f;
            float startAngle = transform.eulerAngles.z;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                float angle = Mathf.LerpAngle(startAngle, 0f, t);
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
            transform.rotation = Quaternion.identity;
        }

        public void DecreaseBallCount()
        {
            data.ballCount--;
            if (label != null)
                label.text = data.ballCount.ToString();
        }

        public void Init(CubeData cubeData, Action<SelectableCube> callback)
        {
            data = cubeData;
            onSelected = callback;
            sr.sprite = cubeData.sprite;
            if (label != null)
                label.text = cubeData.ballCount.ToString();
        }

        public void SetInteractable(bool state)
        {
            isInteractable = state;
            sr.color = Color.white;
        }

        void OnMouseDown()
        {
            if (!isInteractable) return;
            if (clickSound != null)
                AudioSource.PlayClipAtPoint(clickSound, transform.position, clickVolume);
            onSelected?.Invoke(this);
        }

        public void MoveTo(Vector3 target, Action onComplete)
        {
            targetPos = target;
            onArrived = onComplete;
            isMoving = true;
        }

        public void PlayExitAndDestroy(bool moveRight, Action onDone)
        {
            SetInteractable(false);
            isMoving = false;
            isAiming = false;
            StopAllCoroutines();
            StartCoroutine(ExitRoutine(moveRight, onDone));
        }

        IEnumerator ExitRoutine(bool moveRight, Action onDone)
        {
            float duration = 0.35f;
            float elapsed = 0f;
            Vector3 startPos = transform.position;
            float direction = moveRight ? 1f : -1f;
            Vector3 endPos = startPos + new Vector3(1.6f * direction, 0f, 0f);
            Color startColor = sr.color;
            float startAngle = transform.eulerAngles.z;
            // Spin out in the direction of travel
            float exitSpin = direction * 110f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);

                transform.position = Vector3.Lerp(startPos, endPos, t);
                transform.rotation = Quaternion.Euler(0f, 0f, startAngle + exitSpin * t);
                // Scale back to normal during exit so it doesn't leave punched
                transform.localScale = Vector3.Lerp(currentScale, baseScale, t);

                float alpha = Mathf.Lerp(1f, 0f, t);
                sr.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                if (label != null)
                    label.color = new Color(
                        label.color.r, label.color.g, label.color.b, alpha);

                yield return null;
            }

            onDone?.Invoke();
            Destroy(gameObject);
        }

        public void SetBallCount(int count)
        {
            data.ballCount = count;
            if (label != null)
                label.text = count.ToString();
        }
    }
}