using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Observes RunSession events and shows their values in a floating panel that handles drag and resize
    /// gestures.
    /// </summary>
    public class CodecraftDebugWindow : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        public ScrollRect scroll;
        public TMP_Text output;
        public RectTransform resizeHandle;

        readonly Queue<string> lines = new Queue<string>();
        int sequence;
        bool dirty;
        float nextRefresh;
        Vector2 preferredSize, workspaceSize;
        Vector2 pressPoint, startPosition, startSize;
        bool resizing;
        RectTransform Window => (RectTransform)transform;
        RectTransform Workspace => (RectTransform)transform.parent;
        bool AtBottom => scroll.content.rect.height <= scroll.viewport.rect.height || scroll.verticalNormalizedPosition < .02f;

        public void Toggle() => gameObject.SetActive(!gameObject.activeSelf);

        internal void Clear()
        {
            lines.Clear();
            sequence = 0;
            dirty = true;
            scroll.verticalNormalizedPosition = 0;
        }

        internal void Watch(RunSession runner, BlockCatalog catalog)
        {
            runner.Logged += (flow, block, inputs, result) =>
            {
                var target = flow.actor.host.Target as GameObject;
                string name = target ? target.name : "null";
                if (flow.actor.clone) name += " #" + (flow.actor.id - 1);
                if (flow.error != null)
                {
                    string label = block == null ? "Error" : BlockPresentation.Label(catalog[block.type]);
                    Error(name, label + " · " + flow.error);
                    return;
                }

                var definition = catalog[block.type];
                string variable = block.Field("VAR");
                if (!definition.IsValue && !string.IsNullOrEmpty(variable))
                    runner.Variables.TryGetValue(variable, out result);
                string template = BlockPresentation.Message(block, definition, definition.inputs);
                string message = Regex.Replace(template, @"\{(\w+)\}", match =>
                {
                    string key = match.Groups[1].Value;
                    if (inputs != null && inputs.TryGetValue(key, out var value)) return Preview(value);
                    return block.Link(key) == null ? block.Field(key) : "...";
                });
                string valueText = result == null ? null : Preview(result);
                if (message == valueText) message = BlockPresentation.Label(definition);
                string suffix = result == null ? "" : "  <color=#FFD384>= " + Plain(valueText) + "</color>";
                Append(name, Plain(message.Trim()) + suffix);
            };
        }

        // Snapshot mutable lists at execution time and keep each line short.
        static string Preview(BlockValue value)
        {
            if (value?.Raw is List<BlockValue> list)
                return "[" + string.Join(", ", list.Take(5).Select(item => item?.Raw is List<BlockValue> ? "[...]" : Preview(item)))
                    + (list.Count > 5 ? ", ...]" : "]");
            string text = value?.ToString() ?? "none";
            return text.Length > 60 ? text.Substring(0, 60) + "..." : text;
        }

        static string Plain(string text) => text.Replace("<", "<\u200B").Replace('\n', ' ').Replace('\r', ' ');

        internal void Error(string name, string message)
        {
            string details = Regex.Replace(message, @" \[block [^\]]*\]", "");
            Append(name, "<color=#FF9695>" + Plain(details) + "</color>");
        }

        void Append(string name, string message)
        {
            if (lines.Count == 100) lines.Dequeue();
            lines.Enqueue($"<color=#90A7C6>{++sequence:000}</color>   <color=#63DFD4>{Plain(name)}</color>   {message}");
            dirty = true;
        }

        void Awake() => preferredSize = Window.sizeDelta;

        void OnEnable()
        {
            nextRefresh = 0;
            FitToWorkspace();
        }

        void LateUpdate()
        {
            if (workspaceSize != Workspace.rect.size) FitToWorkspace();
            if (!dirty || Time.unscaledTime < nextRefresh) return;
            dirty = false;
            nextRefresh = Time.unscaledTime + .1f;
            bool follow = AtBottom;
            output.text = lines.Count == 0 ? "Run your blocks to see the log." : string.Join("\n", lines);
            if (follow) ScrollToLatest();
        }

        void ScrollToLatest()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.verticalNormalizedPosition = 0;
        }

        void SetSize(Vector2 size)
        {
            if (Window.sizeDelta == size) return;
            bool follow = AtBottom;
            Window.sizeDelta = size;
            if (follow) ScrollToLatest();
        }

        // Top-right anchors keep the log beside the toolbar when the library changes width.
        void FitToWorkspace()
        {
            workspaceSize = Workspace.rect.size;
            SetSize(Vector2.Min(preferredSize, workspaceSize - new Vector2(16, 66)));
            MoveTo(Window.anchoredPosition);
        }

        void MoveTo(Vector2 position)
        {
            var space = workspaceSize - Window.sizeDelta;
            Window.anchoredPosition = new Vector2(Mathf.Clamp(position.x, 8 - space.x, -8),
                Mathf.Clamp(position.y, 8 - space.y, -58));
        }

        public void OnBeginDrag(PointerEventData e)
        {
            resizing = resizeHandle && RectTransformUtility.RectangleContainsScreenPoint(resizeHandle, e.pressPosition, e.pressEventCamera);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Workspace, e.pressPosition, e.pressEventCamera, out pressPoint);
            startPosition = Window.anchoredPosition;
            startSize = Window.sizeDelta;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Workspace, e.position, e.pressEventCamera, out var point))
                return;
            var delta = point - pressPoint;
            if (!resizing)
            {
                MoveTo(startPosition + delta);
                return;
            }

            // Keep the top-left corner fixed despite the window's top-right pivot.
            var topLeft = startPosition - Vector2.right * startSize.x;
            var available = new Vector2(-topLeft.x - 8, workspaceSize.y + topLeft.y - 8);
            var requested = startSize + new Vector2(delta.x, -delta.y);
            preferredSize = Vector2.Min(available, Vector2.Max(new Vector2(240, 132), requested));
            SetSize(preferredSize);
            Window.anchoredPosition = topLeft + Vector2.right * preferredSize.x;
        }
    }
}
