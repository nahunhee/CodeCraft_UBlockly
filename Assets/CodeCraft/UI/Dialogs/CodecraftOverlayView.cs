using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Holds serialized references to the panel's reusable modal windows so dialog controllers can bind
    /// them without rebuilding the hierarchy.
    /// </summary>
    [DisallowMultipleComponent]
    public class CodecraftOverlayView : MonoBehaviour
    {
        /// <summary>
        /// Base set of prefab references shared by overlay windows that show and hide a root object.
        /// </summary>
        [Serializable]
        public class Window
        {
            public GameObject root;
            public RectTransform panel;
            public Button closeButton;
        }

        /// <summary>
        /// Extends Window with the text field and controls that WorkspaceJsonDialog uses for export and
        /// import.
        /// </summary>
        [Serializable]
        public class JsonWindow : Window
        {
            public GameObject exportHeading, loadHeading;
            public TMP_InputField input;
            public TMP_Text error;
            public Button copyButton, loadButton;
        }

        /// <summary>
        /// Extends Window with the copy, paste and delete controls that WorkspaceContextMenu binds on each
        /// right-click.
        /// </summary>
        [Serializable]
        public class ContextMenu : Window
        {
            public Button backdrop, copyButton, pasteButton, deleteButton;
        }

        /// <summary>
        /// Extends Window with fields and validation feedback for editing a function signature through
        /// BlockEditorDialogs.
        /// </summary>
        [Serializable]
        public class FunctionWindow : Window
        {
            public TMP_InputField name, arguments;
            public TMP_Text error;
            public Button applyButton;
        }

        /// <summary>
        /// Extends Window with a name field and confirmation controls reused when creating a named symbol.
        /// </summary>
        [Serializable]
        public class NameEntryWindow : Window
        {
            public TMP_InputField name;
            public TMP_Text error;
            public Button createButton;
        }

        /// <summary>
        /// Maps a keyboard or mouse input ID to the button and selection highlight used by the input
        /// picker.
        /// </summary>
        [Serializable]
        public class InputChoice
        {
            public string input;
            public Button button;
            public GameObject highlight;
        }

        /// <summary>
        /// Extends Window with the input choices that BlockEditorDialogs displays for a key or mouse
        /// event.
        /// </summary>
        [Serializable]
        public class InputPickerWindow : Window
        {
            public TMP_Text selection, error;
            public Button applyButton;
            public InputChoice[] choices = Array.Empty<InputChoice>();
        }

        public JsonWindow json = new JsonWindow();
        public ContextMenu contextMenu = new ContextMenu();
        public FunctionWindow function = new FunctionWindow();
        public NameEntryWindow newVariable = new NameEntryWindow();

        public NameEntryWindow newMessage = new NameEntryWindow();
        [UnityEngine.Serialization.FormerlySerializedAs("keyCapture")]
        public InputPickerWindow inputPicker = new InputPickerWindow();

        readonly Dictionary<Button, UnityAction> buttonActions = new Dictionary<Button, UnityAction>();

        // Replace only our runtime callback; retain listeners configured in the Inspector.
        public void SetAction(Button button, Action action)
        {
            if (!button) return;
            if (buttonActions.TryGetValue(button, out var previous)) button.onClick.RemoveListener(previous);
            UnityAction callback = () => action?.Invoke();
            buttonActions[button] = callback;
            button.onClick.AddListener(callback);
        }

        public void HideAll()
        {
            foreach (var window in new Window[] { json, contextMenu, function, newVariable, newMessage, inputPicker })
                if (window.root) window.root.SetActive(false);
        }
    }
}
