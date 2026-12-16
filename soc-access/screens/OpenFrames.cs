using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// Whether the message has been up for more than a few frames. A host that takes the game over
    /// shows its message for a single frame, and a screen that came and went in it would have the
    /// page underneath say its name again. Counted in frames and not in seconds, because the frame
    /// that does the work can be a long one.
    /// </summary>
    [ModOwned("the frame the game's message was first seen up, dropped when it is seen down")]
    public sealed class OpenFrames
    {
        public const int Needed = 3;

        private int _since = -1;

        public bool HasStayed(bool open, int frame)
        {
            if (!open)
            {
                _since = -1;
                return false;
            }

            if (_since < 0)
            {
                _since = frame;
            }

            return frame - _since >= Needed;
        }
    }
}
