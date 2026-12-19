using System;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Shows exported text or passes edited JSON to the import callback, keeping invalid input visible for
    /// correction.
    /// </summary>
    public class WorkspaceJsonDialog
    {
        readonly CodecraftOverlayView overlay;
        CodecraftOverlayView.JsonWindow Window => overlay.json;
        public RectTransform View => Window.root.activeSelf ? Window.panel : null;

        public WorkspaceJsonDialog(CodecraftOverlayView overlay) { this.overlay = overlay; }
        public void Close() { if (Window.root) Window.root.SetActive(false); }

        public void Show(string json, bool importing, Action<string> load)
        {
            var window = Window;
            window.input.SetTextWithoutNotify(json);
            window.input.readOnly = !importing;
            window.error.text = "";
            window.exportHeading.SetActive(!importing);
            window.loadHeading.SetActive(importing);
            window.loadButton.gameObject.SetActive(importing);
            overlay.SetAction(window.copyButton, () => GUIUtility.systemCopyBuffer = window.input.text);
            overlay.SetAction(window.closeButton, Close);
            overlay.SetAction(window.loadButton, () =>
            {
                try { load(window.input.text); Close(); }
                catch (Exception exception) { window.error.text = exception.Message; }
            });
            window.root.SetActive(true);
            window.root.transform.SetAsLastSibling();
            window.input.Select();
            window.input.ActivateInputField();
        }
    }
}
