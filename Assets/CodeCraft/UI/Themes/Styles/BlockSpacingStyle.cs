using System;
using System.Threading;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Defines gaps used by the library and layout engine when positioning templates and connected blocks.
    /// </summary>
    [Serializable]
    public class BlockSpacingStyle
    {
        [Min(0)]
        public float paletteGap = 18;
        [Tooltip("Gap between connected statements. Zero keeps puzzle tabs interlocked.")]
        [Range(0, 24)]
        public float connectedStackGap;
        [Min(0)]
        public float inlineGap = 8;
        [Range(2, 24)]
        public float headerPadding = 6;
        [Range(16, 64)]
        public float bodyIndent = 22;
        [Min(16)]
        public float minimumBodyHeight = 34;
    }
}
