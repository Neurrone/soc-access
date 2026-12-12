using System;
using System.Reflection;
using HarmonyLib;
using Lavapotion.Networking;
using SongsOfConquest.Client.Adventure;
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
    /// THE TEAM is the facade's <c>Teams.LocalTeamInControlId</c> on a local team's turn; on another
    /// team's turn no one's while local human enemies remain, else the local team whose view the game
    /// shows (<see cref="TeamOf(IClientAdventureFacade, IFogManager)"/>); THE TURN its <c>Teams.CurrentTurn</c>, THE BATTLE the battle scene's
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
        private IFogManager _adventureFog;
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
                DiContainer container = adventure != null ? Reflect.InstallerContainer(adventure) : null;
                _adventureGame = GameOf(container);
                _adventureFog = Reflect.Resolve<IFogManager>(container);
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

        /// <summary>The team in control of <paramref name="game"/> as the game treats it now, with the
        /// adventure scene's fog read when the game is the one that scene was loaded for.</summary>
        public int TeamOf(IClientAdventureFacade game)
        {
            return TeamOf(game, game != null && ReferenceEquals(game, _adventureGame) ? _adventureFog : null);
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
        /// team's turn (an AI's, or a remote player's), the game's own rule for whose view it shows
        /// (multiplayer-plan.md A3, 2026-12-12 follow-up):
        /// - NO ONE'S while local human ENEMIES remain (<c>Teams.IsThereLocalHumanEnemies</c>: living
        ///   local humans not in partnership): that is when the game stops following the AI's wielders
        ///   with the camera (<c>CommanderCameraFollower.ShouldCameraFollowCommander</c>), hides every
        ///   local player's HUD but the turn queue and refuses their input. The view it draws is a
        ///   human's who is not the next at the keyboard, so nothing it shows is anyone's to keep.
        /// - else THE LOCAL TEAM WHOSE VIEW THE GAME SHOWS: the fog team, which
        ///   <c>FogManager.HandleNewTurn</c> moves only to a living local team whose turn starts and
        ///   keeps through every other team's turn. In single-player and online with one human that is
        ///   the one local team, as it always was; with allies, the last ally who played; with the other
        ///   humans defeated, the last local player whose turn started, even when that player was
        ///   defeated in this turn - it stays so until the survivor's own turn moves the fog. A manual
        ///   battle reloads the adventure scene and the new fog starts on the FIRST local team
        ///   (<c>FogManager.Initialize</c>); while the adventure scene is unloaded, and wherever the fog
        ///   cannot be read, <c>LocalTeamInControlId</c> answers, which falls back to that same first
        ///   local team.
        /// <c>LocalTeamInControlId</c> alone falls back to the FIRST local team on any non-local turn
        /// (A0.1), which is not the view the game shows. Public so an event handler running inside the
        /// game's dispatch, before the next frame's context is read, can ask whether the context still
        /// says what the game says.
        /// </summary>
        public static int TeamOf(IClientAdventureFacade game, IFogManager fog)
        {
            try
            {
                if (game == null || game.Teams == null)
                {
                    return GameContext.NoTeam;
                }

                if (game.Teams.IsCurrentLocal)
                {
                    return game.Teams.LocalTeamInControlId;
                }

                if (game.Teams.IsThereLocalHumanEnemies())
                {
                    return GameContext.NoTeam;
                }

                int fogTeam = FogTeam(fog);
                return fogTeam >= 0 && game.Teams.GetIsLocal(fogTeam) ? fogTeam : game.Teams.LocalTeamInControlId;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("GameContextReader: the team in control", exception);
                return GameContext.NoTeam;
            }
        }

        // The fog manager's private team: the team whose fog it draws.
        private static readonly FieldInfo FogTeamField = AccessTools.Field(typeof(FogManager), "_currentFogTeam");

        /// <summary>The team whose view the fog draws, or -1 where it cannot be read.</summary>
        private static int FogTeam(IFogManager fog)
        {
            FogManager manager = fog as FogManager;
            if (manager == null || FogTeamField == null)
            {
                return -1;
            }

            return (int)FogTeamField.GetValue(manager);
        }

        /// <summary>
        /// Whether <paramref name="context"/> names a player, and the one the game names now. False
        /// inside the game's own turn dispatch, which runs before the next frame's context is read,
        /// so what the dispatch raises for the incoming player would land on the outgoing player's
        /// state; and false on a turn that is no one's (<see cref="TeamOf(IClientAdventureFacade, IFogManager)"/>). True where no game is
        /// readable, which is not a player's to guard.
        /// </summary>
        public static bool NamesThePlayerNow(GameContext context)
        {
            IClientAdventureFacade game = context != null ? context.Game as IClientAdventureFacade : null;
            if (game == null)
            {
                return true;
            }

            GameContextReader reader = SocAccessMod.Instance != null ? SocAccessMod.Instance.ContextReader : null;
            int team = reader != null ? reader.TeamOf(game) : TeamOf(game, null);
            return context.Team != GameContext.NoTeam && team == context.Team;
        }

        /// <summary>The living teams a local human plays: more than one only in hot-seat.</summary>
        public static int LocalHumanTeamCount(IClientAdventureFacade game)
        {
            IClientTeamFacade teams = game != null ? game.Teams : null;
            ITeamState[] all = teams != null ? teams.All : null;
            int count = 0;
            for (int i = 0; all != null && i < all.Length; i++)
            {
                if (all[i] != null && all[i].IsAlive && teams.GetIsLocalAndHuman(all[i].Id))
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
