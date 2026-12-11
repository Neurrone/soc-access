using System;
using Lavapotion.Networking;
using SongsOfConquest.Client.Adventure.View;
using SongsOfConquest.Client.Battle;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquestAccess.Scopes;
using SongsOfConquestAccess.Screens;
using Zenject;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// READS THE <see cref="GameContext"/> FROM THE GAME, once per frame for <see cref="SocAccessMod"/>
    /// (adapter-lifetime-plan.md, Phase 7). The one reading of which game is running, replacing the
    /// map's lookup of the facade in its own scene.
    ///
    /// THE GAME is the client's adventure facade, read from the game's client context
    /// (<c>IGame.client.Context</c>), which <c>GlobalSceneInstaller</c> binds into the adventure scene
    /// and which outlives every scene of one game session: the adventure scene's installer finds the
    /// game through its container, and a battle's installer through its own, so a manual battle, which
    /// unloads the adventure scene, answers with the same facade (verified 2026-12-11), while a new
    /// game, a loaded save, a restart and the next campaign mission each answer with another.
    ///
    /// THE TEAM is the facade's <c>Teams.LocalTeamInControlId</c>, THE TURN its <c>Teams.CurrentTurn</c>, THE BATTLE the battle scene's
    /// installer (one per fight), THE SIDE the battle facade's <c>Teams.LocalTeamIdInControl</c>, -1
    /// when the battle has no local side.
    ///
    /// Each installer's facades are resolved once and kept for as long as the source answers with
    /// that installer, so a frame costs two memoised source answers and three property reads.
    /// </summary>
    [ModOwned("what each installer resolved to, keyed on the installer the source answers with every frame")]
    public sealed class GameContextReader
    {
        private readonly ScreenSource<AdventureViewInstaller> _adventure =
            ScreenSource<AdventureViewInstaller>.FromSceneRoot(LoadedScenes.AdventureScene);

        // What each installer's container answered, resolved once per installer: the source answers
        // with a new installer for every scene load, so these follow the game, never a hook.
        private AdventureViewInstaller _adventureInstaller;
        private IClientAdventureFacade _adventureGame;
        private BattleSceneInstaller _battleInstaller;
        private IClientAdventureFacade _battleGame;
        private IClientBattleFacade _battleFacade;

        /// <summary>The context now: <paramref name="previous"/> itself when nothing moved.</summary>
        public GameContext Read(GameContext previous)
        {
            AdventureViewInstaller adventure = _adventure.Current;
            if (!ReferenceEquals(adventure, _adventureInstaller))
            {
                _adventureInstaller = adventure;
                _adventureGame = adventure != null ? GameOf(Reflect.InstallerContainer(adventure)) : null;
            }

            BattleSceneInstaller battle = BattleSources.Scene.Current;
            if (!ReferenceEquals(battle, _battleInstaller))
            {
                _battleInstaller = battle;
                DiContainer container = battle != null ? Reflect.InstallerContainer(battle) : null;
                _battleGame = GameOf(container);
                _battleFacade = Reflect.Resolve<IClientBattleFacade>(container);
            }

            IClientAdventureFacade game = _adventureGame ?? _battleGame;
            return previous.With(game, TeamOf(game), TurnOf(game), battle, SideOf(battle != null ? _battleFacade : null));
        }

        /// <summary>The adventure facade of the game a scene was loaded for, or null.</summary>
        private static IClientAdventureFacade GameOf(DiContainer container)
        {
            IGame game = Reflect.Resolve<IGame>(container);
            if (game == null || game.client == null || game.client.Context == null)
            {
                return null;
            }

            try
            {
                return game.client.Context.GetInstance<IClientAdventureFacade>();
            }
            catch (Exception exception)
            {
                // A battle with no adventure behind it has no adventure facade to give.
                LogOnce.Warn("GameContextReader: the adventure facade of the game", exception);
                return null;
            }
        }

        private static int TeamOf(IClientAdventureFacade game)
        {
            try
            {
                return game != null && game.Teams != null ? game.Teams.LocalTeamInControlId : GameContext.NoTeam;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("GameContextReader: the team in control", exception);
                return GameContext.NoTeam;
            }
        }

        private static int TurnOf(IClientAdventureFacade game)
        {
            try
            {
                return game != null && game.Teams != null ? game.Teams.CurrentTurn : GameContext.NoTurn;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("GameContextReader: the turn", exception);
                return GameContext.NoTurn;
            }
        }

        private static int SideOf(IClientBattleFacade battle)
        {
            try
            {
                return battle != null && battle.Teams != null ? battle.Teams.LocalTeamIdInControl : GameContext.NoTeam;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("GameContextReader: the local side in the battle", exception);
                return GameContext.NoTeam;
            }
        }
    }
}
