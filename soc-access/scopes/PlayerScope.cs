using System;
using System.Collections.Generic;

namespace SongsOfConquestAccess.Scopes
{
    /// <summary>A store <see cref="ContextScopes"/> owns: told every new context, emptied by
    /// <c>SocAccessMod.Stop</c>.</summary>
    public interface IContextScope
    {
        /// <summary>The context moved: drop whatever it no longer describes.</summary>
        void Observe(GameContext context);

        /// <summary>Drop everything, disposing what is disposable.</summary>
        void Reset();
    }

    /// <summary>
    /// ONE <typeparamref name="T"/> PER GAME AND TEAM (adapter-lifetime-plan.md, Phase 7): what a
    /// player keeps across a hot-seat hand-over and gets back on their next turn - the revealed list,
    /// the beacons, the cursor. Memory only; a hot reload starts it empty.
    ///
    /// Entries for a game are dropped, the disposable ones disposed, when the context names ANOTHER
    /// game. No game at all (the main menu, a loading screen, the frames between two scenes) drops
    /// nothing, so a manual battle, whose scene change leaves the game unreadable for a frame, keeps
    /// every player's entry. The game is held weakly: a finished game is not kept alive by its
    /// players' state.
    /// </summary>
    public sealed class PlayerScope<T> : IContextScope where T : class
    {
        private readonly Func<T> _create;
        private readonly Dictionary<int, T> _byTeam = new Dictionary<int, T>();
        private readonly WeakReference _game = new WeakReference(null);

        public PlayerScope(Func<T> create)
        {
            _create = create;
        }

        /// <summary>How many players have an entry, for tests and probes.</summary>
        public int Count
        {
            get { return _byTeam.Count; }
        }

        /// <summary>The entry of the team in control of the context's game, built on first ask; null
        /// when no game is readable or no team is in control.</summary>
        public T For(GameContext context)
        {
            if (context == null || context.Game == null || context.Team == GameContext.NoTeam)
            {
                return null;
            }

            Observe(context);
            T entry;
            if (!_byTeam.TryGetValue(context.Team, out entry))
            {
                entry = _create();
                _byTeam[context.Team] = entry;
            }

            return entry;
        }

        public void Observe(GameContext context)
        {
            if (context == null || context.Game == null || ReferenceEquals(context.Game, _game.Target))
            {
                return;
            }

            Drop();
            _game.Target = context.Game;
        }

        public void Reset()
        {
            Drop();
            _game.Target = null;
        }

        private void Drop()
        {
            List<T> entries = new List<T>(_byTeam.Values);
            _byTeam.Clear();
            foreach (T entry in entries)
            {
                ContextScopes.DisposeEntry(entry);
            }
        }
    }
}
