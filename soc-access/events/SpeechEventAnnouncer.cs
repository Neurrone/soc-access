using SongsOfConquestAccess.Speech;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Events
{
    [ModOwned("the mod's event wiring")]
    public sealed class SpeechEventAnnouncer
    {
        private bool _attached;

        public void Attach()
        {
            if (_attached)
            {
                return;
            }

            AccessibilityEventBus.Subscribe(OnAccessibilityEvent);
            _attached = true;
        }

        public void Detach()
        {
            if (!_attached)
            {
                return;
            }

            AccessibilityEventBus.Unsubscribe(OnAccessibilityEvent);
            _attached = false;
        }

        private static void OnAccessibilityEvent(IAccessibilityEvent accessibilityEvent)
        {
            if (accessibilityEvent == null)
            {
                return;
            }

            string text = AccessibilityEventBus.TextOf(accessibilityEvent);
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            SpeechPipeline.Output(new SpeechRequest(text, false));
        }
    }
}
