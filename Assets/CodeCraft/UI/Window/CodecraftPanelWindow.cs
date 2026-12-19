using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Moves, resizes and constrains the panel RectTransform in its parent canvas in response to
    /// PanelWindowInputHandler gestures.
    /// </summary>
    [DefaultExecutionOrder(-9500), DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public class CodecraftPanelWindow : MonoBehaviour
    {
        public bool allowMove = true, allowResize = true;
        [UnityEngine.Serialization.FormerlySerializedAs("keepInsideParent")]
        [Tooltip("Optional stricter mode. Normally the window may extend outside, with part of its title bar still reachable.")]
        public bool keepFullyInsideParent;
        [Tooltip("Canvas units of the title bar that must remain visible when the window is moved off screen.")]
        public Vector2 minimumVisibleTitleBar = new Vector2(120, 24);
        [Tooltip("Canvas units. On smaller canvases the available space takes priority.")]
        public Vector2 minimumSize = new Vector2(900, 560);
        [Tooltip("Zero on an axis means no additional maximum; parent bounds still apply.")]
        public Vector2 maximumSize = Vector2.zero;
        [Tooltip("Used only when the panel is spawned without a Canvas parent.")]
        public Vector2 initialSize = new Vector2(1240, 760);
        public bool IsInteracting => pointerId != int.MinValue;
        public bool InputLocked { get; private set; }

        public RectTransform RectTransform => (RectTransform)transform;
        public RectTransform Bounds => transform.parent as RectTransform;
        readonly Vector3[] corners = new Vector3[4];
        int pointerId = int.MinValue;
        bool resizing;
        Vector2 startPoint;
        Rect startRect;
        RectTransform gestureParent;
        Camera gestureCamera;
        Vector2? presentationMinimum;
        RectTransform titleBar;
        internal void SetPresentationLimits(Vector2? minimum, bool inputLocked)
        {
            presentationMinimum = minimum;
            InputLocked = inputLocked;
        }

        void Awake()
        {
            EnsureCanvasParent();
            ConstrainToParent();
        }

        void LateUpdate()
        {
            if (!IsInteracting)
                ConstrainToParent();
        }

        void OnDisable() => CancelInteraction();
        void OnApplicationFocus(bool focused)
        {
            if (!focused)
                CancelInteraction();
        }

        void OnValidate()
        {
            minimumSize = new Vector2(Mathf.Max(320, minimumSize.x), Mathf.Max(240, minimumSize.y));
            maximumSize = new Vector2(Mathf.Max(0, maximumSize.x), Mathf.Max(0, maximumSize.y));
            initialSize = new Vector2(Mathf.Max(320, initialSize.x), Mathf.Max(240, initialSize.y));
            minimumVisibleTitleBar = Vector2.Max(new Vector2(96, 16), minimumVisibleTitleBar);
        }

        public void EnsureCanvasParent()
        {
            if (GetComponentInParent<Canvas>())
                return;
            var host = new GameObject("CodeCraftCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .5f;
            transform.SetParent(host.transform, false);
            var rect = RectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = initialSize;
            rect.anchoredPosition = Vector2.zero;
        }

        public void BringToFront()
        {
            GetComponent<CodecraftBlockEditor>()?.FocusWorkspace();
            transform.SetAsLastSibling();
        }

        public Rect ParentSpaceRect()
        {
            if (!Bounds)
                return new Rect(Vector2.zero, RectTransform.rect.size);
            RectTransform.GetWorldCorners(corners);
            Vector2 min = Bounds.InverseTransformPoint(corners[0]), max = min;
            for (int i = 1; i < corners.Length; i++)
            {
                Vector2 p = Bounds.InverseTransformPoint(corners[i]);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        Vector2 Minimum
        {
            get
            {
                var minimum = presentationMinimum ?? minimumSize;
                if (Bounds)
                    minimum = Vector2.Min(minimum, Bounds.rect.size);
                return Vector2.Max(Vector2.one, minimum);
            }
        }

        Vector2 Maximum
        {
            get
            {
                var maximum = new Vector2(maximumSize.x > 0 ? maximumSize.x : float.MaxValue, maximumSize.y > 0 ? maximumSize.y : float.MaxValue);
                if (Bounds)
                    maximum = Vector2.Min(maximum, Bounds.rect.size);
                return Vector2.Max(Minimum, maximum);
            }
        }

        public void ConstrainToParent()
        {
            if (!Bounds || Bounds.rect.width <= 0 || Bounds.rect.height <= 0)
                return;
            var r = ParentSpaceRect();
            var size = Vector2.Max(Minimum, Vector2.Min(Maximum, r.size));
            var center = r.center;
            var b = Bounds.rect;
            if (keepFullyInsideParent)
            {
                center.x = Mathf.Clamp(center.x, b.xMin + size.x * .5f, b.xMax - size.x * .5f);
                center.y = Mathf.Clamp(center.y, b.yMin + size.y * .5f, b.yMax - size.y * .5f);
            }
            else
            {
                if (!titleBar)
                    titleBar = GetComponent<CodecraftPanelView>()?.titleBar;
                float barHeight = Mathf.Min(size.y, titleBar ? titleBar.rect.height * Mathf.Abs(transform.localScale.y) : 32);
                float visibleWidth = Mathf.Min(minimumVisibleTitleBar.x, size.x, b.width);
                float visibleHeight = Mathf.Min(minimumVisibleTitleBar.y, barHeight, b.height);
                center.x = Mathf.Clamp(center.x, b.xMin - size.x * .5f + visibleWidth, b.xMax + size.x * .5f - visibleWidth);
                center.y = Mathf.Clamp(center.y, b.yMin + visibleHeight - size.y * .5f, b.yMax + barHeight - visibleHeight - size.y * .5f);
            }

            if ((size - r.size).sqrMagnitude > .001f || (center - r.center).sqrMagnitude > .001f)
                SetParentSpaceRect(new Rect(center - size * .5f, size));
        }

        public void SetParentSpaceRect(Rect r)
        {
            var rect = RectTransform;
            var parent = Bounds;
            if (!parent)
                return;
            var scale = rect.localScale;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(r.width / Mathf.Max(.001f, Mathf.Abs(scale.x)), r.height / Mathf.Max(.001f, Mathf.Abs(scale.y)));
            rect.anchoredPosition = r.center - parent.rect.center;
        }

        public bool BeginInteraction(bool isResizeHandle, PointerEventData e)
        {
            if (!isActiveAndEnabled || IsInteracting || InputLocked || e.button != PointerEventData.InputButton.Left || !Bounds)
                return false;
            if (isResizeHandle ? !allowResize : !allowMove)
                return false;
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            gestureCamera = e.pressEventCamera ? e.pressEventCamera : canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Bounds, e.pressPosition, gestureCamera, out startPoint))
                return false;
            var workspace = GetComponent<CodecraftBlockEditor>();
            if (workspace)
            {
                workspace.CancelDrag();
                workspace.EndPan();
            }

            BringToFront();
            ConstrainToParent();
            pointerId = e.pointerId;
            resizing = isResizeHandle;
            gestureParent = Bounds;
            startRect = ParentSpaceRect();
            return true;
        }

        public void Drag(PointerEventData e)
        {
            if (!IsInteracting || e.pointerId != pointerId)
                return;
            if (!gestureParent || gestureParent != Bounds)
            {
                CancelInteraction();
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(gestureParent, e.position, gestureCamera, out var point))
                return;
            Vector2 delta = point - startPoint;
            Rect r = startRect;
            if (!resizing)
                r.position += delta;
            else
            {
                // Keep the top-left corner fixed while dragging the bottom-right grip.
                var min = Minimum;
                var max = Maximum;
                if (keepFullyInsideParent)
                {
                    var bounds = gestureParent.rect;
                    max.x = Mathf.Min(max.x, bounds.xMax - r.xMin);
                    max.y = Mathf.Min(max.y, r.yMax - bounds.yMin);
                }
                r.width = Mathf.Clamp(startRect.width + delta.x, min.x, max.x);
                r.yMin = startRect.yMax - Mathf.Clamp(startRect.height - delta.y, min.y, max.y);
            }

            SetParentSpaceRect(r);
            ConstrainToParent();
        }

        public void EndInteraction(PointerEventData e)
        {
            if (e.pointerId == pointerId)
                CancelInteraction();
        }

        public void CancelInteraction()
        {
            pointerId = int.MinValue;
            gestureParent = null;
            gestureCamera = null;
        }
    }
}
