using System;
using System.Threading;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>Stores the edge settings BlockShape uses when drawing a block outline.</summary>
    [Serializable]
    public class BlockOutlineStyle
    {
        public Color color = new Color(0, 0, 0, .25f), hoverColor = new Color(1, 1, 1, .55f), selectedColor = new Color(1, .88f, .45f);
        [Range(0, 8)]
        public float width = 1.15f, hoverWidth = 1.8f, selectedWidth = 2.4f;
    }
}
