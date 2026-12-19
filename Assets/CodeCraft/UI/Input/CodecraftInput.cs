using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Maps Input System keys and mouse buttons to the stable input IDs used by event blocks and the
    /// picker.
    /// </summary>
    internal static class CodecraftInput
    {
        public const string MouseLeft = "mouse_left", MouseRight = "mouse_right", MouseMiddle = "mouse_middle",
            MouseBack = "mouse_back", MouseForward = "mouse_forward";

        public static readonly (string id, Func<Mouse, ButtonControl> control)[] MouseButtons =
        {
            (MouseLeft, mouse => mouse.leftButton),
            (MouseRight, mouse => mouse.rightButton),
            (MouseMiddle, mouse => mouse.middleButton),
            (MouseBack, mouse => mouse.backButton),
            (MouseForward, mouse => mouse.forwardButton)
        };

        public static string Id(Key key) => key switch
        {
            Key.LeftMeta => "leftmeta",
            Key.RightMeta => "rightmeta",
            Key.RightAlt => "rightalt",
            _ => key.ToString().ToLowerInvariant()
        };

        public static bool TryKeyboardKey(string id, out Key key)
            => Enum.TryParse(id, true, out key) && key != Key.None && Enum.IsDefined(typeof(Key), key);

        public static bool IsSupported(string id)
        {
            foreach (var button in MouseButtons)
                if (button.id == id) return true;
            return TryKeyboardKey(id, out _);
        }

        public static string Label(string id)
        {
            switch (id)
            {
                case MouseLeft: return "Left mouse button";
                case MouseRight: return "Right mouse button";
                case MouseMiddle: return "Middle mouse button";
                case MouseBack: return "Mouse Back button";
                case MouseForward: return "Mouse Forward button";
            }

            if (TryKeyboardKey(id, out var key))
            {
                if (key == Key.LeftMeta) return "Left Meta";
                if (key == Key.RightMeta) return "Right Meta";
                if (key == Key.RightAlt) return "Right Alt";
                string name = key.ToString();
                return name.StartsWith("Digit", StringComparison.Ordinal) ? name.Substring(5) : name;
            }
            return id;
        }
    }
}
