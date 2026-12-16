using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquest.Common.Entities;
using SongsOfConquest.Common.Entities.Adventure;
using SongsOfConquestAccess.Adapters;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>Which of someone else's structures the scanner stops offering as things to pillage or
    /// recruit from.</summary>
    [TestClass]
    public sealed class AdventureMapAdapterSpentStructureTests
    {
        [TestMethod]
        [DataRow(BuildingState.Normal, "enemy", false)]
        [DataRow(BuildingState.Pillaged, "enemy", true)]
        [DataRow(BuildingState.Pillaged, "friendly", false)]
        public void BuildingIsSpentWhilePillaged(BuildingState state, string relationship, bool spent)
        {
            IMapEntity building = new GameFake<IMapEntity>()
                .WithComponent(new GameFake<IIsBuildingComponent>().With("get_State", state).Object)
                .Object;

            Assert.AreEqual(spent, AdventureMapAdapter.IsSpentStructure(building, relationship));
        }

        [TestMethod]
        [DataRow(false, false)]
        [DataRow(true, true)]
        public void NeutralDwellingIsSpentWhilePillaged(bool pillaged, bool spent)
        {
            // A tavern: the game counts every wielder as its friend, who may repair it.
            IMapEntity dwelling = new GameFake<IMapEntity>()
                .WithComponent(new GameFake<ITroopDwellingComponent>()
                    .With("get_IsPillaged", pillaged)
                    .With("IsCommanderFriendly", true)
                    .Object)
                .Object;

            Assert.AreEqual(spent, AdventureMapAdapter.IsSpentStructure(dwelling, "neutral"));
        }
    }
}
