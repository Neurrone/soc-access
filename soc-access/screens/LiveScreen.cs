using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// A screen that FINDS ITS OWN MENU, every frame, and reads it through an adapter. The two halves
    /// are the whole contract (AGENTS.md, "Screen Resolution"): <see cref="ResolveMenu"/> answers with
    /// the game object this screen describes now, and <see cref="Adapt"/> wraps one such object once.
    /// Nothing tells a screen when its menu arrives or goes; there is no slot for a hook to write.
    ///
    /// The slot is on the SCREEN rather than on the adapter because several screens have more than
    /// one source behind one page: the message dialog's six, the story text's three, the troop pages'
    /// three hosts. There the source answers with the ADAPTER over whichever of them is drawing, and
    /// <see cref="Adapt"/> is the cast; a screen with one source answers with the menu itself.
    ///
    /// A null slot means the page is not showing: <c>IsActive</c> answers false and <c>Build</c>
    /// declares nothing, so nothing has to be null-guarded twice.
    /// </summary>
    public abstract class LiveScreen<TAdapter> : GraphScreen where TAdapter : class, IPresent
    {
        // The adapter and the key it was built for: the menu the source answered with and, where the
        // screen opts in (adapter-lifetime-plan.md), the subject, presence and language. A menu the
        // source keeps answering costs one reference comparison a frame and a new key gets a new
        // adapter. An adapter lives as long as its key; what it attached to the game (a handler,
        // a native subscription) goes with it, which is why per-menu state belongs on the adapter
        // (AGENTS.md, Screen Resolution).
        //
        // Built on the first SyncLive rather than in the constructor, because what it keys on is
        // asked of the subclass (TracksPresence, TracksLanguage), and a virtual call from a base
        // constructor would reach a subclass whose own fields are not yet assigned.
        [Scoped(ContextPart.Subject)]
        private SubjectSlot<TAdapter> _slot;

        /// <summary>What the screen is reading now, or null. Written only by <see cref="SyncLive"/>
        /// and <see cref="Forget"/>.</summary>
        public TAdapter Live
        {
            get { return _slot != null ? _slot.Adapter : null; }
        }

        /// <summary>Rebuild the adapter when the menu, still the same object, closes and opens again:
        /// one adapter per opening. Asked once, when the slot is built.</summary>
        protected virtual bool TracksPresence
        {
            get { return false; }
        }

        /// <summary>Rebuild the adapter, silently and keeping the cursor, when the game's language
        /// changes. Asked once, when the slot is built.</summary>
        protected virtual bool TracksLanguage
        {
            get { return false; }
        }

        /// <summary>What the menu is showing, for a menu the game re-shows for another subject without
        /// a frame closed between (a tutorial replaced in place): a different answer, compared with
        /// <c>Equals</c>, builds a new adapter. Read from the game every frame, never from a hook.
        /// Null, the default, where the menu object and its presence already say it.</summary>
        protected virtual object SubjectToken(object menu)
        {
            return null;
        }

        /// <summary>Rebuild the adapter, as a new subject, when the team in control or the game changes
        /// (<c>GameContext.Player</c>, adapter-lifetime-plan.md Phase 7). On for a screen over the
        /// player's own things - their kingdom, towns, wielders, armies and what they can do with an
        /// entity - which a hot-seat hand-over makes another player's; off for the map and the battle,
        /// whose per-player state lives in <c>PlayerScope</c> and <c>BattleScope</c> instead, and for
        /// what describes the person, a battle, a story or a game that ended. Asked every frame.</summary>
        protected virtual bool TracksPlayer
        {
            get { return false; }
        }

        /// <summary>Drop the navigator's kept state (the cursor, every remembered position) when the
        /// slot builds an adapter for a new subject. False only for a screen whose menu object is
        /// replaced while what it describes goes on: the adventure map, whose installer a manual
        /// battle's scene reload replaces for the same game. Asked on every subject change.</summary>
        protected virtual bool ForgetsStateOnNewSubject
        {
            get { return true; }
        }

        /// <summary>The game object this screen reads now, or null: what the screen's
        /// <see cref="ScreenSource{T}"/> - or the first of several - answers with this frame.
        /// Memoised by the source, so this is a comparison and not a search.</summary>
        protected abstract object ResolveMenu();

        /// <summary>The adapter over a menu the source found. Called once per menu instance, never
        /// per frame.</summary>
        protected abstract TAdapter Adapt(object menu);

        /// <summary>The source found the menu and the menu is drawn. A screen with a condition of its
        /// own overrides this and calls back into it.</summary>
        public override bool IsActive()
        {
            SyncLive();
            return Live != null && Live.IsPresent();
        }

        public override void Forget()
        {
            if (_slot != null)
            {
                _slot.Clear();
            }

            SayNameWhileFocused();
        }

        /// <summary>Point the slot at what the source finds now. A vanished menu clears the slot, a
        /// new instance, subject, player, opening or language replaces the adapter, the same key costs a
        /// comparison.</summary>
        protected void SyncLive()
        {
            if (_slot == null)
            {
                _slot = new SubjectSlot<TAdapter>(
                    TracksPresence,
                    TracksLanguage,
                    exception => SocAccessMod.Instance?.LogWarning(Key + ": disposing the previous adapter threw: " + exception.Message));
            }

            object menu = ResolveMenu();
            object subject = menu != null ? SubjectToken(menu) : null;
            // The language is passed whether or not the slot keys on it: a source that answers with an
            // adapter it rebuilt for the language hands this slot a new object, and the language moving
            // on that same call is what says it is not a new subject.
            object player = TracksPlayer ? SocAccessMod.Instance?.Context.Player : null;
            if (_slot.Sync(menu, subject, player, GameLanguage.Current, Adapt) == SlotChange.SubjectChanged)
            {
                StartOver();
            }
        }

        /// <summary>
        /// The screen describes something new (another subject, opening or menu object): start it as a
        /// fresh opening starts (adapter-lifetime-plan.md, Phase 4). A PAGE THAT TURNS IN PLACE says its
        /// new name itself, because the screen never left and the manager announces only on arrival
        /// (one popup replacing another, a menu shown again over itself); and the navigator drops what
        /// it kept for this screen - the cursor and every remembered position - so the next
        /// <c>EnsureFocus</c> lands where a fresh opening lands. Node keys say nothing about the subject
        /// (a page row's index, a pooled button), so a kept cursor would sit on the new subject's row
        /// of the same number. A language change does neither: the page is the same, the cursor stays,
        /// and the focused node's live text re-speaks through the navigator's own watch.
        /// </summary>
        protected void StartOver()
        {
            UI.GraphNavigator navigator = Navigator;
            if (navigator == null)
            {
                return;
            }

            // Only while the page is still drawn: a menu whose token moves as it CLOSES is leaving, and
            // one not yet drawn is announced by the manager when it arrives.
            if (ReferenceEquals(navigator.Screen, this) && Live != null && Live.IsPresent())
            {
                SayNameIfChanged();
            }

            if (ForgetsStateOnNewSubject)
            {
                navigator.ForgetState(this);
            }
        }

        private void SayNameWhileFocused()
        {
            UI.GraphNavigator navigator = Navigator;
            if (navigator != null && ReferenceEquals(navigator.Screen, this))
            {
                SayNameIfChanged();
            }
        }
    }
}
