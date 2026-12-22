using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Speech;

namespace SongsOfConquestAccess.Buffers
{
    public sealed class ReviewBufferController
    {
        // The game's own sound for an action it refuses.
        private const string EdgeSound = "Common_NegativeBeep";

        private readonly ReviewBufferManager _buffers;

        public ReviewBufferController(ReviewBufferManager buffers)
        {
            _buffers = buffers;
        }

        public void PreviousBuffer()
        {
            SpeakBuffer(_buffers.MovePreviousVisibleBuffer());
        }

        public void NextBuffer()
        {
            SpeakBuffer(_buffers.MoveNextVisibleBuffer());
        }

        public void PreviousBufferLine()
        {
            SpeakMove(_buffers.MovePreviousBufferLine());
        }

        public void NextBufferLine()
        {
            SpeakMove(_buffers.MoveNextBufferLine());
        }

        public void FirstBufferLine()
        {
            SpeakMove(_buffers.MoveFirstBufferLine());
        }

        public void LastBufferLine()
        {
            SpeakMove(_buffers.MoveLastBufferLine());
        }

        private static void SpeakBuffer(ReviewBuffer buffer)
        {
            if (buffer == null)
            {
                return;
            }

            string line = buffer.CurrentLine;
            if (string.IsNullOrWhiteSpace(line))
            {
                Speak(ModText.Get(ModStrings.UI.ReviewBufferLine, buffer.Label, ModText.Get(ModStrings.UI.BufferEmpty)));
                return;
            }

            Speak(ModText.Get(ModStrings.UI.ReviewBufferLine, buffer.Label, line));
        }

        private static void SpeakMove(ReviewBufferLineMove move)
        {
            if (move == null || move.Buffer == null)
            {
                return;
            }

            string line = move.Buffer.CurrentLine;
            if (string.IsNullOrWhiteSpace(line))
            {
                Speak(ModText.Get(ModStrings.UI.BufferEmpty));
                return;
            }

            // Already on the first or the last line: the line is read again, with the sound that
            // says there is nothing past it.
            if (move.Result != ReviewBufferMoveResult.Moved)
            {
                NativeSoundUtility.PostEvent(EdgeSound);
            }

            Speak(line);
        }

        private static void Speak(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            SpeechPipeline.Output(new SpeechRequest(text, interrupt: false));
        }
    }
}
