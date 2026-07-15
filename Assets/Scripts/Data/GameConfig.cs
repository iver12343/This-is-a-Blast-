using UnityEngine;

namespace ThisIsBlast
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "ThisIsBlast/GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Grid Settings")]
        public float cellSizeX = 0.72f;
        public float cellSizeY = 0.62f;

        [Header("Ball Settings")]
        public float ballSpeed = 15f;
        public int ballDamage = 1;

        [Header("Board Position")]
        public Vector2 boardOffset = new Vector2(0f, 5.5f);
    }
}