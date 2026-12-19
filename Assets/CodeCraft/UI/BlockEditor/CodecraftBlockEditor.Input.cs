using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Routes keyboard and pointer input to the focused workspace and dispatches game input events to the
    /// running program.
    /// </summary>
    public partial class CodecraftBlockEditor
    {
        static CodecraftBlockEditor keyboardOwner;
        static int lastPointerFrame = -1;
        static bool mousePressedOnUi;

        public bool HasKeyboardFocus
        {
            get
            {
                var selected = EventSystem.current?.currentSelectedGameObject;
                if (selected && selected.activeInHierarchy)
                    return selected.GetComponentInParent<CodecraftBlockEditor>() == this;
                if (!keyboardOwner || !keyboardOwner.isActiveAndEnabled)
                    keyboardOwner = this;
                return keyboardOwner == this;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetInput()
        {
            keyboardOwner = null;
            lastPointerFrame = -1;
            mousePressedOnUi = false;
        }

        public void FocusWorkspace()
        {
            keyboardOwner = this;
            var events = EventSystem.current;
            var selected = events ? events.currentSelectedGameObject : null;
            if (selected && selected.GetComponentInParent<CodecraftBlockEditor>() != this)
                events.SetSelectedGameObject(null);
        }

        void ReleaseKeyboardFocus()
        {
            if (keyboardOwner == this)
                keyboardOwner = null;
        }

        internal void HandleWorkspaceClick(string blockId, PointerEventData pointer)
        {
            if (pointer.button == PointerEventData.InputButton.Right)
                ShowContextMenu(blockId, pointer.position);
            else if (pointer.button == PointerEventData.InputButton.Left)
                Select(blockId);
        }

        public void BeginPan(PointerEventData pointer)
        {
            EndPan();
            if (pointer.button != PointerEventData.InputButton.Right)
                drag.BeginPanAt(pointer.position);
        }

        public void Pan(PointerEventData pointer) => drag.PanAt(pointer.position);

        public void Paste()
        {
            var pointer = (Pointer)Mouse.current ?? Pointer.current;
            if (pointer != null)
                PasteAt(ToWorkspace(pointer.position.ReadValue()));
        }

        void HandleWorkspaceInput()
        {
            var mouse = Mouse.current;
            FocusPressedPanel(mouse);
            if (contextMenu?.IsOpen == true && mouse != null && mouse.rightButton.wasPressedThisFrame &&
                !contextMenu.Contains(mouse.position.ReadValue()))
                contextMenu.Close();

            var keyboard = Keyboard.current;
            if (keyboardOwner && keyboardOwner.dialogs?.IsPickingInput == true)
            {
                if (keyboardOwner == this && keyboard != null)
                    CapturePickerInput(keyboard);
                return;
            }
            if (dialogs?.IsPickingInput == true) return;

            var selected = EventSystem.current?.currentSelectedGameObject;
            if (keyboard != null && !(selected && selected.GetComponent<TMP_InputField>()))
                HandleKeyboard(keyboard);
            if (Runner != null && mouse != null && !mousePressedOnUi)
                HandleMousePresses(mouse);
        }

        void CapturePickerInput(Keyboard keyboard)
        {
            foreach (var key in keyboard.allKeys)
                if (key.wasPressedThisFrame)
                {
                    dialogs.CaptureInput(CodecraftInput.Id(key.keyCode));
                    return;
                }
        }

        void HandleKeyboard(Keyboard keyboard)
        {
            bool commandModifier = keyboard.ctrlKey.isPressed || keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed;
            if (HasKeyboardFocus)
            {
                if (commandModifier && keyboard.zKey.wasPressedThisFrame)
                {
                    if (keyboard.shiftKey.isPressed) Safe(Redo);
                    else Safe(Undo);
                }
                if (commandModifier && keyboard.yKey.wasPressedThisFrame) Safe(Redo);
                if (commandModifier && keyboard.eKey.wasPressedThisFrame) ShowExportJson();
                if (commandModifier && keyboard.oKey.wasPressedThisFrame) ShowLoadJson();
                if (commandModifier && keyboard.cKey.wasPressedThisFrame) Copy();
                if (commandModifier && keyboard.vKey.wasPressedThisFrame) Paste();
                if (keyboard.deleteKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame) DeleteSelected();
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    CancelDrag();
                    ClosePopups();
                    dialogs?.Close();
                }
                if (commandModifier && (keyboard.zKey.wasPressedThisFrame || keyboard.yKey.wasPressedThisFrame ||
                    keyboard.eKey.wasPressedThisFrame || keyboard.oKey.wasPressedThisFrame ||
                    keyboard.cKey.wasPressedThisFrame || keyboard.vKey.wasPressedThisFrame))
                    return;
            }

            foreach (var key in keyboard.allKeys)
                if (key.wasPressedThisFrame)
                    Safe(() => Runner?.InputPressed(input => CodecraftInput.TryKeyboardKey(input, out var binding) && binding == key.keyCode));
        }

        void HandleMousePresses(Mouse mouse)
        {
            foreach (var binding in CodecraftInput.MouseButtons)
            {
                if (!binding.control(mouse).wasPressedThisFrame) continue;
                Safe(() => Runner?.Key(binding.id));
            }
        }

        // A child button or input field can handle pointer down before it reaches the window.
        // Check the top hit once across all panels without consuming the control's event.
        static void FocusPressedPanel(Mouse mouse)
        {
            if (lastPointerFrame == Time.frameCount) return;
            lastPointerFrame = Time.frameCount;
            mousePressedOnUi = false;
            if (mouse != null)
            {
                foreach (var binding in CodecraftInput.MouseButtons)
                {
                    if (!binding.control(mouse).wasPressedThisFrame) continue;
                    mousePressedOnUi = FocusPanelAt(mouse.position.ReadValue());
                    break;
                }
            }

            var pen = Pen.current;
            if (pen != null && pen.tip.wasPressedThisFrame)
                FocusPanelAt(pen.position.ReadValue());

            var screen = Touchscreen.current;
            if (screen == null) return;
            foreach (var touch in screen.touches)
                if (touch.press.wasPressedThisFrame)
                    FocusPanelAt(touch.position.ReadValue());
        }

        static bool FocusPanelAt(Vector2 position)
        {
            var events = EventSystem.current;
            if (!events) return false;
            var hits = new List<RaycastResult>();
            events.RaycastAll(new PointerEventData(events) { position = position }, hits);
            if (hits.Count > 0)
            {
                var window = hits[0].gameObject.GetComponentInParent<CodecraftPanelWindow>();
                if (window && window.isActiveAndEnabled)
                    window.BringToFront();
            }
            return hits.Any(hit => hit.module is GraphicRaycaster);
        }
    }
}
