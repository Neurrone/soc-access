using System;

namespace SongsOfConquestAccess.Scopes
{
    /// <summary>
    /// ONE <typeparamref name="T"/> PER BATTLE (adapter-lifetime-plan.md, Phase 7): what the mod
    /// keeps about the fight being read - the narrator's turn state, the attack previews' captures.
    /// Memory only. The entry is dropped, and disposed when disposable, as soon as the context names
    /// another battle or none: a battle's scene is unloaded when it ends and never comes back, and a
    /// battle that is not being fought has nothing to keep.
    /// </summary>
    public sealed class BattleScope<T> : IContextScope where T : class
    {
        private readonly Func<T> _create;
        private readonly WeakReference _battle = new WeakReference(null);
        private T _entry;

        public BattleScope(Func<T> create)
        {
            _create = create;
        }

        /// <summary>Whether the current battle has an entry, for tests and probes.</summary>
        public bool HasEntry
        {
            get { return _entry != null; }
        }

        /// <summary>The entry of the context's battle, built on first ask; null outside a battle.</summary>
        public T For(GameContext context)
        {
            if (context == null || context.Battle == null)
            {
                return null;
            }

            Observe(context);
            if (_entry == null)
            {
                _entry = _create();
            }

            return _entry;
        }

        public void Observe(GameContext context)
        {
            object battle = context != null ? context.Battle : null;
            if (ReferenceEquals(battle, _battle.Target) && (battle != null || _entry == null))
            {
                return;
            }

            Reset();
            _battle.Target = battle;
        }

        public void Reset()
        {
            T entry = _entry;
            _entry = null;
            _battle.Target = null;
            ContextScopes.DisposeEntry(entry);
        }
    }
}
