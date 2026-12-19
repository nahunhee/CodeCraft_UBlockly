using UnityEngine;
using UnityEngine.EventSystems;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Forwards right-clicks on an inline field to its owning block so the editor can open the block menu.
    /// </summary>
    [DisallowMultipleComponent]
    public class BlockFieldContextMenu : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
                Open(this, eventData);
        }

        internal static void Open(Component field, PointerEventData eventData)
        {
            var block = field.GetComponentInParent<BlockDragHandler>();
            if (block)
                block.OnPointerClick(eventData);
        }
    }
}
