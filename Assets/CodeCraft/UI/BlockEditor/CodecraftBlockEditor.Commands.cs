using System.Linq;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Handles clipboard, history and JSON commands from the toolbar, keyboard and workspace context menu.
    /// </summary>
    public partial class CodecraftBlockEditor
    {
        void WriteClipboard(string value)
        {
            GUIUtility.systemCopyBuffer = value ?? "";
        }

        public void Undo()
        {
            FocusWorkspace();
            Session.Undo();
        }

        public void Redo()
        {
            FocusWorkspace();
            Session.Redo();
        }

        WorkspaceContextMenu contextMenu;
        string ClipboardText => GUIUtility.systemCopyBuffer ?? "";
        public bool CanPaste
        {
            get
            {
                try
                {
                    return WorkspaceDocument.Read(ClipboardText).blocks.Count > 0;
                }
                catch
                {
                    return false;
                }
            }
        }

        public void Copy()
        {
            if (Selected == null)
                return;
            FocusWorkspace();
            Session.Copy(Selected, ClipboardText);
            Status("Stack copied");
        }

        void PasteAt(Vector2 position)
        {
            if (!CanPaste)
                return;
            Safe(() =>
            {
                FocusWorkspace();
                Selected = Session.Paste(ClipboardText, position.x, position.y);
                Status("Pasted blocks");
            });
        }

        public void DeleteSelected()
        {
            if (Selected == null)
                return;
            Safe(() => Session.Delete(Selected));
            Selected = null;
        }

        public string ExportJson() => Session.ExportProgram();
        public void ImportJson(string json)
        {
            Session.ImportProgram(json);
            Stop();
            Selected = null;
            content.anchoredPosition = Vector2.zero;
            Status("JSON loaded");
        }

        public void ShowExportJson()
        {
            PrepareViewTransition();
            dialogs.Json.Show(ExportJson(), false, ImportJson);
        }

        public void ShowLoadJson()
        {
            PrepareViewTransition();
            dialogs.Json.Show("", true, ImportJson);
        }

        public void ShowContextMenu(string blockId, Vector2 screen)
        {
            if (dragging || panelWindow.InputLocked)
                return;
            panelWindow.BringToFront();
            ClosePopups();
            Select(blockId);
            Vector2 position = ToWorkspace(screen);
            contextMenu.Show(screen, blockId != null, CanPaste, Copy, () => PasteAt(position), DeleteSelected);
        }

        internal void ClosePopups()
        {
            contextMenu?.Close();
        }

        public void CenterWorkspace()
        {
            if (dragging)
                return;
            RefreshNow();
            if (renderer.Views.Count == 0)
            {
                content.localScale = Vector3.one;
                content.anchoredPosition = new Vector2(24, -24);
                return;
            }

            float left = renderer.Views.Values.Min(v => v.rect.anchoredPosition.x);
            float top = renderer.Views.Values.Min(v => -v.rect.anchoredPosition.y);
            float right = renderer.Views.Values.Max(v => v.rect.anchoredPosition.x + v.rect.rect.width);
            float bottom = renderer.Views.Values.Max(v => -v.rect.anchoredPosition.y + v.rect.rect.height);
            float width = Mathf.Max(1, right - left), height = Mathf.Max(1, bottom - top);
            float availableWidth = Mathf.Max(1, viewport.rect.width - 100), availableHeight = Mathf.Max(1, viewport.rect.height - 40);
            float scale = Mathf.Clamp(Mathf.Min(availableWidth / width, availableHeight / height), .1f, 1f);
            content.localScale = Vector3.one * scale;
            content.anchoredPosition = new Vector2(20 + (availableWidth - width * scale) * .5f - left * scale, -20 - (availableHeight - height * scale) * .5f + top * scale);
        }
    }
}
