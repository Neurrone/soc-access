using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// One entry per game and team (<see cref="PlayerScope{T}"/>): a hand-over switches entries and
    /// handing back returns the first; another game drops them all, no game drops nothing.
    /// </summary>
    [TestClass]
    public class PlayerScopeTests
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

        private static PlayerScope<Entry> Scope()
        {
            return new PlayerScope<Entry>(() => new Entry());
        }

        private GameContext Team(int team)
        {
            return GameContext.None.With(_game, team, null, GameContext.NoTeam);
        }

        [TestMethod]
        public void EachTeamHasItsOwnEntryAndGetsItBack()
        {
            PlayerScope<Entry> scope = Scope();
            Entry a = scope.For(Team(0));
            Entry b = scope.For(Team(1));
            Assert.AreNotSame(a, b);
            Assert.AreSame(a, scope.For(Team(0)));
            Assert.AreEqual(0, a.Disposals);
        }

        [TestMethod]
        public void AnotherGameDropsAndDisposesEveryEntry()
        {
            PlayerScope<Entry> scope = Scope();
            Entry a = scope.For(Team(0));
            Entry b = scope.For(Team(1));
            scope.Observe(GameContext.None.With(new object(), 0, null, GameContext.NoTeam));
            Assert.AreEqual(0, scope.Count);
            Assert.AreEqual(1, a.Disposals);
            Assert.AreEqual(1, b.Disposals);
        }

        [TestMethod]
        public void NoGameDropsNothingAndHasNoEntry()
        {
            PlayerScope<Entry> scope = Scope();
            Entry a = scope.For(Team(0));
            scope.Observe(GameContext.None);
            Assert.IsNull(scope.For(GameContext.None));
            Assert.AreSame(a, scope.For(Team(0)));
            Assert.AreEqual(0, a.Disposals);
        }

        [TestMethod]
        public void ResetDisposesEverything()
        {
            PlayerScope<Entry> scope = Scope();
            Entry a = scope.For(Team(0));
            scope.Reset();
            Assert.AreEqual(0, scope.Count);
            Assert.AreEqual(1, a.Disposals);
            Assert.AreNotSame(a, scope.For(Team(0)));
        }
    }
}
