using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace ThisIsBlast
{
    public class LauncherManager : MonoBehaviour
    {
        public static LauncherManager Instance;

        [Header("References")]
        public GameConfig gameConfig;
        public BlockConfig blockConfig;
        public GameObject ballPrefab;

        [Header("VFX")]
        public GameObject ballTrailPrefab;

        [Header("Wait Settings")]
        public float recheckInterval = 0.3f;
        public float maxWaitTime = 30f;

        [SerializeField] private int activeFiringSessions = 0;

        // Session tracking
        private int nextSessionId = 0;
        private HashSet<int> cancelledSessions = new HashSet<int>();

        void Awake() => Instance = this;

        // LauncherManager.cs — replace CancelAll only

        public void CancelAll()
        {
            // Mark all CURRENT sessions as cancelled
            // but DON'T reset nextSessionId — new sessions need unique IDs!
            for (int i = 0; i < nextSessionId; i++)
                cancelledSessions.Add(i);

            StopAllCoroutines();
            activeFiringSessions = 0;

            // Do NOT reset nextSessionId here!
            // nextSessionId = 0; ← THIS WAS THE BUG

            Debug.Log($"🛑 Cancelled sessions 0-{nextSessionId - 1}. Next ID = {nextSessionId}");
        }

        public void LoadCubeAndFire(CubeData data, Vector3 launchPos,
                                    SelectableCube cube,
                                    System.Action onComplete)
        {
            int sessionId = nextSessionId++;
            StartCoroutine(FireRoutine(
                sessionId, data, launchPos, cube, onComplete));
        }

        IEnumerator FireRoutine(int sessionId, CubeData data,
                                Vector3 launchPos, SelectableCube cube,
                                System.Action onComplete)
        {
            activeFiringSessions++;

            // Check if already cancelled
            if (cancelledSessions.Contains(sessionId))
            {
                activeFiringSessions--;
                cancelledSessions.Remove(sessionId);
                onComplete?.Invoke();
                yield break;
            }

            if (!BoardManager.Instance.HasColorAnywhere(data.colorType))
            {
                activeFiringSessions--;
                onComplete?.Invoke();
                yield break;
            }

            // Wait for color to reach bottom row
            float waited = 0f;
            while (!BoardManager.Instance.BottomRowHasColor(data.colorType))
            {
                if (cancelledSessions.Contains(sessionId))
                    goto FireDone;

                if (!BoardManager.Instance.HasColorAnywhere(data.colorType))
                    goto FireDone;

                waited += recheckInterval;
                if (waited >= maxWaitTime) goto FireDone;

                yield return new WaitForSeconds(recheckInterval);
            }

            int total = data.ballCount;
            float interval = Mathf.Lerp(
                0.17f, 0.25f,
                Mathf.InverseLerp(60f, 200f, total));

            Debug.Log($"🔫 Session {sessionId}: Firing {total} " +
                      $"balls of {data.colorType}");

            for (int i = 0; i < total; i++)
            {
                // Check cancel every shot
                if (cancelledSessions.Contains(sessionId))
                    goto FireDone;

                if (!BoardManager.Instance.BottomRowHasColor(data.colorType))
                {
                    if (BoardManager.Instance.HasColorAnywhere(data.colorType))
                    {
                        waited = 0f;
                        while (!BoardManager.Instance.BottomRowHasColor(
                            data.colorType))
                        {
                            if (cancelledSessions.Contains(sessionId))
                                goto FireDone;

                            if (!BoardManager.Instance.HasColorAnywhere(
                                data.colorType))
                                goto FireDone;

                            waited += recheckInterval;
                            if (waited >= maxWaitTime) goto FireDone;

                            yield return new WaitForSeconds(recheckInterval);
                        }
                    }
                    else break;
                }

                Block target = BoardManager.Instance
                    .GetSmartTarget(data.colorType, launchPos);
                if (target == null) break;

                if (cube != null)
                    cube.PointTowards(target.transform.position);

                SpawnBall(data, launchPos, target.transform);

                if (cube != null)
                    cube.DecreaseBallCount();

                yield return new WaitForSeconds(interval);
            }

        FireDone:
            cancelledSessions.Remove(sessionId);

            if (cube != null)
                cube.ResetAim(0.2f);

            yield return new WaitForSeconds(0.3f);

            activeFiringSessions--;
            onComplete?.Invoke();
        }

        void SpawnBall(CubeData data, Vector3 launchPos, Transform target)
        {
            GameObject obj = Instantiate(
                ballPrefab, launchPos, Quaternion.identity);
            Ball ball = obj.GetComponent<Ball>();
            if (ball == null) return;
            ball.Init(
                data.colorType,
                gameConfig.ballDamage,
                gameConfig.ballSpeed,
                target);
        }

        public bool IsFiring() => activeFiringSessions > 0;
    }
}