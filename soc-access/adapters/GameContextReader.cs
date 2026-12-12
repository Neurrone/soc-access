using System;
using Lavapotion.Networking;
using SongsOfConquest.Client.Adventure.View;
using SongsOfConquest.Client.Battle;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Client.Gamestate.Facade;
using SongsOfConquest.Common.Gamestate;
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
    /// THE TEAM is the facade's <c>Teams.LocalTeamInControlId</c>, except on a non-local turn in a
    /// game with more than one local human, which is no one's (<see cref="TeamOf"/>); THE TURN its <c>Teams.CurrentTurn</c>, THE BATTLE the battle scene's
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

        /// <summary>
        /// THE TEAM IN CONTROL AS THE GAME ITSELF TREATS IT: the local team whose turn it is; on another
        /// team's turn, the one local team when there is only one (single-player, online with one
        /// human: the player whose map it stays, as it always was), and no one in a game with more
        /// than one local human (hot-seat), defeated ones counted: the fog the game draws through an
        /// AI's turn is the last local player's even when that player was defeated in it, so a
        /// hot-seat game whose other humans are out is still no one's on an AI's turn (seen
        /// 2026-12-12: the second player's town taken during the AI's turn, and the first player, the
        /// only one left, was told everything the AI's turn showed through the defeated player's fog).
        /// There the game hands control to none of them: it
        /// hides every local player's HUD but the turn queue (<c>AdventureHUDStateHandler</c>), its
        /// input refuses them, and the fog it draws is the last local player's, kept from their turn
        /// (<c>FogManager.HandleNewTurn</c> moves it only to a local team), while
        /// <c>LocalTeamInControlId</c> falls back to the FIRST local team whoever played last
        /// (multiplayer-plan.md A0.1, A3). Naming either human would keep what the AI's turn shows
        /// as theirs and speak it to the person at the keyboard. Public so an event handler running
        /// inside the game's dispatch, before the next frame's context is read, can ask whether the
        /// context still says what the game says.
        /// </summary>
        public static int TeamOf(IClientAdventureFacade game)
        {
            try
            {
                if (game == null || game.Teams == null)
                {
                    return GameContext.NoTeam;
                }

                if (!game.Teams.IsCurrentLocal && LocalHumanTeamCount(game, livingOnly: false) > 1)
                {
                    return GameContext.NoTeam;
                }

                return game.Teams.LocalTeamInControlId;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("GameContextReader: the team in control", exception);
                return GameContext.NoTeam;
            }
        }

        /// <summary>
        /// Whether <paramref name="context"/> names a player, and the one the game names now. False
        /// inside the game's own turn dispatch, which runs before the next frame's context is read,
        /// so what the dispatch raises for the incoming player would land on the outgoing player's
        /// state; and false on a turn that is no one's (<see cref="TeamOf"/>). True where no game is
        /// readable, which is not a player's to guard.
        /// </summary>
        public static bool NamesThePlayerNow(GameContext context)
        {
            IClientAdventureFacade game = context != null ? context.Game as IClientAdventureFacade : null;
            if (game == null)
            {
                return true;
            }

            return context.Team != GameContext.NoTeam && TeamOf(game) == context.Team;
        }

        /// <summary>The living teams a local human plays: more than one only in hot-seat.</summary>
        public static int LocalHumanTeamCount(IClientAdventureFacade game)
        {
            return LocalHumanTeamCount(game, livingOnly: true);
        }

        /// <summary>The teams a local human plays, with or without the defeated.</summary>
        public static int LocalHumanTeamCount(IClientAdventureFacade game, bool livingOnly)
        {
            IClientTeamFacade teams = game != null ? game.Teams : null;
            ITeamState[] all = teams != null ? teams.All : null;
            int count = 0;
            for (int i = 0; all != null && i < all.Length; i++)
            {
                if (all[i] != null && (all[i].IsAlive || !livingOnly) && teams.GetIsLocalAndHuman(all[i].Id))
                {
                    count++;
                }
            }

            return count;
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
