using UnityEngine.InputSystem;

namespace SongsOfConquestAccess.Input
{
    public sealed class KeyboardBinding : InputBinding
    {
        public KeyboardBinding(Key key, bool ctrl = false, bool shift = false, bool alt = false, string displayName = null, bool cmd = false)
        {
            Key = key;
            Ctrl = ctrl;
            Shift = shift;
            Alt = alt;
            Cmd = cmd;
            DisplayName = displayName ?? string.Empty;
        }

        public Key Key { get; private set; }

        /// <summary>The character the key printed on the keyboard it was captured on, or empty for
        /// a compiled-in default. Not part of the match or the id: it is what the override's
        /// display-name twin is made from (<c>ModSettings.ApplyKeybindOverride</c>), so a chord
        /// captured on a key one keyboard calls OEM1 and prints as a backslash also fires where
        /// the backslash is the Backslash key.</summary>
        public string DisplayName { get; private set; }

        /// <summary>The DECLARED modifiers - what the compiled-in default or the captured chord
        /// said. What the chord is on the running platform is <see cref="CtrlHere"/> and
        /// <see cref="CmdHere"/> (<see cref="MacKeys"/>); Shift and Alt mean the same everywhere.</summary>
        public bool Ctrl { get; private set; }

        public bool Shift { get; private set; }

        public bool Alt { get; private set; }

        /// <summary>The Command key, a modifier only a Mac has. False for every compiled-in default;
        /// true for a chord captured with Command held, which the codec keeps.</summary>
        public bool Cmd { get; private set; }

        /// <summary>Whether the chord holds the Control key on this platform.</summary>
        public bool CtrlHere
        {
            get { return Ctrl && !MacKeys.CtrlBecomesCmd(this); }
        }

        /// <summary>Whether the chord holds the Command key on this platform.</summary>
        public bool CmdHere
        {
            get { return Cmd || MacKeys.CtrlBecomesCmd(this); }
        }

        public override string Id
        {
            get
            {
                return "keyboard:"
                    + Key
                    + ":ctrl="
                    + Ctrl
                    + ":shift="
                    + Shift
                    + ":alt="
                    + Alt
                    // Appended only where it is set, so the id of every chord that has no Command
                    // in it reads as it always has.
                    + (Cmd ? ":cmd=True" : string.Empty);
            }
        }

        public override bool MatchesKeyDown(
            UnityEngine.InputSystem.Controls.KeyControl keyControl,
            AccessibilityInputRouter.KeyboardStateSnapshot state,
            out Key pressedKey)
        {
            // The key that physically went down, numpad or main block, is what the router watches
            // for the release; the binding's own key names only the pair.
            pressedKey = keyControl != null ? keyControl.keyCode : Key;
            return keyControl != null
                && KeyAliases.Canonical(Key) == KeyAliases.Canonical(keyControl.keyCode)
                && state != null
                && state.Ctrl == CtrlHere
                && state.Shift == Shift
                && state.Alt == Alt
                && state.Cmd == CmdHere;
        }
    }
}
