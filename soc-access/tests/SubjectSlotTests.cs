using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Screens;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// The adapter slot's key (<see cref="SubjectSlot{TAdapter}"/>): what keeps an adapter, what
    /// rebuilds it and why, and that every outgoing adapter is disposed exactly once.
    /// </summary>
    [TestClass]
    public class SubjectSlotTests
    {
        private sealed class Fake : IPresent, IDisposable
        {
            public bool Present = true;
            public int Disposals;
            public bool ThrowOnDispose;

            public bool IsPresent()
            {
                return Present;
            }

            public void Dispose()
            {
                Disposals++;
                if (ThrowOnDispose)
                {
                    throw new InvalidOperationException("dispose");
                }
            }
        }

        private readonly List<Fake> _built = new List<Fake>();
        private readonly object _menu = new object();
        private readonly object _english = new object();

        private Fake Build(object menu)
        {
            Fake fake = new Fake();
            _built.Add(fake);
            return fake;
        }

        private static SubjectSlot<Fake> Slot(bool presence = true, bool language = true, Action<Exception> failed = null)
        {
            return new SubjectSlot<Fake>(presence, language, failed);
        }

        [TestMethod]
        public void TheSameKeyKeepsTheAdapter()
        {
            SubjectSlot<Fake> slot = Slot();
            Assert.AreEqual(SlotChange.SubjectChanged, slot.Sync(_menu, 1, _english, Build));
            Assert.AreEqual(SlotChange.None, slot.Sync(_menu, 1, _english, Build));
            Assert.AreEqual(1, _built.Count);
            Assert.AreSame(_built[0], slot.Adapter);
        }

        [TestMethod]
        public void AnotherMenuOrSubjectRebuildsAndDisposesTheOldAdapterOnce()
        {
            SubjectSlot<Fake> slot = Slot();
            slot.Sync(_menu, "town A", _english, Build);
            Assert.AreEqual(SlotChange.SubjectChanged, slot.Sync(_menu, "town B", _english, Build));
            Assert.AreEqual(SlotChange.SubjectChanged, slot.Sync(new object(), "town B", _english, Build));
            Assert.AreEqual(3, _built.Count);
            Assert.AreEqual(1, _built[0].Disposals);
            Assert.AreEqual(1, _built[1].Disposals);
            Assert.AreEqual(0, _built[2].Disposals);
        }

        [TestMethod]
        public void AnotherContextRebuildsAsASubjectChangeAndAnEqualOneKeeps()
        {
            SubjectSlot<Fake> slot = Slot();
            object game = new object();
            slot.Sync(_menu, null, new Scopes.PlayerKey(game, 0), _english, Build);
            Assert.AreEqual(SlotChange.None, slot.Sync(_menu, null, new Scopes.PlayerKey(game, 0), _english, Build));
            Assert.AreEqual(SlotChange.SubjectChanged, slot.Sync(_menu, null, new Scopes.PlayerKey(game, 1), _english, Build));
            Assert.AreEqual(2, _built.Count);
            Assert.AreEqual(1, _built[0].Disposals);
        }

        [TestMethod]
        public void AnotherLanguageRebuildsAsALanguageChange()
        {
            SubjectSlot<Fake> slot = Slot();
            slot.Sync(_menu, null, _english, Build);
            Assert.AreEqual(SlotChange.LanguageChanged, slot.Sync(_menu, null, new object(), Build));
            Assert.AreEqual(2, _built.Count);
        }

        /// <summary>A screen whose source answers with an adapter is handed a new object when that
        /// source rebuilds for the language: the language moving on the same call says it is the same
        /// subject, whether or not this slot keys on the language itself.</summary>
        [TestMethod]
        public void AMenuReplacedOnTheCallTheLanguageMovedIsALanguageChange()
        {
            SubjectSlot<Fake> slot = Slot(language: false);
            object german = new object();
            slot.Sync(_menu, null, _english, Build);
            Assert.AreEqual(SlotChange.LanguageChanged, slot.Sync(new object(), null, german, Build));
            Assert.AreEqual(SlotChange.SubjectChanged, slot.Sync(new object(), null, german, Build), "the language did not move this time");
            Assert.AreEqual(SlotChange.SubjectChanged, slot.Sync(new object(), "another", _english, Build), "a new subject is one whatever the language did");
            Assert.AreEqual(4, _built.Count);
        }

        [TestMethod]
        public void TheLanguageIsIgnoredWhenTheSlotDoesNotTrackIt()
        {
            SubjectSlot<Fake> slot = Slot(language: false);
            slot.Sync(_menu, null, _english, Build);
            Assert.AreEqual(SlotChange.None, slot.Sync(_menu, null, new object(), Build));
            Assert.AreEqual(1, _built.Count);
        }

        [TestMethod]
        public void ASpentAdapterIsKeptWhileClosedAndRebuiltWhenTheMenuOpensAgain()
        {
            SubjectSlot<Fake> slot = Slot();
            slot.Sync(_menu, null, _english, Build);
            _built[0].Present = false;
            Assert.AreEqual(SlotChange.None, slot.Sync(_menu, null, _english, Build));
            Assert.AreEqual(SlotChange.None, slot.Sync(_menu, null, new object(), Build));
            Assert.AreEqual(1, _built.Count, "nothing is built while the menu is closed");
            Assert.AreSame(_built[0], slot.Adapter);

            _built[0].Present = true;
            Assert.AreEqual(SlotChange.SubjectChanged, slot.Sync(_menu, null, _english, Build));
            Assert.AreEqual(2, _built.Count);
            Assert.AreEqual(1, _built[0].Disposals);
            Assert.AreEqual(SlotChange.None, slot.Sync(_menu, null, _english, Build));
        }

        [TestMethod]
        public void AnAdapterThatWasNeverPresentIsNotSpent()
        {
            SubjectSlot<Fake> slot = Slot();
            _built.Clear();
            slot.Sync(_menu, null, _english, menu =>
            {
                Fake fake = Build(menu);
                fake.Present = false;
                return fake;
            });
            _built[0].Present = true;
            Assert.AreEqual(SlotChange.None, slot.Sync(_menu, null, _english, Build));
            Assert.AreEqual(1, _built.Count, "a menu that finishes opening keeps the adapter built while it opened");
        }

        [TestMethod]
        public void PresenceIsIgnoredWhenTheSlotDoesNotTrackIt()
        {
            SubjectSlot<Fake> slot = Slot(presence: false);
            slot.Sync(_menu, null, _english, Build);
            _built[0].Present = false;
            slot.Sync(_menu, null, _english, Build);
            _built[0].Present = true;
            Assert.AreEqual(SlotChange.None, slot.Sync(_menu, null, _english, Build));
            Assert.AreEqual(1, _built.Count);
        }

        [TestMethod]
        public void AThrowingDisposeIsReportedAndTheReplacementStillBuilt()
        {
            List<Exception> failures = new List<Exception>();
            SubjectSlot<Fake> slot = Slot(failed: failures.Add);
            slot.Sync(_menu, 1, _english, Build);
            _built[0].ThrowOnDispose = true;
            Assert.AreEqual(SlotChange.SubjectChanged, slot.Sync(_menu, 2, _english, Build));
            Assert.AreEqual(1, failures.Count);
            Assert.AreSame(_built[1], slot.Adapter);
        }

        [TestMethod]
        public void AMenuGoingAwayEmptiesTheSlotAndClearDisposes()
        {
            SubjectSlot<Fake> slot = Slot();
            slot.Sync(_menu, null, _english, Build);
            Assert.AreEqual(SlotChange.SubjectChanged, slot.Sync(null, null, _english, Build));
            Assert.IsNull(slot.Adapter);
            Assert.AreEqual(1, _built[0].Disposals);
            Assert.AreEqual(SlotChange.None, slot.Sync(null, null, _english, Build));

            slot.Sync(_menu, null, _english, Build);
            slot.Clear();
            Assert.IsNull(slot.Adapter);
            Assert.AreEqual(1, _built[1].Disposals);
            Assert.AreEqual(SlotChange.SubjectChanged, slot.Sync(_menu, null, _english, Build));
        }

        [TestMethod]
        public void AThrowingConstructorLeavesTheSlotEmptyAndIsNotRetriedEveryFrame()
        {
            SubjectSlot<Fake> slot = Slot();
            int attempts = 0;
            Func<object, Fake> failing = menu =>
            {
                attempts++;
                throw new InvalidOperationException("ctor");
            };
            Assert.ThrowsException<InvalidOperationException>(() => slot.Sync(_menu, null, _english, failing));
            Assert.IsNull(slot.Adapter);
            Assert.AreEqual(SlotChange.None, slot.Sync(_menu, null, _english, failing));
            Assert.AreEqual(1, attempts);
        }
    }
}
