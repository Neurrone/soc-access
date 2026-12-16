using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SongsOfConquestAccess.Input
{
    public sealed class KeyboardDisplayNameBinding : InputBinding
    {
        public KeyboardDisplayNameBinding(string displayName, bool ctrl = false, bool shift = false, bool alt = false, bool cmd = false)
        {
            DisplayName = displayName ?? string.Empty;
            Ctrl = ctrl;
            Shift = shift;
            Alt = alt;
            Cmd = cmd;
        }

        public string DisplayName { get; private set; }

        public bool Ctrl { get; private set; }

        public bool Shift { get; private set; }

        public bool Alt { get; private set; }

        /// <summary>The Command key (<see cref="KeyboardBinding.Cmd"/>). A display-name binding is
        /// only ever a punctuation key, never an arrow, so there is no Ctrl-to-Cmd rule to apply
        /// here: the declared flags are the chord on every platform.</summary>
        public bool Cmd { get; private set; }

        public override string Id
        {
            get
            {
                return "keyboard-display:"
                    + DisplayName
                    + ":ctrl="
                    + Ctrl
                    + ":shift="
                    + Shift
                    + ":alt="
                    + Alt
                    + (Cmd ? ":cmd=True" : string.Empty);
            }
        }

        public override bool MatchesKeyDown(
            KeyControl keyControl,
            AccessibilityInputRouter.KeyboardStateSnapshot state,
            out Key pressedKey)
        {
            pressedKey = keyControl != null ? keyControl.keyCode : Key.None;
            return keyControl != null
                && keyControl.displayName == DisplayName
                && state != null
                && state.Ctrl == Ctrl
                && state.Shift == Shift
                && state.Alt == Alt
                && state.Cmd == Cmd;
        }
    }
}
