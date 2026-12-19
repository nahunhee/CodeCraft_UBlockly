using System;
using System.Threading;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Supplies BlockTheme colors and blends for block states such as disabled, running and failed.
    /// </summary>
    [Serializable]
    public class BlockStateStyle
    {
        public Color disabledColor = new Color(.208f, .255f, .333f), runningColor = Color.white, errorColor = new Color(.808f, .298f, .365f);
        [Range(0, 1)]
        public float disabledBlend = .7f, runningBlend = .28f;
    }
}
