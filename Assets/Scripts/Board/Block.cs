using UnityEngine;
using TMPro;
using System.Collections;

namespace ThisIsBlast
{
    public class Block : MonoBehaviour
    {
        [HideInInspector] public ColorType colorType;
        [HideInInspector] public int row;
        [HideInInspector] public int col;

        private SpriteRenderer sr;
        private TextMeshPro hpText;
        private int hp;

        public bool isFalling = false;

        [Header("Audio")]
        public AudioClip destroySound;
        public AudioClip hitSound;

        [Range(0f, 1f)]
        public float destroyVolume = 1f;

        [Range(0f, 1f)]
        public float hitVolume = 0.7f;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            hpText = GetComponentInChildren<TextMeshPro>();
        }

        public void Init(ColorType type, Sprite sprite, int startHP, int r, int c)
        {
            colorType = type;
            row = r;
            col = c;
            hp = startHP;
            sr.sprite = sprite;
            UpdateHPText();
        }

        public void TakeDamage(int damage)
        {
            hp -= damage;
            UpdateHPText();
            StartCoroutine(FlashRoutine());
            SpawnVFX(BoardManager.Instance.blockHitVFX);

            // Play hit sound
            PlaySound(hitSound, hitVolume);

            if (hp <= 0) DestroyBlock();
        }

        void UpdateHPText()
        {
            if (hpText != null)
                hpText.text = hp.ToString();
        }

        IEnumerator FlashRoutine()
        {
            sr.color = new Color(1f, 1f, 1f, 0.4f);
            yield return new WaitForSeconds(0.06f);
            sr.color = Color.white;
        }

        public void DestroyBlock()
        {
            SpawnVFX(BoardManager.Instance.blockDestroyVFX);
            ProgressBar.Instance?.OnBlockDestroyed();

            // Play destroy sound at position
            // Uses PlayClipAtPoint so sound plays even after object is destroyed
            if (destroySound != null)
                AudioSource.PlayClipAtPoint(
                    destroySound,
                    transform.position,
                    destroyVolume);

            BoardManager.Instance.ClearCell(row, col);
            StopAllCoroutines();
            Destroy(gameObject);
        }

        void PlaySound(AudioClip clip, float volume)
        {
            if (clip == null) return;
            AudioSource.PlayClipAtPoint(
                clip,
                transform.position,
                volume);
        }

        public IEnumerator FallTo(Vector2 targetPos, int newRow, float speed = 8f)
        {
            isFalling = true;
            row = newRow;

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null && !sr.enabled &&
                newRow < BoardManager.Instance.rows)
                sr.enabled = true;

            while (this != null &&
                   gameObject != null &&
                   Vector2.Distance(transform.position, targetPos) > 0.01f)
            {
                if (this == null || gameObject == null) yield break;
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    targetPos,
                    speed * Time.deltaTime
                );
                yield return null;
            }

            if (this == null || gameObject == null) yield break;
            transform.position = targetPos;
            isFalling = false;
        }

        void SpawnVFX(GameObject prefab)
        {
            if (prefab == null) return;
            GameObject fx = Instantiate(
                prefab,
                transform.position,
                Quaternion.identity
            );
            Destroy(fx, 1f);
        }
    }
}