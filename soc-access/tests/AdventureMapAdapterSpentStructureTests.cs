using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquest.Client.MapEntities;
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

            Assert.AreEqual(
                spent,
                AdventureMapAdapter.IsSpentStructure(relationship, AdventureMapAdapter.ShowsPillaged(building, true, null)));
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

            Assert.AreEqual(
                spent,
                AdventureMapAdapter.IsSpentStructure("neutral", AdventureMapAdapter.ShowsPillaged(dwelling, true, null)));
        }

        [TestMethod]
        [DataRow(true, ReplacementArtState.Normal, false)]
        [DataRow(false, ReplacementArtState.Pillaged, true)]
        public void OutOfSightAStructureIsAsItWasLastSeen(bool pillagedSince, ReplacementArtState drawn, bool shown)
        {
            IMapEntity dwelling = new GameFake<IMapEntity>()
                .WithComponent(new GameFake<ITroopDwellingComponent>().With("get_IsPillaged", pillagedSince).Object)
                .Object;

            Assert.AreEqual(shown, AdventureMapAdapter.ShowsPillaged(dwelling, false, entity => drawn));
        }
    }
}
