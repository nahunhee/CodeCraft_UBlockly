using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// A MaskableGraphic that builds a block contour and uses it for both rendering and pointer hit
    /// testing.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class BlockShape : MaskableGraphic, ICanvasRaycastFilter
    {
        public bool reporter, boolean, hat, terminal, selected, hovered;
        public float radius = 6;
        [System.NonSerialized] public BlockTheme theme;
        public float BodyIndent => theme ? theme.spacing.bodyIndent : BlockVisualLayout.Indent;
        public readonly List<Vector2> contour = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        public void SetGeometry(float width, float height, IReadOnlyList<BlockVisualLayout.Body> bodies = null)
        {
            var points = new List<Vector2>();
            if (boolean)
            {
                float cut = Mathf.Min(13, height * .32f);
                points.AddRange(new[]{new Vector2(cut, 0), new Vector2(width - cut, 0), new Vector2(width, height / 2), new Vector2(width - cut, height), new Vector2(cut, height), new Vector2(0, height / 2)});
            }
            else if (reporter)
                points.AddRange(new[]{Vector2.zero, new Vector2(width, 0), new Vector2(width, height), new Vector2(0, height)});
            else
            {
                float bottom = height - BlockVisualLayout.ConnectionDepth;
                if (hat)
                {
                    points.Add(new Vector2(0, 14));
                    for (int i = 1; i <= 20; i++)
                    {
                        float t = i / 20f;
                        points.Add((1 - t) * (1 - t) * new Vector2(0, 14) + 2 * (1 - t) * t * new Vector2(34, -14) + t * t * new Vector2(74, 14));
                    }

                    points.Add(new Vector2(width, 14));
                }
                else
                {
                    points.Add(Vector2.zero);
                    Notch(points, 0, 0, true);
                    points.Add(new Vector2(width, 0));
                }

                if (bodies != null)
                    foreach (var body in bodies)
                    {
                        points.Add(new Vector2(width, body.top));
                        Notch(points, BodyIndent, body.top, false);
                        points.Add(new Vector2(BodyIndent, body.top));
                        points.Add(new Vector2(BodyIndent, body.bottom));
                        Notch(points, BodyIndent, body.bottom, true);
                        points.Add(new Vector2(width, body.bottom));
                    }

                points.Add(new Vector2(width, bottom));
                if (!terminal)
                    Notch(points, 0, bottom, false);
                points.Add(new Vector2(0, bottom));
            }

            contour.Clear();
            Round(points, contour, boolean ? 2 : reporter ? height * .5f : radius);
            Triangulate(contour, triangles);
            SetVerticesDirty();
        }

        static void Notch(List<Vector2> p, float x, float y, bool forward)
        {
            var notch = new[]{new Vector2(x + 22, y), new Vector2(x + 28, y + 5), new Vector2(x + 42, y + 5), new Vector2(x + 48, y)};
            if (forward)
                p.AddRange(notch);
            else
                for (int i = 3; i >= 0; i--)
                    p.Add(notch[i]);
        }

        static void Round(List<Vector2> source, List<Vector2> output, float radius)
        {
            for (int i = 0; i < source.Count; i++)
            {
                var a = source[(i + source.Count - 1) % source.Count];
                var b = source[i];
                var c = source[(i + 1) % source.Count];
                float trim = Mathf.Min(radius, Mathf.Min(Vector2.Distance(a, b), Vector2.Distance(b, c)) * .35f);
                var entry = b + (a - b).normalized * trim;
                var exit = b + (c - b).normalized * trim;
                for (int s = 0; s <= 4; s++)
                {
                    float t = s / 4f;
                    var point = (1 - t) * (1 - t) * entry + 2 * (1 - t) * t * b + t * t * exit;
                    if (output.Count == 0 || Vector2.SqrMagnitude(output[output.Count - 1] - point) > .0001f)
                        output.Add(point);
                }
            }
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        static void Triangulate(List<Vector2> p, List<int> result)
        {
            result.Clear();
            var remaining = new List<int>();
            for (int i = 0; i < p.Count; i++)
                remaining.Add(i);
            int guard = p.Count * p.Count;
            while (remaining.Count > 2 && guard-- > 0)
            {
                bool found = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int a = remaining[(i + remaining.Count - 1) % remaining.Count], b = remaining[i], c = remaining[(i + 1) % remaining.Count];
                    if (Cross(p[b] - p[a], p[c] - p[b]) <= .00001f)
                        continue;
                    bool inside = false;
                    foreach (int j in remaining)
                    {
                        if (j == a || j == b || j == c)
                            continue;
                        var q = p[j];
                        if (Cross(p[b] - p[a], q - p[a]) > .00001f && Cross(p[c] - p[b], q - p[b]) > .00001f && Cross(p[a] - p[c], q - p[c]) > .00001f)
                        {
                            inside = true;
                            break;
                        }
                    }

                    if (inside)
                        continue;
                    result.Add(a);
                    result.Add(b);
                    result.Add(c);
                    remaining.RemoveAt(i);
                    found = true;
                    break;
                }

                if (!found)
                    break;
            }
        }

        public bool Contains(Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = contour.Count - 1; i < contour.Count; j = i++)
            {
                var a = contour[i];
                var b = contour[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }

            return inside;
        }

        public bool IsRaycastLocationValid(Vector2 point, Camera camera)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, point, camera, out var p) && Contains(new Vector2(p.x, -p.y));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (contour.Count < 3)
                return;
            var shadow = theme ? theme.shadow : null;
            var outline = theme ? theme.outline : null;
            if (shadow == null || shadow.enabled)
                Fill(vh, shadow == null ? new Vector2(0, 2.5f) : new Vector2(shadow.offset.x, -shadow.offset.y), shadow?.color ?? new Color(0, 0, 0, .3f), shadow?.spread ?? 0, false);
            Fill(vh, Vector2.zero, color);
            Stroke(vh, selected ? (outline?.selectedWidth ?? 2.4f) : hovered ? (outline?.hoverWidth ?? 1.8f) : (outline?.width ?? 1.15f), selected ? (outline?.selectedColor ?? new Color(1, .88f, .45f)) : hovered ? (outline?.hoverColor ?? new Color(1, 1, 1, .55f)) : (outline?.color ?? new Color(0, 0, 0, .25f)));
        }

        void Fill(VertexHelper vh, Vector2 offset, Color tint, float spread = 0, bool gradient = true)
        {
            int start = vh.currentVertCount;
            float maxY = rectTransform.rect.height;
            for (int i = 0; i < contour.Count; i++)
            {
                var p = contour[i];
                var expanded = p;
                if (spread > 0)
                {
                    var before = (p - contour[(i + contour.Count - 1) % contour.Count]).normalized;
                    var after = (contour[(i + 1) % contour.Count] - p).normalized;
                    var a = new Vector2(before.y, -before.x);
                    var b = new Vector2(after.y, -after.x);
                    expanded += Vector2.ClampMagnitude((a + b) / Mathf.Max(.25f, 1 + Vector2.Dot(a, b)), 4) * spread;
                }

                float light = gradient ? Mathf.Lerp(theme ? theme.topBrightness : 1.045f, theme ? theme.bottomBrightness : .94f, p.y / Mathf.Max(1, maxY)) : 1;
                var shade = new Color(tint.r * light, tint.g * light, tint.b * light, tint.a);
                vh.AddVert(new Vector3(expanded.x + offset.x, -expanded.y - offset.y), shade, Vector2.zero);
            }

            for (int i = 0; i < triangles.Count; i += 3)
                vh.AddTriangle(start + triangles[i], start + triangles[i + 1], start + triangles[i + 2]);
        }

        void Stroke(VertexHelper vh, float width, Color tint)
        {
            if (width <= 0 || tint.a <= 0)
                return;
            for (int i = 0; i < contour.Count; i++)
            {
                var a = contour[i];
                var b = contour[(i + 1) % contour.Count];
                var dir = (b - a).normalized;
                var n = new Vector2(-dir.y, dir.x) * width;
                int first = vh.currentVertCount;
                vh.AddVert(new Vector3(a.x, -a.y), tint, Vector2.zero);
                vh.AddVert(new Vector3(b.x, -b.y), tint, Vector2.zero);
                vh.AddVert(new Vector3(b.x + n.x, -b.y - n.y), tint, Vector2.zero);
                vh.AddVert(new Vector3(a.x + n.x, -a.y - n.y), tint, Vector2.zero);
                vh.AddTriangle(first, first + 1, first + 2);
                vh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }
}
