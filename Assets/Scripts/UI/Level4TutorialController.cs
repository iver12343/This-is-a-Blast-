// Level4TutorialController.cs — full replacement
using UnityEngine;
using System.Collections;

namespace ThisIsBlast
{
    public class Level4TutorialController : MonoBehaviour
    {
        public static Level4TutorialController Instance;

        [Header("Settings")]
        public bool tutorialEnabled = true;

        private const string SAW_KEY = "Level4TutorialSeen";

        private int cubesTapped = 0;
        private bool tutorialRunning = false;
        private bool tutorialDone = false;

        void Awake()
        {
            Instance = this;
        }

        public void StartTutorial(SelectableCube firstCube)
        {
            if (!tutorialEnabled) return;
            if (PlayerPrefs.GetInt(SAW_KEY, 0) == 1) return;
            if (tutorialDone) return;

            tutorialRunning = true;
            cubesTapped = 0;

            StartCoroutine(ShowStep(firstCube, showPanel: true));
        }

        public void OnCubeTapped(SelectableCube tappedCube,
                                 SelectableCube nextCube)
        {
            if (!tutorialRunning) return;

            cubesTapped++;
            Debug.Log($"[L4 Tutorial] cubesTapped={cubesTapped}");

            if (cubesTapped < 3 && nextCube != null)
            {
                // Move spotlight directly to next cube — don't hide first
                // Panel stays visible the whole time
                StartCoroutine(MoveToNext(nextCube));
            }
            else
            {
                // All 3 tapped — now hide everything
                CompleteTutorial();
            }
        }

        IEnumerator MoveToNext(SelectableCube nextCube)
        {
            // Small delay so tapped cube visually starts moving first
            yield return new WaitForSeconds(0.3f);

            if (nextCube == null || nextCube.gameObject == null) yield break;

            Vector3 cubeWorld = nextCube.transform.position;
            Vector3 handWorld = cubeWorld + new Vector3(0.15f, -0.35f, 0f);

            // Move rect + hand to new position — panel stays on
            TutorialSpotlight.Instance.MoveRectTo(cubeWorld, handWorld);
        }

        IEnumerator ShowStep(SelectableCube cube, bool showPanel)
        {
            yield return null;

            if (cube == null || cube.gameObject == null) yield break;

            Vector3 cubeWorld = cube.transform.position;
            Vector3 handWorld = cubeWorld + new Vector3(0.15f, -0.35f, 0f);

            // showPanel=true only on first call — panel then stays until step 3
            TutorialSpotlight.Instance.ShowRect(cubeWorld, handWorld, showPanel);
        }

        void CompleteTutorial()
        {
            tutorialRunning = false;
            tutorialDone = true;

            // Hide everything including panel
            TutorialSpotlight.Instance.Hide();

            PlayerPrefs.SetInt(SAW_KEY, 1);
            PlayerPrefs.Save();

            Debug.Log("[L4 Tutorial] Complete — hiding forever");
        }

        public void ResetTutorial()
        {
            PlayerPrefs.DeleteKey(SAW_KEY);
            tutorialDone = false;
            tutorialRunning = false;
            cubesTapped = 0;
        }
    }
}