using UnityEngine;

namespace ThisIsBlast
{
    public class FrameScaler : MonoBehaviour
    {
        [Header("References")]
        public BoardManager board;

        [Header("Manual Scale Override")]
        public Vector3 manualScale = new Vector3(1.46910059f, 1.12672627f, 1f);

        [Header("Position Offset")]
        public Vector2 positionOffset = new Vector2(0f, 0f);

        void Start()
        {
            ApplyFrame();
        }

        void ApplyFrame()
        {
            // Apply your exact scale
            transform.localScale = manualScale;

            // Center on board
            transform.position = new Vector3(
                board.gameConfig.boardOffset.x + positionOffset.x,
                board.gameConfig.boardOffset.y + positionOffset.y,
                0f
            );
        }
    }
}