using System.Runtime.InteropServices;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Speech.Mac;

namespace SongsOfConquestAccess.Input
{
    /// <summary>
    /// The physical state of a key, asked of the operating system rather than of Unity's input
    /// system.
    ///
    /// The mod claims a key by marking its input-system event handled, and a handled event is
    /// skipped by the input system without updating the keyboard's state: after the mod has
    /// claimed an Enter press, <c>Keyboard.current.enterKey.isPressed</c> reads false for as long
    /// as the finger stays down. The one thing that must wait for the RELEASE of that Enter is the
    /// text-field handover (a field given the keyboard while Enter is still down acts on it), and
    /// it cannot read the release from a state the mod itself kept from being written. The
    /// operating system knows: Windows through <c>GetAsyncKeyState</c>, macOS through
    /// <c>CGEventSourceKeyState</c> over the combined session state, which is the same question
    /// asked of the same hardware and needs no privacy grant (it is a state read, not an event
    /// tap). Each import is resolved on its first call, so the one for the other platform is never
    /// loaded.
    /// </summary>
    public static class OsKeys
    {
        private const int VkReturn = 0x0D;
        private const int VkEscape = 0x1B;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);

        // The Mac virtual key codes of the two Enter keys (Carbon's kVK_Return and
        // kVK_ANSI_KeypadEnter), and the event source state that covers every input device.
        private const ushort MacReturn = 36;
        private const ushort MacKeypadEnter = 76;
        private const ushort MacEscape = 53;
        private const int MacCombinedSessionState = 0;

        [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics", EntryPoint = "CGEventSourceKeyState")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool MacKeyState(int stateId, ushort key);

        /// <summary>Whether either Enter key is physically down right now.</summary>
        public static bool EnterIsDown()
        {
            try
            {
                if (Platform.IsMacOS)
                {
                    return MacKeyState(MacCombinedSessionState, MacReturn)
                        || MacKeyState(MacCombinedSessionState, MacKeypadEnter);
                }

                return (GetAsyncKeyState(VkReturn) & 0x8000) != 0;
            }
            catch (System.Exception exception)
            {
                LogOnce.Warn("OsKeys.EnterIsDown: asking the operating system for the Enter key", exception);
                return false;
            }
        }

        /// <summary>Whether Escape is physically down right now.</summary>
        public static bool EscapeIsDown()
        {
            try
            {
                return Platform.IsMacOS
                    ? MacKeyState(MacCombinedSessionState, MacEscape)
                    : (GetAsyncKeyState(VkEscape) & 0x8000) != 0;
            }
            catch (System.Exception exception)
            {
                LogOnce.Warn("OsKeys.EscapeIsDown: asking the operating system for the Escape key", exception);
                return false;
            }
        }
    }
}
