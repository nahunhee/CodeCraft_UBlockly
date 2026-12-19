using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Connects the prefab's name, signature and input pickers to WorkspaceSession edits requested by
    /// WorkspaceDialogs.
    /// </summary>
    public class BlockEditorDialogs
    {
        readonly WorkspaceSession session;
        readonly CodecraftOverlayView overlay;
        CodecraftOverlayView.Window current;
        public RectTransform CurrentDialog => current?.panel;
        int inputPickerOpenFrame;
        string selectedInput;
        public bool IsPickingInput => current == overlay.inputPicker;

        internal void CaptureInput(string input)
        {
            if (IsPickingInput && Time.frameCount > inputPickerOpenFrame)
                SelectInput(input);
        }

        public void ShowInputPicker(string input, Action<string> apply)
        {
            var window = overlay.inputPicker;
            Open(window);
            inputPickerOpenFrame = Time.frameCount;
            EventSystem.current?.SetSelectedGameObject(null);
            SelectInput(input);
            foreach (var choice in window.choices)
                overlay.SetAction(choice.button, () => SelectInput(choice.input));
            overlay.SetAction(window.applyButton, () =>
            {
                if (!CodecraftInput.IsSupported(selectedInput)) return;
                try { apply(selectedInput); Close(); }
                catch (Exception exception) { window.error.text = exception.Message; }
            });
        }

        void SelectInput(string input)
        {
            var window = overlay.inputPicker;
            if (CodecraftInput.TryKeyboardKey(input, out var key))
                input = CodecraftInput.Id(key);
            selectedInput = input;
            foreach (var choice in window.choices)
                if (choice.highlight)
                    choice.highlight.SetActive(choice.input == input);
            window.selection.text = CodecraftInput.Label(input);
            window.applyButton.interactable = CodecraftInput.IsSupported(input);
            window.error.text = "";
        }

        public void ShowNewMessage(Action<string> select, Func<IEnumerable<string>> existingNames)
        {
            var window = overlay.newMessage;
            Open(window); window.error.text = "";
            window.name.SetTextWithoutNotify("");
            overlay.SetAction(window.createButton, () =>
            {
                string name = window.name.text.Trim();
                if (name.Length == 0) { window.error.text = "Enter a signal name."; return; }
                if (existingNames().Contains(name))
                { window.error.text = "This signal already exists. Select it from the list."; return; }
                try { select(name); Close(); }
                catch (Exception exception) { window.error.text = exception.Message; }
            });
            window.name.Select(); window.name.ActivateInputField();
        }

        public BlockEditorDialogs(WorkspaceSession session, CodecraftOverlayView overlay)
        {
            this.session = session;
            this.overlay = overlay;
        }

        public void Close()
        {
            if (current?.root) current.root.SetActive(false);
            current = null;
        }

        void Open(CodecraftOverlayView.Window window)
        {
            Close();
            current = window;
            window.root.SetActive(true);
            window.root.transform.SetAsLastSibling();
            overlay.SetAction(window.closeButton, Close);
        }

        public void ShowFunctionSignature(string blockId)
        {
            var block = session.Document.Get(blockId);
            ShowFunction(block.Field("NAME"), block.parameters.ToArray(),
                (name, arguments) => session.UpdateFunction(blockId, name, arguments));
        }

        public void ShowNewFunction(string callId, float x, float y)
        {
            ShowFunction(session.NewNode("function").Field("NAME"), Array.Empty<string>(),
                (name, arguments) => session.CreateFunction(name, arguments, x, y, callId));
        }

        void ShowFunction(string name, string[] arguments, Action<string, string[]> apply)
        {
            var window = overlay.function;
            Open(window);
            window.name.SetTextWithoutNotify(name);
            window.arguments.SetTextWithoutNotify(string.Join(", ", arguments));
            window.error.text = "";
            overlay.SetAction(window.applyButton, () =>
            {
                var text = window.arguments.text;
                var names = string.IsNullOrWhiteSpace(text) ? Array.Empty<string>()
                    : text.Split(',').Select(argument => argument.Trim()).ToArray();
                try { apply(window.name.text.Trim(), names); Close(); }
                catch (Exception exception) { window.error.text = exception.Message; }
            });
            window.name.Select();
            window.name.ActivateInputField();
        }

        public void ShowNewVariable(Action<string> select, Func<IEnumerable<string>> existingNames)
        {
            var window = overlay.newVariable;
            Open(window);
            window.error.text = "";
            overlay.SetAction(window.createButton, () =>
            {
                string name = window.name.text.Trim();
                if (name.Length == 0) { window.error.text = "Enter a variable name."; return; }
                if (existingNames().Contains(name))
                {
                    window.error.text = "This variable already exists.";
                    return;
                }
                try { select(name); Close(); }
                catch (Exception exception) { window.error.text = exception.Message; }
            });
            window.name.Select();
            window.name.ActivateInputField();
        }

    }
}
