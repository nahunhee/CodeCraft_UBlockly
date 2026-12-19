using UnityEngine;
using UnityEngine.EventSystems;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Receives Unity drag events on the divider and asks CodecraftBlockEditor to resize the library.
    /// </summary>
    public class LibraryResizeHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        CodecraftBlockEditor editor;
        int? pointerId;
        float startX, startWidth;

        public bool IsDragging => pointerId.HasValue;

        void Awake() => editor = GetComponentInParent<CodecraftBlockEditor>();
        void OnDisable() => pointerId = null;

        public void OnBeginDrag(PointerEventData e)
        {
            if (IsDragging || e.button != PointerEventData.InputButton.Left || !editor) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(editor.PanelView.body, e.pressPosition, e.pressEventCamera, out var point)) return;
            pointerId = e.pointerId;
            startX = point.x;
            startWidth = editor.PanelView.libraryPanel.rect.width;
        }

        public void OnDrag(PointerEventData e)
        {
            if (pointerId != e.pointerId) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(editor.PanelView.body, e.position, e.pressEventCamera, out var point))
                editor.ResizeLibrary(startWidth + point.x - startX);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (pointerId == e.pointerId) pointerId = null;
        }
    }
}
