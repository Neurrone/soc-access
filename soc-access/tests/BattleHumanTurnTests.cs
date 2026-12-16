using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquest.Client.Battle;
using SongsOfConquest.Common.Ai;
using SongsOfConquest.Common.Battle.Facade;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquestAccess.Adapters;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>Whose turns move the cursor to the acting troop
    /// (<see cref="BattleFacadeState.IsHumanTurnOf"/>).</summary>
    [TestClass]
    public sealed class BattleHumanTurnTests
    {
        private const int Local = 0;
        private const int Other = 8;

        private static IClientBattleFacade Battle(int acting, AiMode mode)
        {
            ITeamState team = new GameFake<ITeamState>().With("get_Id", acting).With("get_AiMode", mode).Object;
            IClientBattleTeamFacade teams = new GameFake<IClientBattleTeamFacade>()
                .With("get_Current", team)
                .With("get_IsCurrentLocal", acting == Local)
                .With("get_LocalTeamIdInControl", Local)
                .Object;
            return new GameFake<IClientBattleFacade>().With("get_Teams", teams).Object;
        }

        [TestMethod]
        public void AHumansTurnCountsOnEitherSide()
        {
            Assert.IsTrue(BattleFacadeState.IsHumanTurnOf(Battle(Local, AiMode.Off), Local));
            Assert.IsTrue(BattleFacadeState.IsHumanTurnOf(Battle(Other, AiMode.Off), Other));
        }

        [TestMethod]
        public void AnAiTurnAndAutoBattleDoNotCount()
        {
            Assert.IsFalse(BattleFacadeState.IsHumanTurnOf(Battle(Other, AiMode.On), Other));
            Assert.IsFalse(BattleFacadeState.IsHumanTurnOf(Battle(Other, AiMode.AutoBattle), Other));
            Assert.IsFalse(BattleFacadeState.IsHumanTurnOf(Battle(Local, AiMode.AutoBattle), Local));
        }

        [TestMethod]
        public void ATroopOfTheSideNotActingDoesNotCount()
        {
            Assert.IsFalse(BattleFacadeState.IsHumanTurnOf(Battle(Local, AiMode.Off), Other));
            Assert.IsFalse(BattleFacadeState.IsHumanTurnOf(Battle(Other, AiMode.Off), Local));
        }
    }
}
