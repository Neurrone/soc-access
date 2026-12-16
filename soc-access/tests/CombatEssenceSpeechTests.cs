using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquest;
using SongsOfConquest.Common;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Events.Combat;
using SongsOfConquestAccess.Localization;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class CombatEssenceSpeechTests
    {
        [TestMethod]
        public void JoinListWithCommasUsesCommaForTwoItems()
        {
            string text = ModText.JoinListWithCommas(new[] { "order", "arcana" });

            Assert.AreEqual("order, arcana", text);
        }

        [TestMethod]
        public void JoinListWithCommasUsesCommaForThreeItems()
        {
            string text = ModText.JoinListWithCommas(new[] { "order", "arcana", "chaos" });

            Assert.AreEqual("order, arcana, chaos", text);
        }

        [TestMethod]
        public void TheHudSideIsTheTeamsWhetherOrNotAWielderLeadsIt()
        {
            Assert.AreEqual(CombatHudSide.Attacker, CombatAdapter.HudSideOf(1, 1, 8));
            Assert.AreEqual(CombatHudSide.Defender, CombatAdapter.HudSideOf(8, 1, 8));
            Assert.IsNull(CombatAdapter.HudSideOf(2, 1, 8));
            Assert.IsNull(CombatAdapter.HudSideOf(-1, -1, 8));
        }

        [TestMethod]
        public void OnlyAnArmyWithAWielderGainsEssence()
        {
            Assert.IsTrue(CombatAdapter.GainsEssence(1, new CommanderReference("Wielder")));
            Assert.IsFalse(CombatAdapter.GainsEssence(0, new CommanderReference("Wielder")));
            Assert.IsFalse(CombatAdapter.GainsEssence(1, new CommanderReference(NeutralCommanderTypes.MrFake)));
        }

        [TestMethod]
        public void EssenceGeneratedEventUsesSingleEssenceNoun()
        {
            EssenceGeneratedEvent essence = new EssenceGeneratedEvent(null, 1, 0, 0, 1, 0);

            Assert.AreEqual("+1 order, +1 arcana essence", essence.GetSpeechText());
        }

        [TestMethod]
        public void WielderEssenceGeneratedEventPrefixesWielderName()
        {
            WielderEssenceGeneratedEvent essence = new WielderEssenceGeneratedEvent(
                new CommanderRef(1, 1, 1, "Cecilia"),
                1,
                0,
                0,
                1,
                0);

            Assert.AreEqual("Cecilia: +1 order, +1 arcana essence", essence.GetSpeechText());
        }
    }
}
