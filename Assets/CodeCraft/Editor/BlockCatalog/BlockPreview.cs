using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Tables;
using CanvasUpdate = UnityEngine.UI.CanvasUpdate;
using UnityEngine.UIElements;
using CodeCraft.Blocks.UI;
using Vertex = UnityEngine.UIElements.Vertex;

namespace CodeCraft.Blocks.Editor
{
    /// <summary>
    /// Displays the runtime block mesh and translated labels in BlockCatalogWindow without leaving preview
    /// objects in the scene.
    /// </summary>
    internal sealed class BlockPreview
    {
        readonly VisualElement host;
        readonly VisualElement block = new VisualElement { name = "block-shape" };
        readonly GUIStyle font = new GUIStyle { fontSize = 16, fontStyle = FontStyle.Bold };
        Vertex[] vertices;
        ushort[] indices;
        StringTable table;
        float width, height;

        public BlockPreview(VisualElement host)
        {
            this.host = host;
            host.Add(block);
            host.generateVisualContent += DrawGrid;
            block.generateVisualContent += Draw;
            host.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            block.style.flexShrink = 0;
        }

        public void SetLanguage(string code)
        {
            table = AssetDatabase.LoadAssetAtPath<StringTable>($"Assets/CodeCraft/Localization/NativeBlocks_{code}.asset");
        }

        string Translate(string key, string fallback)
        {
            string text = table ? table.GetEntry(key)?.Value : null;
            return string.IsNullOrWhiteSpace(text) ? fallback : text;
        }

        public void Show(BlockDefinition definition, BlockTheme theme)
        {
            var node = new BlockNode { type = definition.type };
            foreach (var field in definition.fields) node.fields[field.name] = field.initial;
            var layout = BlockVisualLayout.Measure(node, definition, definition.inputs, _ => null,
                text => Mathf.Ceil(font.CalcSize(new GUIContent(text)).x) + 6, true, theme, Translate);
            width = layout.width;
            height = layout.height;
            block.style.width = width;
            block.style.height = height;
            block.Clear();
            CopyShape(definition, theme, layout);
            foreach (var item in layout.items)
            {
                var r = item.rect;
                bool menu = item.options?.Length > 0 || item.keyPicker || item.function || item.variable || item.message;
                var label = new Label(item.text + (menu ? "  ▾" : ""))
                {
                    enableRichText = false,
                    style = {
                        position = Position.Absolute, left = r.x, top = r.y, width = r.width, height = r.height,
                        marginTop = 0, marginLeft = 0, marginBottom = 0, marginRight = 0,
                        paddingLeft = 0, paddingRight = 0, paddingTop = 0, paddingBottom = 0,
                        fontSize = item.label ? 16 : 15, unityTextAlign = TextAnchor.MiddleCenter,
                        unityFontStyleAndWeight = item.label ? FontStyle.Bold : FontStyle.Normal,
                        color = item.label ? theme.text : theme.inputText
                    }
                };
                if (!item.label)
                {
                    label.AddToClassList("input-pill");
                    label.style.backgroundColor = theme.paletteInput;
                }
                block.Add(label);
            }
            Fit();
            block.MarkDirtyRepaint();
        }

        static void DrawGrid(MeshGenerationContext ctx)
        {
            var rect = ctx.visualElement.contentRect;
            var pen = ctx.painter2D;
            pen.fillColor = new Color(0.44f, 0.65f, 0.82f, 0.17f);
            pen.BeginPath();
            for (float x = 16; x < rect.width; x += 20)
                for (float y = 36; y < rect.yMax - 6; y += 20)
                {
                    pen.MoveTo(new Vector2(x, y));
                    pen.LineTo(new Vector2(x + 1.5f, y));
                    pen.LineTo(new Vector2(x + 1.5f, y + 1.5f));
                    pen.LineTo(new Vector2(x, y + 1.5f));
                    pen.ClosePath();
                }
            pen.Fill();
        }

        void Fit()
        {
            if (!(host.contentRect.width > 0 && width > 0)) return;
            float scale = Mathf.Min(1.12f, (host.contentRect.width - 32) / width, (host.contentRect.height - 14) / height);
            block.style.scale = new Scale(Vector3.one * Mathf.Max(0.01f, scale));
        }

        void CopyShape(BlockDefinition d, BlockTheme theme, BlockVisualLayout layout)
        {
            var go = EditorUtility.CreateGameObjectWithHideFlags("Block preview", HideFlags.HideAndDontSave,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(BlockShape));
            try
            {
                var shape = go.GetComponent<BlockShape>();
                shape.rectTransform.sizeDelta = new Vector2(width, height);
                shape.theme = theme;
                shape.radius = theme.cornerRadius;
                shape.color = theme.BlockColor(d);
                shape.reporter = d.IsValue;
                shape.boolean = d.output == "Boolean";
                shape.hat = d.hat;
                shape.terminal = d.terminal;
                shape.SetGeometry(width, height, layout.bodies);
                shape.Rebuild(CanvasUpdate.PreRender);

                var mesh = shape.canvasRenderer.GetMesh();
                var points = mesh.vertices;
                var colors = mesh.colors32;
                vertices = new Vertex[points.Length];
                for (int i = 0; i < points.Length; i++)
                    vertices[i] = new Vertex { position = new Vector3(points[i].x, -points[i].y, Vertex.nearZ), tint = colors[i] };
                indices = mesh.triangles.Select(i => (ushort)i).ToArray();
                // UI Toolkit culls counterclockwise faces in its top-left coordinate system.
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Vector3 a = vertices[indices[i]].position;
                    Vector3 b = vertices[indices[i + 1]].position;
                    Vector3 c = vertices[indices[i + 2]].position;
                    if (Vector3.Cross(b - a, c - a).z < 0)
                        (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        void Draw(MeshGenerationContext context)
        {
            if (vertices == null || indices.Length == 0) return;
            var data = context.Allocate(vertices.Length, indices.Length);
            data.SetAllVertices(vertices);
            data.SetAllIndices(indices);
        }
    }
}
