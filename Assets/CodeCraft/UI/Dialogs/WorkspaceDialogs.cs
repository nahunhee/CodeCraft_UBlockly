using System;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Builds inline variable, signal, input and function pickers for WorkspaceRenderer and coordinates
    /// them with the JSON dialog.
    /// </summary>
    internal sealed class WorkspaceDialogs
    {
        readonly CodecraftBlockEditor editor;
        readonly BlockWidgetFactory widgets;
        readonly BlockEditorDialogs picker;
        WorkspaceSession Session => editor.Session;
        public WorkspaceJsonDialog Json { get; }
        public bool IsPickingInput => picker.IsPickingInput;

        public WorkspaceDialogs(CodecraftBlockEditor editor, BlockWidgetFactory widgets, CodecraftOverlayView overlay)
        {
            this.editor = editor;
            this.widgets = widgets;
            picker = new BlockEditorDialogs(editor.Session, overlay);
            Json = new WorkspaceJsonDialog(overlay);
        }

        public void CaptureInput(string input) => picker.CaptureInput(input);
        public void Close()
        {
            picker.Close();
            Json.Close();
        }


        public IEnumerable<string> SignalNames() => Session.Game.SignalNames.OrderBy(name => name);

        public IEnumerable<string> VariableNames(BlockNode block)
            => Session.Game.VariableNames(block.IsListBlock).OrderBy(name => name);

        public IEnumerable<BlockNode> FunctionDefinitions() => Session.Game.Functions.Select(entry => entry.Definition);

        public void DrawVariableField(RectTransform parent, BlockNode block, BlockVisualLayout.Item item, int part)
        {
            var rect = item.rect;
            var names = VariableNames(block).Append(block.Field(item.key)).Distinct().OrderBy(name => name).ToArray();
            int selected = Array.IndexOf(names, block.Field(item.key));
            string addLabel = block.IsListBlock ? "+ New list..." : "+ New variable...";
            TMP_Dropdown dropdown = null;
            dropdown = widgets.CreateDropdown(parent, names.Append(addLabel).ToArray(), selected, rect.x, rect.y, rect.width, index =>
            {
                if (index < names.Length)
                    Session.SetField(block.id, item.key, names[index]);
                else
                {
                    dropdown.SetValueWithoutNotify(selected);
                    Json.Close();
                    picker.ShowNewVariable(name => Session.SetField(block.id, item.key, name), () => VariableNames(block));
                }
            }, 220);
            dropdown.name = WorkspaceRenderer.InlinePartName(item, part);
        }

        public void DrawMessageField(RectTransform parent, BlockNode block, BlockVisualLayout.Item item, int part)
        {
            var rect = item.rect;
            var names = SignalNames()
                .Append(block.Field(item.key)).Distinct().OrderBy(name => name).ToArray();
            int selected = Mathf.Max(0, Array.IndexOf(names, block.Field(item.key)));
            TMP_Dropdown dropdown = null;
            dropdown = widgets.CreateDropdown(parent, names.Concat(new[] { "+ New signal..." }).ToArray(), selected, rect.x, rect.y, rect.width, index =>
            {
                if (index < names.Length) Session.SetField(block.id, item.key, names[index]);
                else
                {
                    dropdown.SetValueWithoutNotify(selected);
                    Json.Close();
                    picker.ShowNewMessage(name => Session.SetField(block.id, item.key, name), SignalNames);
                }
            }, 240);
            dropdown.name = WorkspaceRenderer.InlinePartName(item, part);
        }

        public void DrawKeyField(RectTransform parent, BlockNode block, BlockVisualLayout.Item item, int part)
        {
            var rect = item.rect;
            var image = widgets.CreatePanel(WorkspaceRenderer.InlinePartName(item, part), parent, rect.x, rect.y, rect.width, rect.height,
                editor.CurrentTheme.input, true, ThemeColorRole.Input);
            widgets.ApplyInputSkin(image);
            var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
            image.gameObject.AddComponent<BlockFieldContextMenu>();
            button.targetGraphic = image;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            widgets.CreateLabel("Caption", image.transform, item.text, 8, 0, rect.width - 31, rect.height,
                14, editor.CurrentTheme.inputText, false, ThemeColorRole.InputText);
            widgets.CreateLabel("EditMark", image.transform, "...", rect.width - 21, 0, 14, rect.height,
                14, editor.CurrentTheme.inputText, false, ThemeColorRole.InputText);
            button.onClick.AddListener(() => editor.Safe(() =>
            {
                editor.FocusWorkspace();
                Json.Close();
                picker.ShowInputPicker(block.Field("KEY"), input => Session.SetField(block.id, "KEY", input));
            }));
        }

        public void DrawFunctionField(RectTransform parent, BlockNode block, BlockVisualLayout.Item item, int part)
        {
            var rect = item.rect;
            if (block.type == "function")
            {
                var image = widgets.CreatePanel(WorkspaceRenderer.InlinePartName(item, part), parent, rect.x, rect.y, rect.width, rect.height,
                    editor.CurrentTheme.input, true, ThemeColorRole.Input);
                widgets.ApplyInputSkin(image);
                var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
                image.gameObject.AddComponent<BlockFieldContextMenu>();
                button.targetGraphic = image;
                var navigation = button.navigation;
                navigation.mode = UnityEngine.UI.Navigation.Mode.None;
                button.navigation = navigation;
                var caption = widgets.CreateLabel("Caption", image.transform, item.text, 8, 0, rect.width - 28, rect.height,
                    14, editor.CurrentTheme.inputText, false, ThemeColorRole.InputText);
                caption.rectTransform.anchorMin = Vector2.zero;
                caption.rectTransform.anchorMax = Vector2.one;
                caption.rectTransform.offsetMin = new Vector2(8, 0);
                caption.rectTransform.offsetMax = new Vector2(-28, 0);
                var edit = widgets.CreateLabel("EditMark", image.transform, "...", rect.width - 22, 0, 16, rect.height,
                    14, editor.CurrentTheme.inputText, false, ThemeColorRole.InputText);
                edit.rectTransform.anchorMin = edit.rectTransform.anchorMax = new Vector2(1, .5f);
                edit.rectTransform.pivot = new Vector2(1, .5f);
                edit.rectTransform.anchoredPosition = new Vector2(-6, 0);
                button.onClick.AddListener(() => editor.Safe(() =>
                {
                    editor.Select(block.id);
                    EditFunction();
                }));
                return;
            }

            var definitions = FunctionDefinitions().ToArray();
            var bound = definitions.FirstOrDefault(node => node.id == block.procedureId);
            string name = bound?.Field("NAME") ?? block.Field("NAME");
            var names = definitions.Select(node => node.Field("NAME")).Append(name).Distinct().OrderBy(value => value).ToArray();
            var choices = names.Append("+ New function...");
            bool needsRefresh = bound != null &&
                (name != block.Field("NAME") || !bound.parameters.SequenceEqual(block.parameters)
                    || !bound.parameterIds.SequenceEqual(block.parameterIds));
            if (needsRefresh)
                choices = choices.Append("Refresh signature");

            int selected = Array.IndexOf(names, name);
            TMP_Dropdown dropdown = null;
            dropdown = widgets.CreateDropdown(parent, choices.ToArray(), selected, rect.x, rect.y, rect.width, index =>
            {
                if (index < names.Length)
                    Session.SetField(block.id, "NAME", names[index]);
                else if (index == names.Length)
                {
                    dropdown.SetValueWithoutNotify(selected);
                    Json.Close();
                    picker.ShowNewFunction(block.id, parent.anchoredPosition.x + parent.rect.width + 48, -parent.anchoredPosition.y);
                }
                else
                    Session.SetField(block.id, "NAME", name);
            }, 240);
            dropdown.name = WorkspaceRenderer.InlinePartName(item, part);
        }

        void EditFunction()
        {
            Json.Close();
            picker.ShowFunctionSignature(editor.Selected);
        }

    }
}
