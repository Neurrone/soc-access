using System;
using SongsOfConquest.Common.Localization;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>Why <see cref="SubjectSlot{TAdapter}.Sync"/> answered with a different adapter, or
    /// <see cref="None"/> when it kept the one it had.</summary>
    public enum SlotChange
    {
        /// <summary>The same adapter as last frame.</summary>
        None,

        /// <summary>A different menu, a different subject, a different context, or a menu that closed
        /// and opened again: what the screen describes is a new thing.</summary>
        SubjectChanged,

        /// <summary>The same subject, read again in another language: the slot's own language key
        /// moved, or the menu object changed on the very call the language did with the subject
        /// unchanged (a source that answers with an adapter it rebuilt for the language).</summary>
        LanguageChanged,
    }

    /// <summary>
    /// The one place an adapter is held, used by <see cref="LiveScreen{TAdapter}"/> and
    /// <see cref="AdaptedSource{TMenu, TAdapter}"/> so the two cannot drift apart
    /// (<c>adapter-lifetime-plan.md</c>). The adapter is rebuilt when any part of its key moves, and
    /// every part is read from the game by the caller each frame:
    ///
    /// <list type="number">
    /// <item>the menu object the source found, compared by reference;</item>
    /// <item>the subject the menu is showing, compared with <see cref="object.Equals(object, object)"/>:
    /// the game reuses one menu object for many subjects (one pre-battle page for every battle);</item>
    /// <item>the part of the game context the adapter describes, compared with <c>Equals</c>, when
    /// the holder passes one: the game and the team in control (<c>GameContext.Player</c>) for a
    /// screen over the player's own things, so a hot-seat hand-over rebuilds it as a new subject
    /// (adapter-lifetime-plan.md, Phase 7);</item>
    /// <item>one continuous presence, when the slot is built with it: an adapter that has been
    /// present and is then seen not present is SPENT. It is kept, because the screen asks
    /// <c>IsPresent</c> through it while the menu is closed, and on the first frame it answers
    /// present again it is replaced before anything reads it. Nothing is built while the menu is
    /// closed;</item>
    /// <item>the language, compared by reference, when the slot is built with it.</item>
    /// </list>
    ///
    /// The previous adapter is disposed exactly once, before its replacement is built. A
    /// <c>Dispose</c> that throws is reported and does not stop the replacement; an adapter
    /// constructor that throws leaves the slot empty, with the key recorded so it is not retried
    /// every frame.
    /// </summary>
    [Scoped(ContextPart.Subject)]
    public sealed class SubjectSlot<TAdapter> where TAdapter : class
    {
        private readonly bool _trackPresence;
        private readonly bool _trackLanguage;
        private readonly Action<Exception> _disposeFailed;

        private bool _hasKey;
        private object _menu;
        private object _subject;
        private object _context;
        private object _language;
        // The language the caller passed last time, tracked or not: what tells a menu object replaced
        // because the language changed from one replaced because the subject did.
        private object _seenLanguage;
        private TAdapter _adapter;
        private bool _wasPresent;
        private bool _spent;

        /// <param name="trackPresence">Rebuild an adapter that was present, went away and came back.</param>
        /// <param name="trackLanguage">Rebuild when the language object changes.</param>
        /// <param name="disposeFailed">Told when an outgoing adapter's <c>Dispose</c> throws.</param>
        public SubjectSlot(bool trackPresence, bool trackLanguage, Action<Exception> disposeFailed)
        {
            _trackPresence = trackPresence;
            _trackLanguage = trackLanguage;
            _disposeFailed = disposeFailed;
        }

        /// <summary>Whether the language is part of the key. A caller that is told no may still pass it,
        /// so that the answer can tell a menu replaced for the language from a new subject.</summary>
        public bool TracksLanguage
        {
            get { return _trackLanguage; }
        }

        /// <summary>The adapter the last <see cref="Sync"/> answered with, or null.</summary>
        public TAdapter Adapter
        {
            get { return _adapter; }
        }

        /// <summary>
        /// Point the slot at what the game shows now. <paramref name="build"/> is called only when
        /// the key moved and <paramref name="menu"/> is not null. The answer says whether, and why,
        /// <see cref="Adapter"/> is a different object afterwards.
        /// </summary>
        public SlotChange Sync(object menu, object subject, object language, Func<object, TAdapter> build)
        {
            return Sync(menu, subject, null, language, build);
        }

        /// <summary>As <see cref="Sync(object, object, object, Func{object, TAdapter})"/>, with the part
        /// of the game context the adapter describes: a different <paramref name="context"/> is a new
        /// subject. Null for a holder that does not key on the context.</summary>
        public SlotChange Sync(object menu, object subject, object context, object language, Func<object, TAdapter> build)
        {
            bool languageMoved = _hasKey && !ReferenceEquals(language, _seenLanguage);
            _seenLanguage = language;
            if (!_trackLanguage)
            {
                language = null;
            }

            SlotChange change = SlotChange.None;
            if (!_hasKey || !Equals(subject, _subject) || !Equals(context, _context))
            {
                change = SlotChange.SubjectChanged;
            }
            else if (!ReferenceEquals(menu, _menu))
            {
                // A screen whose source answers with an adapter (its Adapt is a cast) is handed a new
                // object when that source rebuilds for the language: the same subject, not a new one.
                change = languageMoved && _adapter != null && menu != null
                    ? SlotChange.LanguageChanged
                    : SlotChange.SubjectChanged;
            }
            else if (_adapter != null && ReopenedAfterClosing())
            {
                change = SlotChange.SubjectChanged;
            }
            else if (!_spent && !ReferenceEquals(language, _language))
            {
                // A spent adapter waits for its menu to open again, which rebuilds it in whatever
                // language is current then; nothing is built while the menu is closed.
                change = SlotChange.LanguageChanged;
            }

            if (change == SlotChange.None)
            {
                return SlotChange.None;
            }

            TAdapter previous = _adapter;
            _hasKey = true;
            _menu = menu;
            _subject = subject;
            _context = context;
            _language = language;
            _adapter = null;
            _wasPresent = false;
            _spent = false;
            Dispose(previous);

            if (menu != null)
            {
                _adapter = build(menu);
                if (_trackPresence)
                {
                    IPresent present = _adapter as IPresent;
                    _wasPresent = present != null && present.IsPresent();
                }
            }

            return previous == null && _adapter == null ? SlotChange.None : change;
        }

        /// <summary>Forget the key and dispose the adapter: the screen was told to let go.</summary>
        public void Clear()
        {
            TAdapter previous = _adapter;
            _hasKey = false;
            _menu = null;
            _subject = null;
            _context = null;
            _language = null;
            _seenLanguage = null;
            _adapter = null;
            _wasPresent = false;
            _spent = false;
            Dispose(previous);
        }

        /// <summary>The presence edge: true on the first frame a spent adapter answers present.
        /// Asked only while the menu, subject and slot are unchanged.</summary>
        private bool ReopenedAfterClosing()
        {
            if (!_trackPresence)
            {
                return false;
            }

            IPresent present = _adapter as IPresent;
            if (present == null)
            {
                return false;
            }

            bool isPresent = present.IsPresent();
            if (_spent)
            {
                return isPresent;
            }

            if (_wasPresent && !isPresent)
            {
                _spent = true;
            }

            _wasPresent = isPresent;
            return false;
        }

        private void Dispose(TAdapter adapter)
        {
            IDisposable disposable = adapter as IDisposable;
            if (disposable == null)
            {
                return;
            }

            try
            {
                disposable.Dispose();
            }
            catch (Exception exception)
            {
                _disposeFailed?.Invoke(exception);
            }
        }
    }

    /// <summary>The language the game is reading its text in now, for a slot's key: the handler's
    /// <c>CurrentLanguage</c>, which <c>LocalizationHandlerBase.SetCurrentLanguage</c> replaces with
    /// another definition on a switch, so it is compared by reference. Read from the game each time
    /// it is asked, never from a hook.</summary>
    public static class GameLanguage
    {
        public static object Current
        {
            get
            {
                ILocalizationHandler localization = GlobalLocalizationVariables.LocalizationHandler;
                return localization != null ? localization.CurrentLanguage : null;
            }
        }
    }
}
