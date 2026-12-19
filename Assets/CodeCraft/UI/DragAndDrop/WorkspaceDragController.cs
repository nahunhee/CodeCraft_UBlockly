using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Tracks one panel's drag gesture, snap candidate and drop preview, then commits a placement or
    /// deletion through WorkspaceSession.
    /// </summary>
    internal sealed class WorkspaceDragController
    {
        readonly CodecraftBlockEditor editor;
        readonly WorkspaceRenderer renderer;
        readonly BlockWidgetFactory widgets;
        readonly CodecraftPanelWindow panelWindow;
        readonly UnityEngine.UI.Image snapIndicator;
        readonly UnityEngine.UI.Outline snapOutline;
        WorkspaceSession Session => editor.Session;
        RectTransform content => editor.Content;
        RectTransform viewport => editor.Viewport;

        public WorkspaceDragController(CodecraftBlockEditor editor, WorkspaceRenderer renderer,
            BlockWidgetFactory widgets, CodecraftPanelWindow panelWindow)
        {
            this.editor = editor;
            this.renderer = renderer;
            this.widgets = widgets;
            this.panelWindow = panelWindow;
            snapIndicator = editor.PanelView.connectionPreview;
            snapOutline = snapIndicator ? snapIndicator.GetComponent<UnityEngine.UI.Outline>() : null;
        }

        Vector2 dragOrigin;
        Vector2 dragStart;
        Vector2 panStart;
        Vector2 panOrigin;
        public bool IsDragging { get; private set; }
        bool dragTemplate;
        bool panActive;
        bool trashHovered;
        Color trashOriginalColor;
        string dragId;
        string dragType;
        string snapParent;
        string snapSlot;
        RectTransform dragLayer;
        readonly HashSet<string> dragNodes = new HashSet<string>();
        public Vector2 ToWorkspace(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(content, screen, EventCamera, out var p);
            return new Vector2(p.x, -p.y);
        }

        public Vector2 BlockScreenPosition(string id)
        {
            return RectTransformUtility.WorldToScreenPoint(EventCamera, renderer.Views[id].rect.TransformPoint(new Vector3(Mathf.Min(50, renderer.Views[id].width / 2), -22)));
        }

        public Vector2 SocketScreenPosition(string id, string slot)
        {
            var v = renderer.Views[id];
            var p = v.slots[slot];
            return RectTransformUtility.WorldToScreenPoint(EventCamera, v.rect.TransformPoint(new Vector3(p.x, -p.y)));
        }

        public void BeginBlockDrag(string id, string type, bool template, Vector2 screen, Vector2 grabOffset = default)
        {
            if (panelWindow && (panelWindow.IsInteracting || panelWindow.InputLocked))
                return;
            if (panelWindow)
                panelWindow.BringToFront();
            editor.ClosePopups();
            CancelDrag();
            IsDragging = true;
            dragId = id;
            dragType = type;
            dragTemplate = template;
            dragStart = ToWorkspace(screen);
            CaptureDragLayout();
            // Keep the workspace zoom and origin, but draw above both viewport and window masks.
            dragLayer = widgets.CreateRect("BlockDragLayer", content, 0, 0, 0, 0);
            dragLayer.SetParent(editor.transform, true);
            var group = dragLayer.gameObject.AddComponent<CanvasGroup>();
            group.alpha = editor.Settings.draggedBlockOpacity;
            group.blocksRaycasts = false;
            group.interactable = false;
            if (template)
            {
                var node = Session.NewNode(type);
                templateNode = node;
                dragOrigin = dragStart - grabOffset;
                renderer.DrawTemplate(node, dragLayer, dragOrigin, true);
            }
            else
            {
                editor.Select(id);
                dragOrigin = new Vector2(renderer.Views[id].rect.anchoredPosition.x, -renderer.Views[id].rect.anchoredPosition.y);
                Collect(id);
                foreach (var n in dragNodes)
                    renderer.Views[n].rect.SetParent(dragLayer, false);
            }
        }

        void Collect(string id)
        {
            dragNodes.Add(id);
            foreach (var child in Session.Document.Get(id).links.Values)
                Collect(child);
        }

        public void DragBlock(Vector2 screen)
        {
            if (!IsDragging)
                return;
            var delta = ToWorkspace(screen) - dragStart;
            dragLayer.position = content.TransformPoint(delta.x, -delta.y, 0);

            snapParent = null;
            snapSlot = null;
            SetTrashHovered(IsOverTrash(screen));
            if (trashHovered)
            {
                ClearDropPreview();
                if (snapIndicator) snapIndicator.gameObject.SetActive(false);
                return;
            }

            float best = editor.Settings.snapDistance / content.localScale.x;
            var def = Session.Catalog[dragType];
            foreach (var pair in renderer.Views)
            {
                if (dragNodes.Contains(pair.Key))
                    continue;
                var b = Session.Document.Get(pair.Key);
                foreach (var slot in dragBaseLayouts[pair.Key].slots)
                {
                    bool valid;
                    if (slot.Key == "$next")
                        valid = !def.IsValue && !def.hat;
                    else
                    {
                        var input = Session.Document.Inputs(b, Session.Catalog).First(i => i.name == slot.Key);
                        valid = input.kind == SocketKind.Statement ? !def.IsValue && !def.hat : def.IsValue && WorkspaceDocument.Accepts(input.check, def.output);
                    }

                    if (!valid)
                        continue;
                    var origin = dragBasePositions[pair.Key];
                    var at = new Vector2(origin.x, -origin.y) + slot.Value;
                    float dist = Vector2.Distance(dragOrigin + delta, at);
                    if (dist < best)
                    {
                        best = dist;
                        snapParent = pair.Key;
                        snapSlot = slot.Key;
                    }
                }
            }

            if (!RectTransformUtility.RectangleContainsScreenPoint(viewport, screen, EventCamera))
                snapParent = snapSlot = null;
            if (snapParent != null)
                UpdateDropPreview();
            else
                ClearDropPreview();
            // Value sockets already show the block's exact silhouette in DropPreview.
            // A rectangular input highlight would cover its rounded or hexagonal edges.
            bool showInsertionLine = snapParent != null && !def.IsValue && editor.CurrentTheme.dragFeedback.showSnapIndicator;
            if (snapIndicator) snapIndicator.gameObject.SetActive(showInsertionLine);
            if (showInsertionLine && snapIndicator)
            {
                var v = renderer.Views[snapParent];
                var p = dragBaseLayouts[snapParent].slots[snapSlot];
                snapIndicator.rectTransform.anchoredPosition = v.rect.anchoredPosition + new Vector2(p.x, -p.y);
                snapIndicator.rectTransform.sizeDelta = new Vector2(Mathf.Min(200, v.width - p.x), editor.CurrentTheme.dragFeedback.lineThickness);
                var tint = editor.CurrentTheme.dragFeedback.snapColor;
                snapIndicator.color = tint;
                if (snapOutline) { snapOutline.effectColor = tint; snapOutline.enabled = false; }
                snapIndicator.transform.SetAsLastSibling();
            }
        }

        public void EndBlockDrag(Vector2 screen)
        {
            if (!IsDragging)
                return;
            DragBlock(screen);
            if (trashHovered)
            {
                bool discardTemplate = dragTemplate;
                string id = dragId;
                CancelDrag();
                if (!discardTemplate)
                {
                    editor.Safe(() => Session.Delete(id));
                    editor.Select(null);
                    editor.Status("Deleted blocks · Undo restores them");
                }

                return;
            }

            var position = dragOrigin + ToWorkspace(screen) - dragStart;
            bool inside = RectTransformUtility.RectangleContainsScreenPoint(viewport, screen, EventCamera);
            var parent = snapParent;
            var slot = snapSlot;
            if (inside)
                editor.Safe(() =>
                {
                    if (dragTemplate)
                    {
                        var node = Session.NewNode(dragType, position.x, position.y);
                        Session.Edit("Add / connect " + Session.Catalog[dragType].label, d =>
                        {
                            d.blocks.Add(node);
                            if (parent != null)
                                Session.Connect(d, node.id, parent, slot);
                        });
                        editor.Select(node.id);
                    }
                    else
                        Session.Place(dragId, position.x, position.y, parent, slot);
                    editor.Status(parent == null ? "Block placed" : "Connected · Undo restores the entire change");
                });
            CancelDrag();
        }

        public void CancelDrag()
        {
            SetTrashHovered(false);
            ClearDropPreview();
            foreach (var id in dragNodes)
                renderer.Views[id].rect.SetParent(content, false);
            RestoreDragLayout(true);
            IsDragging = false;
            snapParent = snapSlot = null;
            dragNodes.Clear();
            dragBasePositions.Clear();
            dragBaseLayouts.Clear();
            templateNode = null;
            if (dragLayer)
            {
                dragLayer.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(dragLayer.gameObject);
                dragLayer = null;
            }

            if (snapIndicator) snapIndicator.gameObject.SetActive(false);
            editor.RequestRedraw();
        }

        bool IsOverTrash(Vector2 screen) => editor.PanelView && editor.PanelView.trashTarget && RectTransformUtility.RectangleContainsScreenPoint(editor.PanelView.trashTarget.rectTransform, screen, EventCamera);
        void SetTrashHovered(bool hovered)
        {
            if (trashHovered == hovered)
                return;
            trashHovered = hovered;
            if (!editor.PanelView || !editor.PanelView.trashTarget)
                return;

            var background = editor.PanelView.trashTarget;
            if (hovered)
            {
                trashOriginalColor = background.color;
                background.color = editor.PanelView.trashHoverColor;
            }
            else
            {
                background.color = trashOriginalColor;
            }

            if (!editor.PanelView.trashIcon) return;
            editor.PanelView.trashIcon.overrideSprite = hovered ? editor.PanelView.trashOpenSprite : null;
        }

        public void BeginPanAt(Vector2 screen)
        {
            editor.ClosePopups();
            if (panelWindow && (panelWindow.IsInteracting || panelWindow.InputLocked))
                return;
            if (panelWindow)
                panelWindow.BringToFront();
            panActive = true;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, screen, EventCamera, out panStart);
            panOrigin = content.anchoredPosition;
        }

        public void EndPan() => panActive = false;
        public void PanAt(Vector2 screen)
        {
            if (panActive && RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, screen, EventCamera, out var local))
                content.anchoredPosition = panOrigin + local - panStart;
        }

        public void Zoom(float delta, Vector2 screen)
        {
            if (IsDragging || Mathf.Approximately(delta, 0))
                return;
            var before = ToWorkspace(screen);
            float scale = Mathf.Clamp(content.localScale.x * (delta > 0 ? 1.1f : .9f), .1f, 1.5f);
            content.localScale = Vector3.one * scale;
            var after = ToWorkspace(screen);
            content.anchoredPosition += new Vector2(after.x - before.x, -after.y + before.y) * scale;
        }

        readonly Dictionary<string, Vector2> dragBasePositions = new Dictionary<string, Vector2>();
        readonly Dictionary<string, BlockVisualLayout> dragBaseLayouts = new Dictionary<string, BlockVisualLayout>();
        GameObject dropPreview;
        string previewCandidate;
        BlockNode templateNode;
        public GameObject DropPreview => dropPreview;
        public Camera EventCamera
        {
            get
            {
                var root = editor.transform.GetComponentInParent<Canvas>()?.rootCanvas;
                return !root || root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            }
        }

        void CaptureDragLayout()
        {
            dragBasePositions.Clear();
            dragBaseLayouts.Clear();
            foreach (var pair in renderer.Views)
            {
                dragBasePositions[pair.Key] = pair.Value.rect.anchoredPosition;
                dragBaseLayouts[pair.Key] = renderer.MeasureVisual(pair.Key);
            }
        }

        void RestoreDragLayout(bool includeDragged)
        {
            foreach (var pair in dragBasePositions)
                if ((includeDragged || !dragNodes.Contains(pair.Key)) && renderer.Views.TryGetValue(pair.Key, out var view) && dragBaseLayouts.TryGetValue(pair.Key, out var layout))
                    ApplyPreviewLayout(view, new Vector2(pair.Value.x, -pair.Value.y), layout);
        }

        void ApplyPreviewLayout(WorkspaceRenderer.BlockViewState view, Vector2 position, BlockVisualLayout layout)
        {
            view.rect.anchoredPosition = new Vector2(position.x, -position.y);
            view.rect.sizeDelta = new Vector2(layout.width, layout.height);
            view.shape.SetGeometry(layout.width, layout.height, layout.bodies);
            for (int i = 0; i < layout.items.Count; i++)
            {
                var item = layout.items[i];
                var element = view.rect.Find(WorkspaceRenderer.InlinePartName(item, i)) as RectTransform;
                if (!element)
                    continue;
                element.gameObject.SetActive(!item.connected);
                if (item.connected)
                    continue;
                element.anchoredPosition = new Vector2(item.rect.x, -item.rect.y);
                element.sizeDelta = item.rect.size;
                var input = element.GetComponent<TMPro.TMP_InputField>();
                if (input)
                    input.textComponent.rectTransform.sizeDelta = new Vector2(item.rect.width - 16, 29);
                var dropdown = element.GetComponent<TMPro.TMP_Dropdown>();
                if (dropdown)
                    dropdown.captionText.rectTransform.sizeDelta = new Vector2(item.rect.width - 28, 29);
            }
        }

        void ClearDropPreview()
        {
            editor.PruneThemeBindings();
            if (dropPreview)
            {
                dropPreview.SetActive(false);
                UnityEngine.Object.Destroy(dropPreview);
            }

            dropPreview = null;
            previewCandidate = null;
            RestoreDragLayout(false);
        }

        bool UpdateDropPreview()
        {
            string candidate = snapParent + ":" + snapSlot;
            if (previewCandidate == candidate && dropPreview)
                return true;
            ClearDropPreview();
            if (snapParent == null)
                return false;
            var draft = Session.Document.Clone();
            string moving = dragTemplate ? templateNode.id : dragId;
            if (dragTemplate)
                draft.blocks.Add(templateNode.Clone());
            try
            {
                Session.Connect(draft, moving, snapParent, snapSlot);
                draft.Validate(Session.Catalog);
            }
            catch (InvalidOperationException)
            {
                snapParent = snapSlot = null;
                return false;
            }

            var layouts = new Dictionary<string, BlockVisualLayout>();
            BlockVisualLayout Measure(string id)
            {
                if (layouts.TryGetValue(id, out var cached))
                    return cached;
                var node = draft.Get(id);
                var result = BlockVisualLayout.Measure(node, Session.Catalog[node.type], draft.Inputs(node, Session.Catalog), Measure, renderer.MeasureText, theme: editor.CurrentTheme);
                layouts[id] = result;
                return result;
            }

            var container = widgets.CreateRect("DropPreview", content, 0, 0, 4000, 4000);
            dropPreview = container.gameObject;
            var opacity = container.gameObject.AddComponent<CanvasGroup>();
            opacity.alpha = editor.Settings.dropPreviewOpacity;
            opacity.blocksRaycasts = false;
            opacity.interactable = false;
            var ghosts = new HashSet<string>(dragTemplate ? new[]{templateNode.id} : dragNodes);
            void Place(string id, Vector2 at)
            {
                var node = draft.Get(id);
                var definition = Session.Catalog[node.type];
                var layout = Measure(id);
                if (ghosts.Contains(id))
                {
                    var rect = widgets.CreateRect("Preview_" + node.type, container, at.x, at.y, layout.width, layout.height);
                    var shape = renderer.DrawShape(rect, definition, layout, editor.CurrentTheme.dragFeedback.previewColor);
                    shape.raycastTarget = false;
                }
                else if (renderer.Views.TryGetValue(id, out var view))
                    ApplyPreviewLayout(view, at, layout);
                foreach (var child in layout.children)
                    Place(node.Link(child.Key), at + child.Value);
            }

            foreach (var root in draft.Roots)
                Place(root.id, new Vector2(root.x, root.y));
            previewCandidate = candidate;
            dropPreview.transform.SetAsLastSibling();
            return true;
        }
    }
}
