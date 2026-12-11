using System;
using System.Collections.Generic;

namespace SongsOfConquestAccess.Scopes
{
    /// <summary>
    /// The stores <see cref="SocAccessMod"/> owns: one <see cref="PlayerScope{T}"/> and one
    /// <see cref="BattleScope{T}"/> per entry type, built on first ask with <c>new T()</c>. The type is
    /// the store's name, so each user declares a type of its own rather than sharing a
    /// <c>List&lt;string&gt;</c> with another.
    ///
    /// Told every new context, so a store nobody has asked since the game or battle changed is
    /// emptied then rather than on its next read; <c>SocAccessMod.Stop</c> resets them all.
    /// </summary>
    public sealed class ContextScopes
    {
        // The stores themselves, by entry type. What each holds is keyed on the context and dropped by
        // it; the map from type to store is the mod's own wiring.
        [ModOwned("the stores by entry type; what each store holds is keyed on the context and dropped by Observe")]
        private readonly Dictionary<Type, IContextScope> _scopes = new Dictionary<Type, IContextScope>();

        public PlayerScope<T> Player<T>() where T : class, new()
        {
            return Get(() => new PlayerScope<T>(() => new T()));
        }

        public BattleScope<T> Battle<T>() where T : class, new()
        {
            return Get(() => new BattleScope<T>(() => new T()));
        }

        public void Observe(GameContext context)
        {
            foreach (IContextScope scope in _scopes.Values)
            {
                scope.Observe(context);
            }
        }

        public void Reset()
        {
            foreach (IContextScope scope in _scopes.Values)
            {
                scope.Reset();
            }

            _scopes.Clear();
        }

        private TScope Get<TScope>(Func<TScope> create) where TScope : class, IContextScope
        {
            IContextScope scope;
            if (!_scopes.TryGetValue(typeof(TScope), out scope))
            {
                scope = create();
                _scopes[typeof(TScope)] = scope;
            }

            return (TScope)scope;
        }

        /// <summary>Dispose an entry a store let go of. A throwing <c>Dispose</c> is reported and does
        /// not stop the rest being dropped.</summary>
        public static void DisposeEntry(object entry)
        {
            IDisposable disposable = entry as IDisposable;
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
                SocAccessMod.Instance?.LogWarning("A scoped entry's Dispose threw: " + exception.Message);
            }
        }
    }
}
