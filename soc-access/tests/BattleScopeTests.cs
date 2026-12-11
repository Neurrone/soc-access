using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// One entry per battle (<see cref="BattleScope{T}"/>), dropped when the battle ends or another
    /// begins; and the stores <see cref="ContextScopes"/> owns, told every context.
    /// </summary>
    [TestClass]
    public class BattleScopeTests
    {
        private sealed class Entry : IDisposable
        {
            public int Disposals;

            public void Dispose()
            {
                Disposals++;
            }
        }

        private readonly object _game = new object();

        private GameContext In(object battle)
        {
            return GameContext.None.With(_game, 0, battle, 0);
        }

        [TestMethod]
        public void OneBattleKeepsOneEntryAcrossSides()
        {
            BattleScope<Entry> scope = new BattleScope<Entry>(() => new Entry());
            object battle = new object();
            Entry first = scope.For(In(battle));
            Assert.AreSame(first, scope.For(GameContext.None.With(_game, 0, battle, 1)));
            Assert.IsNull(scope.For(GameContext.None), "no battle, no entry");
        }

        [TestMethod]
        public void TheEndOfABattleOrAnotherOneDropsItsEntry()
        {
            BattleScope<Entry> scope = new BattleScope<Entry>(() => new Entry());
            Entry first = scope.For(In(new object()));
            Entry second = scope.For(In(new object()));
            Assert.AreNotSame(first, second);
            Assert.AreEqual(1, first.Disposals);

            scope.Observe(GameContext.None.With(_game, 0, null, GameContext.NoTeam));
            Assert.IsFalse(scope.HasEntry);
            Assert.AreEqual(1, second.Disposals);
        }

        [TestMethod]
        public void TheStoresAreToldEveryContextAndResetTogether()
        {
            ContextScopes scopes = new ContextScopes();
            Entry battleEntry = scopes.Battle<Entry>().For(In(new object()));
            Entry playerEntry = scopes.Player<Entry>().For(In(null));
            Assert.AreSame(scopes.Battle<Entry>(), scopes.Battle<Entry>());

            scopes.Observe(GameContext.None.With(new object(), 0, null, GameContext.NoTeam));
            Assert.AreEqual(1, battleEntry.Disposals);
            Assert.AreEqual(1, playerEntry.Disposals, "another game drops the players' entries");

            Entry again = scopes.Player<Entry>().For(In(null));
            scopes.Reset();
            Assert.AreEqual(1, again.Disposals);
        }
    }
}
