using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// The context read once per frame (<see cref="GameContext"/>): compared by value, the same
    /// instance while nothing moves, and a player key that stays one object while the game and team
    /// stay.
    /// </summary>
    [TestClass]
    public class GameContextTests
    {
        private readonly object _game = new object();
        private readonly object _battle = new object();

        [TestMethod]
        public void NothingMovedAnswersTheSameContext()
        {
            GameContext context = GameContext.None.With(_game, 0, null, 5);
            Assert.AreSame(context, context.With(_game, 0, null, 5));
            Assert.AreEqual(GameContext.NoTeam, context.BattleSide, "no battle, no side");
        }

        [TestMethod]
        public void ContextsAreComparedByValue()
        {
            GameContext first = GameContext.None.With(_game, 1, _battle, 1);
            GameContext second = GameContext.None.With(_game, 1, _battle, 1);
            Assert.AreNotSame(first, second);
            Assert.AreEqual(first, second);
            Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
            Assert.AreNotEqual(first, first.With(_game, 2, _battle, 1));
            Assert.AreNotEqual(first, first.With(new object(), 1, _battle, 1));
        }

        [TestMethod]
        public void ThePlayerKeyOutlivesABattleAndMovesWithTheTeam()
        {
            GameContext map = GameContext.None.With(_game, 0, null, GameContext.NoTeam);
            GameContext battle = map.With(_game, 0, _battle, 0);
            Assert.AreNotSame(map, battle);
            Assert.AreSame(map.Player, battle.Player);

            GameContext handedOver = battle.With(_game, 1, null, GameContext.NoTeam);
            Assert.AreNotEqual(map.Player, handedOver.Player);
            Assert.AreEqual(new PlayerKey(_game, 1), handedOver.Player);
        }

        [TestMethod]
        public void AnotherTurnIsAnotherTurnOfTheSamePlayer()
        {
            GameContext turn = GameContext.None.With(_game, 0, 40, null, GameContext.NoTeam);
            GameContext next = turn.With(_game, 0, 41, null, GameContext.NoTeam);
            Assert.AreNotEqual(turn, next);
            Assert.AreSame(turn.Player, next.Player, "the player is the same across their turns");
            Assert.IsFalse(turn.IsSameTurn(next));
            Assert.IsTrue(turn.IsSameTurn(turn.With(_game, 0, 40, _battle, 0)), "a battle is fought inside the turn");
            Assert.IsFalse(turn.IsSameTurn(turn.With(_game, 1, 40, null, GameContext.NoTeam)), "a hand-over");
        }

        [TestMethod]
        public void ABattleWithoutALocalSideIsStillABattle()
        {
            GameContext spectated = GameContext.None.With(_game, 0, _battle, GameContext.NoTeam);
            Assert.AreSame(_battle, spectated.Battle);
            Assert.IsFalse(spectated.HasLocalSide);
            Assert.IsTrue(spectated.With(_game, 0, _battle, 1).HasLocalSide);
        }

        [TestMethod]
        public void NoGameHasNoTeamAndNoPlayer()
        {
            GameContext none = GameContext.None.With(null, 3, null, 3);
            Assert.AreEqual(GameContext.NoTeam, none.Team);
            Assert.IsNull(none.Player);
            Assert.AreSame(GameContext.None, none);
        }
    }
}
