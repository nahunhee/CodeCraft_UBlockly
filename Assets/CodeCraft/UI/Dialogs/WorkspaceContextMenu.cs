using System;
using UnityEngine;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Places the prefab menu at the pointer and binds actions for the current selection and paste
    /// location.
    /// </summary>
    public class WorkspaceContextMenu
    {
        readonly CodecraftOverlayView overlay;
        readonly Func<Camera> eventCamera;
        CodecraftOverlayView.ContextMenu Window => overlay.contextMenu;
        public bool IsOpen => Window.root && Window.root.activeSelf;

        public WorkspaceContextMenu(CodecraftOverlayView overlay, Func<Camera> eventCamera)
        {
            this.overlay = overlay;
            this.eventCamera = eventCamera;
        }

        public bool Contains(Vector2 screen) => IsOpen && RectTransformUtility.RectangleContainsScreenPoint(Window.panel, screen, eventCamera());
        public void Close() { if (Window.root) Window.root.SetActive(false); }

        public void Show(Vector2 screen, bool hasBlock, bool canPaste, Action copy, Action paste, Action delete)
        {
            var window = Window;
            window.copyButton.gameObject.SetActive(hasBlock);
            window.deleteButton.gameObject.SetActive(hasBlock);
            window.pasteButton.interactable = canPaste;
            void Bind(Button button, Action action) => overlay.SetAction(button, () => { Close(); action(); });
            Bind(window.copyButton, copy);
            Bind(window.pasteButton, paste);
            Bind(window.deleteButton, delete);
            overlay.SetAction(window.backdrop, Close);
            window.root.SetActive(true);
            window.root.transform.SetAsLastSibling();
            LayoutRebuilder.ForceRebuildLayoutImmediate(window.panel);
            var bounds = ((RectTransform)overlay.transform).rect;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)overlay.transform, screen, eventCamera(), out var point);
            float x = Mathf.Clamp(point.x - bounds.xMin, 0, Mathf.Max(0, bounds.width - window.panel.rect.width));
            float y = Mathf.Clamp(bounds.yMax - point.y, 0, Mathf.Max(0, bounds.height - window.panel.rect.height));
            window.panel.anchoredPosition = new Vector2(x, -y);
        }
    }
}
