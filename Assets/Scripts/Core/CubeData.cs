using UnityEngine;

namespace ThisIsBlast
{
    [System.Serializable]
    public class CubeData
    {
        public ColorType colorType;
        public int ballCount;
        public Sprite sprite;

        public CubeData(ColorType color, int balls, Sprite spr)
        {
            colorType = color;
            ballCount = balls;
            sprite = spr;
        }
    }
}