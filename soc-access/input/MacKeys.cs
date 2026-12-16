using UnityEngine.InputSystem;
using SongsOfConquestAccess.Speech.Mac;

namespace SongsOfConquestAccess.Input
{
    /// <summary>
    /// THE ONE RULE FOR MODIFIER KEYS ON A MAC, and why it is as small as it is.
    ///
    /// The mod's chords keep their Windows modifiers on a Mac: Ctrl is the Control key, Alt is
    /// the Option key (Unity reports Option as Alt), Shift is Shift. Ctrl is NOT swapped for
    /// Command wholesale because this game reads the PHYSICAL Control key inside its own handlers
    /// (<c>IInputManager.IsCtrlHeld</c> is <c>Keyboard.current.ctrlKey</c>, decompiled from the Mac build as from the Windows one):
    /// Ctrl+Enter is the game's Ctrl+click and Ctrl+digit its troop split only while Control is
    /// down, so a chord that replays one of those handlers has to hold the key the handler reads.
    ///
    /// The one remapping: a Ctrl binding on one of the four arrow keys is Cmd on the Mac, Shift
    /// stacking, because all four Ctrl+arrow combinations are Mission Control shortcuts that macOS
    /// keeps by default and never reach the game (Civilization VI's Mac port draws the same line).
    /// The affected defaults are the review buffer's four (previous and next buffer, previous and
    /// next line) and the table's four corners, whose Ctrl+Alt becomes Cmd+Option and so also
    /// stays off VoiceOver's Ctrl+Option. Chords macOS or the app menu take first remain unusable and are documented rather
    /// than remapped: Cmd+Q, Cmd+H, Cmd+M, Cmd+Tab, Cmd+Space, Ctrl+Space with several input
    /// sources, F11.
    ///
    /// Command is also a modifier of its own on the Mac: a binding declares whether it wants it
    /// (<see cref="KeyboardBinding.Cmd"/>, what a captured Cmd chord stores) and every binding is
    /// matched with Command's state included, so Cmd+Q on its way to the app menu never fires the
    /// bare Q gesture. The rule is applied in exactly three places: the match
    /// (<see cref="KeyboardBinding.MatchesKeyDown"/>), the spoken chord (<see cref="ChordNames"/>)
    /// and the game-conflict check (<see cref="ModKeybindConflicts"/>); all three ask
    /// <see cref="KeyboardBinding.CtrlHere"/> and <see cref="KeyboardBinding.CmdHere"/> rather than
    /// the declared flags.
    /// </summary>
    public static class MacKeys
    {
        /// <summary>Whether the rule is in force: the game runs on macOS. Read once.</summary>
        public static readonly bool Active = Platform.IsMacOS;

        /// <summary>Whether <paramref name="binding"/>'s declared Ctrl stands for Command on this
        /// platform: on the Mac, a Ctrl chord on an arrow key that does not already name Cmd.</summary>
        public static bool CtrlBecomesCmd(KeyboardBinding binding)
        {
            return CtrlBecomesCmd(binding, Active);
        }

        /// <summary>The same with the platform passed in, so the rule is testable off a Mac.</summary>
        public static bool CtrlBecomesCmd(KeyboardBinding binding, bool mac)
        {
            return mac && binding != null && binding.Ctrl && !binding.Cmd && IsArrow(binding.Key);
        }

        public static bool IsArrow(Key key)
        {
            switch (key)
            {
                case Key.UpArrow:
                case Key.DownArrow:
                case Key.LeftArrow:
                case Key.RightArrow:
                    return true;
                default:
                    return false;
            }
        }
    }
}
