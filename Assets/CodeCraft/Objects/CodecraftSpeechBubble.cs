using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Renders speech above a GameObject in world space. TargetBinding can attach it on demand and use the
    /// GameManager's appearance settings.
    /// </summary>
    [DisallowMultipleComponent]
    public class CodecraftSpeechBubble : MonoBehaviour
    {
        [Header("World placement")]
        [Tooltip("Optional anchor for this speaker only. GameManager does not share its anchor with speakers.")]
        public Transform anchor;
        [Tooltip("The bubble faces this camera. Empty uses Main Camera.")]
        public Camera viewingCamera;
        [Tooltip("Offset from the anchor in world units.")]
        public Vector3 worldOffset = new Vector3(0, 1.35f, 0);
        [Tooltip("World units per layout pixel. Size stays constant in the world, so distance affects its screen size.")]
        [Min(.0001f)]
        public float worldUnitsPerPixel = .01f;
        [Min(0)]
        public float followSmoothTime = .2f;
        [Header("Appearance")]
        public TMP_FontAsset font;
        public Color fillColor = Color.white;
        public Color outlineColor = new Color(.07f, .08f, .1f);
        public Color textColor = new Color(.07f, .08f, .1f);
        [Min(10)]
        public float fontSize = 22;
        [Min(100)]
        public float maximumWidth = 360;
        [Range(1, 6)]
        public float outlineWidth = 2.4f;
        [Min(.04f)]
        public float animationInterval = .1f;
        public int sortingOrder;
        public string Message { get; private set; } = "";
        public int Revision { get; private set; }

        public bool IsVisible => view && view.gameObject.activeSelf;
        public RectTransform View => view;
        RectTransform view;
        Canvas canvas;
        CanvasRenderer cloudRenderer;
        TextMeshProUGUI label;
        Mesh cloudMesh;
        readonly VertexHelper meshBuilder = new VertexHelper();
        Renderer[] renderers;
        Collider[] colliders;
        Vector3 velocity;
        bool placed;
        double expiresAt = double.PositiveInfinity;
        string layoutMessage;
        TMP_FontAsset layoutFont;
        float layoutWidth, layoutFontSize;
        bool geometryDirty = true;
        Vector2 meshOrigin;
        Color meshFill, meshOutline;
        float meshFrame, meshOutlineWidth;
        public static CodecraftSpeechBubble GetOrAdd(GameObject target)
        {
            if (!target)
                throw new ArgumentNullException(nameof(target));
            if (target.TryGetComponent<CodecraftSpeechBubble>(out var bubble))
                return bubble;

            bubble = target.AddComponent<CodecraftSpeechBubble>();
            var defaults = CodecraftSettings.SpeechDefaults;
            if (defaults && defaults.enabled)
                bubble.ApplyDefaults(defaults);
            return bubble;
        }

        // Each speaker keeps its own anchor, message, timer and world-space canvas.
        void ApplyDefaults(CodecraftSpeechBubble source)
        {
            viewingCamera = source.viewingCamera;
            worldOffset = source.worldOffset;
            worldUnitsPerPixel = source.worldUnitsPerPixel;
            followSmoothTime = source.followSmoothTime;
            font = source.font;
            fillColor = source.fillColor;
            outlineColor = source.outlineColor;
            textColor = source.textColor;
            fontSize = source.fontSize;
            maximumWidth = source.maximumWidth;
            outlineWidth = source.outlineWidth;
            animationInterval = source.animationInterval;
            sortingOrder = source.sortingOrder;
        }

        public void Say(string text)
        {
            Revision++;
            Message = text ?? "";
            expiresAt = double.PositiveInfinity;
            if (string.IsNullOrEmpty(Message))
            {
                Clear();
                return;
            }

            if (!isActiveAndEnabled)
                return;
            EnsureView();
            Layout();
            LateUpdate();
        }

        public void SayFor(string text, float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            Say(text);
            expiresAt = Time.unscaledTimeAsDouble + seconds;
            if (seconds == 0)
                Clear();
        }

        public void Clear()
        {
            Revision++;
            Message = "";
            expiresAt = double.PositiveInfinity;
            placed = false;
            if (view)
                view.gameObject.SetActive(false);
        }

        void OnDisable() => Clear();
        void OnDestroy()
        {
            if (view)
                DestroyOwned(view.gameObject);
            if (cloudMesh)
                DestroyOwned(cloudMesh);
            meshBuilder.Dispose();
        }

        static void DestroyOwned(UnityEngine.Object item)
        {
            if (Application.isPlaying)
                Destroy(item);
            else
                DestroyImmediate(item);
        }

        void EnsureView()
        {
            if (view)
                return;
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
            var root = new GameObject(name + " Speech Bubble", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            root.layer = gameObject.layer;
            if (gameObject.scene.IsValid() && gameObject.scene.isLoaded)
                SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            view = root.GetComponent<RectTransform>();
            view.pivot = new Vector2(.5f, .5f);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            var group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            // A single CanvasRenderer draws both the cloud and its three trailing dots.
            // Using its mesh directly keeps the entire component in this file.
            var cloud = new GameObject("Cloud", typeof(RectTransform), typeof(CanvasRenderer));
            cloud.layer = root.layer;
            cloud.transform.SetParent(view, false);
            Stretch((RectTransform)cloud.transform, Vector2.zero);
            cloudRenderer = cloud.GetComponent<CanvasRenderer>();
            cloudRenderer.materialCount = 1;
            cloudRenderer.SetMaterial(Canvas.GetDefaultCanvasMaterial(), 0);
            cloudRenderer.SetTexture(Texture2D.whiteTexture);
            cloudRenderer.SetColor(Color.white);
            cloudMesh = new Mesh{name = "Speech Bubble Cloud"};
            cloudMesh.MarkDynamic();
            var text = new GameObject("Message", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.layer = root.layer;
            text.transform.SetParent(view, false);
            label = text.GetComponent<TextMeshProUGUI>();
            Stretch(label.rectTransform, new Vector2(30, 25));
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            label.richText = false;
            label.raycastTarget = false;
            root.SetActive(false);
        }

        static void Stretch(RectTransform rect, Vector2 padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = padding;
            rect.offsetMax = -padding;
        }

        void Layout()
        {
            var chosenFont = font ? font : TMP_Settings.defaultFontAsset;
            if (layoutMessage == Message && layoutFont == chosenFont && layoutWidth == maximumWidth && layoutFontSize == fontSize)
                return;
            label.font = chosenFont;
            label.fontSize = Mathf.Max(10, fontSize);
            label.text = Message;
            float width = Mathf.Clamp(label.GetPreferredValues(Message).x + 76, 170, Mathf.Max(170, maximumWidth));
            var preferred = label.GetPreferredValues(Message, width - 70, Mathf.Infinity);
            view.sizeDelta = new Vector2(width, Mathf.Max(140, preferred.y + 90));
            layoutMessage = Message;
            layoutFont = chosenFont;
            layoutWidth = maximumWidth;
            layoutFontSize = fontSize;
            geometryDirty = true;
        }

        Vector3 WorldAnchor()
        {
            if (anchor)
                return anchor.position;
            bool found = false;
            var bounds = new Bounds(transform.position, Vector3.zero);
            foreach (var item in renderers)
            {
                if (!item || !item.enabled || !item.gameObject.activeInHierarchy)
                    continue;
                if (!found)
                {
                    bounds = item.bounds;
                    found = true;
                }
                else
                    bounds.Encapsulate(item.bounds);
            }

            if (!found)
            {
                foreach (var item in colliders)
                {
                    if (!item || !item.enabled || !item.gameObject.activeInHierarchy)
                        continue;
                    if (!found)
                    {
                        bounds = item.bounds;
                        found = true;
                    }
                    else
                        bounds.Encapsulate(item.bounds);
                }
            }

            return found ? new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) : transform.position;
        }

        void LateUpdate()
        {
            if (string.IsNullOrEmpty(Message) || !view)
                return;
            if (Time.unscaledTimeAsDouble >= expiresAt)
            {
                Clear();
                return;
            }

            Layout();
            var camera = viewingCamera ? viewingCamera : Camera.main;
            canvas.worldCamera = camera;
            canvas.sortingOrder = sortingOrder;
            if (camera)
                view.rotation = camera.transform.rotation;
            view.localScale = Vector3.one * Mathf.Max(.0001f, worldUnitsPerPixel);
            Vector3 origin = WorldAnchor();
            Vector3 desired = origin + worldOffset;
            if (!placed || followSmoothTime <= 0)
            {
                view.position = desired;
                velocity = Vector3.zero;
                placed = true;
            }
            else
            {
                view.position = Vector3.SmoothDamp(view.position, desired, ref velocity, followSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            }

            view.gameObject.SetActive(true);
            label.color = textColor;
            UpdateMesh(view.InverseTransformPoint(origin));
        }

        void UpdateMesh(Vector2 origin)
        {
            float frame = Mathf.Floor((float)Time.unscaledTimeAsDouble / Mathf.Max(.04f, animationInterval));
            if (!geometryDirty && frame == meshFrame && (origin - meshOrigin).sqrMagnitude < .0001f && meshFill == fillColor && meshOutline == outlineColor && meshOutlineWidth == outlineWidth)
                return;
            meshBuilder.Clear();
            Vector2 half = view.sizeDelta * .5f;
            Vector2 edge = origin.normalized * Mathf.Min(half.x, half.y) * .85f;
            for (int i = 0; i < 3; i++)
            {
                float diameter = 7 + i * 5;
                DrawCloud(Vector2.Lerp(origin, edge, (i + 1) / 4f), Vector2.one * diameter, frame, true, i * 1.7f);
            }

            DrawCloud(Vector2.zero, view.sizeDelta, frame, false, 0);
            meshBuilder.FillMesh(cloudMesh);
            cloudRenderer.SetMesh(cloudMesh);
            geometryDirty = false;
            meshFrame = frame;
            meshOrigin = origin;
            meshFill = fillColor;
            meshOutline = outlineColor;
            meshOutlineWidth = outlineWidth;
        }

        // Radial cloud lobes and a small stepped pen wobble preserve the original thought-bubble style.
        void DrawCloud(Vector2 center, Vector2 size, float frame, bool dot, float phase)
        {
            int segments = dot ? 24 : 144;
            int first = meshBuilder.currentVertCount;
            Vector2 radius = size * .5f;
            meshBuilder.AddVert(center, fillColor, Vector2.zero);
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                float wave = dot ? 1 + .035f * Mathf.Sin(angle * 4 + frame * .7f + phase) : .955f + .035f * Mathf.Cos(angle * 10 + .2f) + .012f * Mathf.Sin(angle * 7 + 1) + .004f * Mathf.Sin(angle * 17 + frame * 1.8f);
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var rounded = dot ? direction : new Vector2(Mathf.Sign(direction.x) * Mathf.Pow(Mathf.Abs(direction.x), .72f), Mathf.Sign(direction.y) * Mathf.Pow(Mathf.Abs(direction.y), .72f));
                var outer = center + Vector2.Scale(rounded, radius) * wave;
                var inner = outer - direction * Mathf.Min(outlineWidth, Mathf.Min(radius.x, radius.y) * .35f);
                meshBuilder.AddVert(inner, fillColor, Vector2.zero);
                meshBuilder.AddVert(inner, outlineColor, Vector2.zero);
                meshBuilder.AddVert(outer, outlineColor, Vector2.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                int a = first + 1 + i * 3, b = a + 3;
                meshBuilder.AddTriangle(first, a, b);
                meshBuilder.AddTriangle(a + 1, a + 2, b + 2);
                meshBuilder.AddTriangle(a + 1, b + 2, b + 1);
            }
        }
    }
}
