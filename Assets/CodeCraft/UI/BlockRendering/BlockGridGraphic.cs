using UnityEngine;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// A MaskableGraphic that draws the workspace grid in the canvas mesh and respects viewport clipping.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class BlockGridGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            for (float x = 0; x < rect.width && vh.currentVertCount < 64000; x += 24)
                for (float y = 0; y < rect.height && vh.currentVertCount < 64000; y += 24)
                {
                    int i = vh.currentVertCount;
                    vh.AddVert(new Vector3(x, -y), color, Vector2.zero);
                    vh.AddVert(new Vector3(x + 2, -y), color, Vector2.zero);
                    vh.AddVert(new Vector3(x + 2, -y - 2), color, Vector2.zero);
                    vh.AddVert(new Vector3(x, -y - 2), color, Vector2.zero);
                    vh.AddTriangle(i, i + 1, i + 2);
                    vh.AddTriangle(i, i + 2, i + 3);
                }
        }
    }
}
