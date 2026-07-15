using UnityEngine;

namespace ThisIsBlast
{
    [CreateAssetMenu(fileName = "BlockConfig", menuName = "ThisIsBlast/BlockConfig")]
    public class BlockConfig : ScriptableObject
    {
        [System.Serializable]
        public class ColorEntry
        {
            public ColorType colorType;
            public Sprite sprite;
        }

        [Header("All 15 Block Color Sprites")]
        public ColorEntry[] colorEntries;

        public Sprite GetSprite(ColorType type)
        {
            foreach (var entry in colorEntries)
                if (entry.colorType == type)
                    return entry.sprite;
            return null;
        }
    }
}