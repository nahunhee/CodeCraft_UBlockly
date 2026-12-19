using TMPro;
using UnityEngine.EventSystems;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Extends TMP_Dropdown to route right-clicks to BlockFieldContextMenu while preserving normal
    /// dropdown selection.
    /// </summary>
    public class BlockFieldDropdown : TMP_Dropdown
    {
        public override void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
                BlockFieldContextMenu.Open(this, eventData);
            else
                base.OnPointerClick(eventData);
        }
    }
}
