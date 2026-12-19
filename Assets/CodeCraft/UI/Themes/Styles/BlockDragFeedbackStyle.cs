using System;
using System.Threading;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Defines the drop silhouette and insertion line colors and visibility used by
    /// WorkspaceDragController.
    /// </summary>
    [Serializable]
    public class BlockDragFeedbackStyle
    {
        [Tooltip("One shared silhouette color for every block type. Final alpha also uses GameManager's Drop Preview Opacity.")]
        public Color previewColor = new Color(.6f, .6f, .6f, 1);
        public bool showSnapIndicator = true;
        [Tooltip("Color of the horizontal statement insertion line; independent of Accent.")]
        public Color snapColor = new Color(.75f, .75f, .75f, 1);
        [Range(1, 12)]
        public float lineThickness = 4;
    }
}
