using UnityEngine;
using UnityEngine.EventSystems;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Forwards background clicks, drags and scroll events to CodecraftBlockEditor for selection, panning
    /// and zoom.
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "CodeCraft.Blocks.UI", "CodeCraft.Blocks.UGUI", "WorkspacePointer")]
    public class WorkspaceNavigationHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler, IPointerClickHandler
    {
        public CodecraftBlockEditor owner;
        public void OnBeginDrag(PointerEventData e)
        {
            owner.BeginPan(e);
        }

        public void OnDrag(PointerEventData e)
        {
            owner.Pan(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            owner.EndPan();
        }

        public void OnScroll(PointerEventData e)
        {
            owner.Zoom(e.scrollDelta.y, e.position);
        }

        public void OnPointerClick(PointerEventData e)
        {
            owner.HandleWorkspaceClick(null, e);
        }
    }
}
