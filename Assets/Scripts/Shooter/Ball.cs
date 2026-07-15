using UnityEngine;

namespace ThisIsBlast
{
    public class Ball : MonoBehaviour
    {
        private ColorType colorType;
        private int damage;
        private float speed;
        private bool hasHit = false;
        private Rigidbody2D rb;
        private Transform target;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            // In Ball.cs → Awake or Init
            void Awake()
            {
                rb = GetComponent<Rigidbody2D>();

            }
        }

        public void Init(ColorType type, int dmg, float spd, Transform targetBlock)
        {
            colorType = type;
            damage = dmg;
            speed = spd;
            target = targetBlock;

            // Attach trail VFX
            if (LauncherManager.Instance != null &&
                LauncherManager.Instance.ballTrailPrefab != null)
            {
                GameObject trail = Instantiate(
                    LauncherManager.Instance.ballTrailPrefab,
                    transform.position,
                    Quaternion.identity
                );
                trail.transform.SetParent(transform);
                trail.transform.localPosition = Vector3.zero;
            }

            if (target != null)
            {
                Vector2 dir = ((Vector2)target.position -
                                (Vector2)transform.position).normalized;
                rb.linearVelocity = dir * speed;
            }
            else
            {
                rb.linearVelocity = Vector2.up * speed;
            }
        }

        void Update()
        {
            // Retarget if needed
            if (target == null && !hasHit)
            {
                // Target destroyed — find new target
                Block newTarget = BoardManager.Instance
     .GetSmartTarget(colorType, transform.position);

                if (newTarget != null)
                {
                    target = newTarget.transform;
                    Vector2 dir = ((Vector2)target.position -
                                        (Vector2)transform.position).normalized;
                    rb.linearVelocity = dir * speed;
                }
                else
                {
                    Destroy(gameObject);
                }
            }

            // Destroy if out of bounds
            if (Mathf.Abs(transform.position.x) > 20f ||
                Mathf.Abs(transform.position.y) > 20f)
                Destroy(gameObject);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (hasHit) return;
            Block block = other.GetComponent<Block>();
            if (block == null) return;
            hasHit = true;
            if (block.colorType == colorType)
                BoardManager.Instance.BlastBlocks(
                    block.row, block.col, colorType, damage);
            Destroy(gameObject);
        }
    }
}