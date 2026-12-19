using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Creates dynamic labels, input fields and dropdowns for block views and binds them to the panel's
    /// theme and edit callbacks.
    /// </summary>
    public class BlockWidgetFactory
    {
        readonly Action<Action> executeSafely;
        readonly Action<Graphic, ThemeColorRole> bindColor;
        readonly Func<TMP_FontAsset> getFont;
        readonly Func<BlockTheme> getTheme;
        Sprite fieldSkin;
        TMP_FontAsset Font => getFont();
        BlockTheme CurrentTheme => getTheme();

        public BlockWidgetFactory(
            Func<BlockTheme> getTheme,
            Func<TMP_FontAsset> getFont,
            Action<Graphic, ThemeColorRole> bindColor,
            Action<Action> executeSafely
        )
        {
            this.getTheme = getTheme;
            this.getFont = getFont;
            this.bindColor = bindColor;
            this.executeSafely = executeSafely;
        }

        public RectTransform CreateRect(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static T GetOrAddComponent<T>(GameObject gameObject)
            where T : Component => gameObject.TryGetComponent<T>(out var component) ? component : gameObject.AddComponent<T>();
        public UnityEngine.UI.Image CreatePanel(
            string name,
            Transform parent,
            float x,
            float y,
            float width,
            float height,
            Color color,
            bool raycast = false,
            ThemeColorRole role = ThemeColorRole.None
        )
        {
            var rect = CreateRect(name, parent, x, y, width, height);
            var image = GetOrAddComponent<UnityEngine.UI.Image>(rect.gameObject);
            image.color = color;
            BindColor(image, role);
            image.raycastTarget = raycast;
            return image;
        }

        public TMP_Text CreateLabel(
            string name,
            Transform parent,
            string text,
            float x,
            float y,
            float width,
            float height,
            float size = 16,
            Color? color = null,
            bool localize = true,
            ThemeColorRole role = ThemeColorRole.None
        )
        {
            var rect = CreateRect(name, parent, x, y, width, height);
            var label = GetOrAddComponent<TextMeshProUGUI>(rect.gameObject);
            label.font = Font;
            label.text = localize ? BlockLocalization.Chrome(text) : text;
            label.fontSize = size;
            label.color = color ?? CurrentTheme.text;
            BindColor(label, role == ThemeColorRole.None && !color.HasValue ? ThemeColorRole.Text : role);
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            return label;
        }

        public TMP_InputField CreateInputField(Transform parent, string value, float x, float y, float width, Action<string> submit)
        {
            var background = CreatePanel("Input", parent, x, y, width, 29, CurrentTheme.input, true, ThemeColorRole.Input);
            ApplyInputSkin(background);
            var field = background.gameObject.AddComponent<TMP_InputField>();
            background.gameObject.AddComponent<BlockFieldContextMenu>();
            field.onEndEdit.RemoveAllListeners();
            field.onValueChanged.RemoveAllListeners();
            var textLabel = CreateLabel("Value", background.transform, value, 8, 0, width - 16, 29, 15, CurrentTheme.inputText, false, ThemeColorRole.InputText);
            field.textViewport = (RectTransform)textLabel.transform;
            field.textComponent = (TMP_Text)textLabel;
            field.fontAsset = Font;
            field.text = value;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.onEndEdit.AddListener(v =>
            {
                if (v != value)
                    Safe(() => submit(v));
            });
            return field;
        }

        public TMP_Dropdown CreateDropdown(
            Transform parent,
            string[] options,
            int selected,
            float x,
            float y,
            float width,
            Action<int> change,
            float popupWidth = 0
        )
        {
            var background = CreatePanel("Dropdown", parent, x, y, width, 29, CurrentTheme.input, true, ThemeColorRole.Input);
            ApplyInputSkin(background);
            var dropdown = background.gameObject.AddComponent<BlockFieldDropdown>();
            dropdown.onValueChanged.RemoveAllListeners();
            dropdown.ClearOptions();
            var caption = CreateLabel("Caption", background.transform, "", 8, 0, width - 28, 29, 14, CurrentTheme.inputText, role: ThemeColorRole.InputText);
            dropdown.captionText = caption;
            CreateLabel("Arrow", background.transform, "v", width - 20, 0, 16, 29, 12, CurrentTheme.inputText, role: ThemeColorRole.InputText);
            float choiceWidth = Mathf.Max(width, popupWidth);
            var template = CreateRect("Template", background.transform, 0, 32, choiceWidth, Mathf.Min(220, options.Length * 29 + 8));
            template.anchorMin = template.anchorMax = new Vector2(0, 0);
            template.pivot = new Vector2(0, 1);
            template.anchoredPosition = new Vector2(0, -3);
            BindColor(GetOrAddComponent<UnityEngine.UI.Image>(template.gameObject), ThemeColorRole.Input);
            var scroll = GetOrAddComponent<ScrollRect>(template.gameObject);
            scroll.horizontal = false;
            var viewport = CreateRect("Viewport", template, 0, 0, choiceWidth, template.sizeDelta.y);
            GetOrAddComponent<UnityEngine.UI.Image>(viewport.gameObject);
            GetOrAddComponent<Mask>(viewport.gameObject).showMaskGraphic = false;
            var content = CreateRect("Content", viewport, 0, 0, choiceWidth, 29);
            scroll.viewport = viewport;
            scroll.content = content;
            var item = CreateRect("Item", content, 0, 0, choiceWidth, 29);
            var toggle = GetOrAddComponent<Toggle>(item.gameObject);
            var itemBackground = GetOrAddComponent<UnityEngine.UI.Image>(item.gameObject);
            itemBackground.color = Color.white;
            toggle.targetGraphic = itemBackground;
            var check = CreatePanel("Check", item, 4, 9, 10, 10, CurrentTheme.accent, role: ThemeColorRole.Accent);
            toggle.graphic = check;
            dropdown.itemText = CreateLabel("ItemLabel", item, "", 20, 0, choiceWidth - 24, 29, 14, CurrentTheme.inputText, role: ThemeColorRole.InputText);
            dropdown.template = template;
            template.gameObject.SetActive(false);
            dropdown.AddOptions(options.Select(BlockLocalization.Option).ToList());
            dropdown.SetValueWithoutNotify(selected);
            dropdown.onValueChanged.AddListener(i => Safe(() => change(i)));
            return dropdown;
        }

        public static void Clear(Transform parent)
        {
            if (!parent)
                return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var o = parent.GetChild(i).gameObject;
                o.SetActive(false);
                Release(o);
            }
        }

        public void ApplyInputSkin(UnityEngine.UI.Image image)
        {
            if (!fieldSkin)
                fieldSkin = Resources.Load<Sprite>("NativeBlocks/Skins/FieldSurface");
            if (fieldSkin)
            {
                image.sprite = fieldSkin;
                image.type = UnityEngine.UI.Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 3;
            }
        }

        static void Release(UnityEngine.Object value)
        {
            if (!value)
                return;
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(value);
            else
                UnityEngine.Object.DestroyImmediate(value);
        }

        void Safe(Action action) => executeSafely(action);
        void BindColor(Graphic graphic, ThemeColorRole role) => bindColor(graphic, role);
    }
}
