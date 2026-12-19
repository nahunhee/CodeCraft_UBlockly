using UnityEngine;
using UnityEngine.EventSystems;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Forwards title bar and resize handle gestures to CodecraftPanelWindow using the initiating
    /// pointer's ID.
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "CodeCraft.Blocks.UI", "CodeCraft.Blocks.UGUI", "PanelWindowHandle")]
    public class PanelWindowInputHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public CodecraftPanelWindow window;
        public bool isResizeHandle;

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && window && window.enabled && !window.IsInteracting)
                window.BringToFront();
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (window)
                window.BeginInteraction(isResizeHandle, e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (window)
                window.Drag(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (window)
                window.EndInteraction(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (window)
                window.EndInteraction(e);
        }
    }
}
