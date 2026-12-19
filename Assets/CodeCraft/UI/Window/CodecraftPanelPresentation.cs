using System;
using System.Collections;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Animates compact mode, tracks library visibility and uses CodecraftPanelWindow to constrain the
    /// resulting window size.
    /// </summary>
    [DefaultExecutionOrder(-9400), DisallowMultipleComponent, RequireComponent(typeof(CodecraftPanelWindow))]
    public class CodecraftPanelPresentation : MonoBehaviour
    {
        [Header("Window appearance")]
        public Vector2 compactSize = new Vector2(640, 420);
        public Vector2 compactMinimumSize = new Vector2(460, 300);
        [Header("Block library")]
        [SerializeField]
        bool libraryCollapsed;
        public bool IsLibraryCollapsed => libraryCollapsed;
        [Header("Minimize / restore animation")]
        [Min(0)]
        public float transitionDuration = .24f;
        public AnimationCurve easing = AnimationCurve.EaseInOut(0, 0, 1, 1);
        public bool IsCompact { get; private set; }

        public bool IsAnimating { get; private set; }

        public float CompactAmount { get; private set; }

        public event Action TransitionStarted;
        CodecraftPanelWindow window;
        Coroutine animation;
        Vector2 expandedSize;
        void Awake()
        {
            window = GetComponent<CodecraftPanelWindow>();
            expandedSize = window.ParentSpaceRect().size;
        }

        public void Minimize() => SetCompact(true);
        public void Restore() => SetCompact(false);
        public void ToggleLibrary() => SetLibraryCollapsed(!libraryCollapsed);
        public void SetLibraryCollapsed(bool collapsed)
        {
            if (libraryCollapsed == collapsed)
                return;
            // Cancel pointer operations before changing the workspace's screen position.
            TransitionStarted?.Invoke();
            libraryCollapsed = collapsed;
        }

        public void SetCompact(bool compact, bool animate = true)
        {
            if (!window)
                window = GetComponent<CodecraftPanelWindow>();
            if (IsCompact == compact && !IsAnimating && Mathf.Approximately(CompactAmount, compact ? 1 : 0))
                return;
            Rect current = window.ParentSpaceRect();
            if (compact && !IsCompact && !IsAnimating)
                expandedSize = current.size;
            if (expandedSize == Vector2.zero)
                expandedSize = current.size;
            if (animation != null)
                StopCoroutine(animation);
            IsCompact = compact;
            IsAnimating = true;
            window.CancelInteraction();
            window.SetPresentationLimits(Vector2.Min(window.minimumSize, compactMinimumSize), true);
            TransitionStarted?.Invoke();
            Vector2 target = compact ? Vector2.Max(compactSize, compactMinimumSize) : expandedSize;
            if (animate && Application.isPlaying && isActiveAndEnabled && transitionDuration > 0)
                animation = StartCoroutine(Animate(current, target, CompactAmount, compact ? 1 : 0));
            else
            {
                ApplySize(current, target);
                Complete();
            }
        }

        IEnumerator Animate(Rect start, Vector2 target, float from, float to)
        {
            float elapsed = 0;
            while (elapsed < transitionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / transitionDuration);
                float t = easing != null ? Mathf.Clamp01(easing.Evaluate(progress)) : Mathf.SmoothStep(0, 1, progress);
                CompactAmount = Mathf.Lerp(from, to, t);
                ApplySize(start, Vector2.Lerp(start.size, target, t));
                yield return null;
            }

            ApplySize(start, target);
            Complete();
        }

        void ApplySize(Rect start, Vector2 size)
        {
            // Keep the upper left corner still; clamp restoration near the Canvas edges.
            window.SetParentSpaceRect(new Rect(start.xMin, start.yMax - size.y, size.x, size.y));
            window.ConstrainToParent();
        }

        void Complete()
        {
            CompactAmount = IsCompact ? 1 : 0;
            IsAnimating = false;
            animation = null;
            window.SetPresentationLimits(IsCompact ? compactMinimumSize : (Vector2? )null, false);
            window.ConstrainToParent();
        }

        void OnDisable()
        {
            if (!window)
                return;
            if (animation != null)
                StopCoroutine(animation);
            if (IsAnimating)
                ApplySize(window.ParentSpaceRect(), IsCompact ? Vector2.Max(compactSize, compactMinimumSize) : expandedSize);
            Complete();
        }

        void OnValidate()
        {
            transitionDuration = Mathf.Max(0, transitionDuration);
            compactMinimumSize = Vector2.Max(new Vector2(420, 280), compactMinimumSize);
            compactSize = Vector2.Max(compactMinimumSize, compactSize);
        }
    }
}
