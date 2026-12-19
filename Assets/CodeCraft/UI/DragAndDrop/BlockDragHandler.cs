using UnityEngine;
using UnityEngine.EventSystems;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Receives pointer events on a block or template and forwards the gesture and grab offset to
    /// CodecraftBlockEditor.
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "CodeCraft.Blocks.UI", "CodeCraft.Blocks.UGUI", "BlockPointer")]
    public class BlockDragHandler : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public CodecraftBlockEditor owner;
        public string id, type;
        public bool template;
        public void OnPointerEnter(PointerEventData e)
        {
            var shape = GetComponent<BlockShape>();
            if (shape)
            {
                shape.hovered = true;
                shape.SetVerticesDirty();
            }
        }

        public void OnPointerExit(PointerEventData e)
        {
            var shape = GetComponent<BlockShape>();
            if (shape)
            {
                shape.hovered = false;
                shape.SetVerticesDirty();
            }
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!template)
                owner.HandleWorkspaceClick(id, e);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            var start = e.pointerPressRaycast.isValid ? e.pressPosition : e.position;
            var grabOffset = Vector2.zero;
            if (template && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform, start, e.pressEventCamera, out var local))
                grabOffset = new Vector2(local.x, -local.y);
            owner.BeginBlockDrag(id, type, template, start, grabOffset);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) owner.DragBlock(e.position);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) owner.EndBlockDrag(e.position);
        }
    }
}
