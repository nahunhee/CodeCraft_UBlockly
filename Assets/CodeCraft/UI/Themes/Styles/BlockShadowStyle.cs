using System;
using System.Threading;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>Supplies the shadow offset, size and tint used when BlockShape builds its mesh.</summary>
    [Serializable]
    public class BlockShadowStyle
    {
        public bool enabled = true;
        public Color color = new Color(0, 0, 0, .3f);
        [Tooltip("Canvas pixels: X points right, Y points up.")]
        public Vector2 offset = new Vector2(0, -2.5f);
        [Tooltip("Expands the shadow silhouette in pixels; does not change the clickable block.")]
        [Range(0, 12)]
        public float spread;
    }
}
