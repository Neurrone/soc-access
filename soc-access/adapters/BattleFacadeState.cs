using System;
using SongsOfConquest.Client.Battle;
using SongsOfConquest.Common.Ai;
using SongsOfConquest.Common.Battle;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Common.Gamestate;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// The few facts about a battle that both the board and the HUD ask the same facade for.
    /// Each answers a fallback rather than throwing, because a caller reads them while the
    /// battle is starting or already over.
    /// </summary>
    public static class BattleFacadeState
    {
        /// <summary>The team the local player is playing right now; -1 when there is none.
        /// Where both sides are local (hot-seat), it is the side whose turn the game's queue has
        /// reached: at a turn's end the game moves its queue to the incoming troop
        /// (<c>UpdateBattleQueueCommand</c>) and raises the new round with its effects
        /// (<c>NewBattleRoundCommand</c>) BEFORE it makes that troop the current one
        /// (<c>EndBattleTurnCommand</c>), and what it raises in between belongs to the incoming turn.
        /// With one local side the answer is that side whatever the queue says; with none, a spectated
        /// battle, it is the watched ally's side (<see cref="SpectatedTeamId"/>).</summary>
        public static int LocalTeamId(IClientBattleFacade facade)
        {
            try
            {
                if (facade == null || facade.Teams == null)
                {
                    return -1;
                }

                int queuedTeamId = QueuedTeamId(facade);
                if (queuedTeamId >= 0 && facade.Teams.GetIsLocal(queuedTeamId))
                {
                    return queuedTeamId;
                }

                int localTeamId = facade.Teams.LocalTeamIdInControl;
                if (localTeamId >= 0)
                {
                    return localTeamId;
                }

                int spectatedTeamId = SpectatedTeamId(facade);
                if (spectatedTeamId >= 0)
                {
                    return spectatedTeamId;
                }

                return facade.Teams.Current != null ? facade.Teams.Current.Id : -1;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("BattleFacadeState.LocalTeamId", exception);
                return -1;
            }
        }

        /// <summary>In a battle the local player is spectating, the side of the ally being watched: the
        /// game lets a player spectate only a partner's battle (<c>IWantToSpectateBattleCommand</c>,
        /// failure 8), so the spectator hears the battle as that ally does, and as the map already calls
        /// the ally's wielders friendly. -1 when the local player is not spectating, or neither side is
        /// in partnership with the local adventure team.</summary>
        private static int SpectatedTeamId(IClientBattleFacade facade)
        {
            if (!IsLocalSpectator(facade))
            {
                return -1;
            }

            SocAccessMod mod = SocAccessMod.Instance;
            IClientAdventureFacade game = mod != null ? mod.Context.Game as IClientAdventureFacade : null;
            if (game == null || game.Teams == null)
            {
                return -1;
            }

            int localTeamId = game.Teams.LocalTeamInControlId;
            ITeamState attacker = facade.Teams.AttackingTeam;
            ITeamState defender = facade.Teams.DefendingTeam;
            if (attacker != null && game.Teams.IsInPartnership(attacker.Id, localTeamId))
            {
                return attacker.Id;
            }

            return defender != null && game.Teams.IsInPartnership(defender.Id, localTeamId) ? defender.Id : -1;
        }

        /// <summary>Whether the local player is spectating this battle: its client is among the
        /// battle's spectating clients. The game's own <c>Teams.IsLocalSpectator</c> also answers true
        /// when it has no local player at all, which this does not.</summary>
        public static bool IsLocalSpectator(IClientBattleFacade facade)
        {
            try
            {
                if (facade == null || facade.Teams == null || facade.Teams.LocalClientId < 0 || facade.Teams.SpectatingClients == null)
                {
                    return false;
                }

                foreach (int client in facade.Teams.SpectatingClients)
                {
                    if (client == facade.Teams.LocalClientId)
                    {
                        return true;
                    }
                }

                return false;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("BattleFacadeState.IsLocalSpectator", exception);
                return false;
            }
        }

        /// <summary>The team of the troop at the head of the game's battle queue; -1 when the queue
        /// is empty or its troop is gone.</summary>
        private static int QueuedTeamId(IClientBattleFacade facade)
        {
            if (facade.Queue == null || facade.Queue.Count == 0 || facade.Troops == null)
            {
                return -1;
            }

            IBattleTroopState troop = facade.Troops.Get(facade.Queue[0].Id);
            return troop != null ? troop.TeamId : -1;
        }

        /// <summary>
        /// Whether a local HUMAN is acting now, as the game itself asks it before it lets the player
        /// move, end the turn or draw the path (<c>HumanBattleController</c>, <c>BattleEndTurnHUD</c>,
        /// <c>BattlePathManager</c>): the current side is local AND its AI mode is off. Auto Battle
        /// turns the local side's AI mode to <c>AutoBattle</c>, so from then on the side is the AI's
        /// to play although it stays local.
        /// </summary>
        public static bool IsLocalHumanTurn(IClientBattleFacade facade)
        {
            try
            {
                if (facade == null || facade.Teams == null || !facade.Teams.IsCurrentLocal)
                {
                    return false;
                }

                ITeamState current = facade.Teams.Current;
                return current != null && current.AiMode == AiMode.Off;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("BattleFacadeState.IsLocalHumanTurn", exception);
                return false;
            }
        }

        /// <summary>
        /// Whether the turn that has begun is a human's, on this machine or another, and belongs to the
        /// side given (the new turn's troop's). The game keeps the same AI mode for a side on every
        /// client: off for a human, also one fighting for the hostiles, and <c>AutoBattle</c> or
        /// <c>On</c> for a side the AI plays. A local side is compared with the one the queue has
        /// reached (<see cref="LocalTeamId"/>).
        /// </summary>
        public static bool IsHumanTurnOf(IClientBattleFacade facade, int teamId)
        {
            try
            {
                ITeamState current = facade != null && facade.Teams != null ? facade.Teams.Current : null;
                if (current == null || current.AiMode != AiMode.Off)
                {
                    return false;
                }

                int actingTeamId = facade.Teams.IsCurrentLocal ? LocalTeamId(facade) : current.Id;
                return actingTeamId < 0 || teamId == actingTeamId;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("BattleFacadeState.IsHumanTurnOf", exception);
                return false;
            }
        }

        /// <summary>Whether both sides of the battle are played on this machine: a battle between two
        /// hot-seat players. False in single-player and online, where one side at most is local.</summary>
        public static bool BothSidesLocal(IClientBattleFacade facade)
        {
            try
            {
                ITeamState attacker = facade != null && facade.Teams != null ? facade.Teams.AttackingTeam : null;
                ITeamState defender = facade != null && facade.Teams != null ? facade.Teams.DefendingTeam : null;
                return attacker != null
                    && defender != null
                    && facade.Teams.GetIsLocal(attacker.Id)
                    && facade.Teams.GetIsLocal(defender.Id);
            }
            catch (Exception exception)
            {
                LogOnce.Warn("BattleFacadeState.BothSidesLocal", exception);
                return false;
            }
        }

        /// <summary>The troop whose turn it is; -1 when no troop is acting.</summary>
        public static int CurrentTroopId(IClientBattleFacade facade)
        {
            try
            {
                return facade != null && facade.Troops != null && facade.Troops.Current != null
                    ? facade.Troops.Current.Id
                    : -1;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("BattleFacadeState.CurrentTroopId", exception);
                return -1;
            }
        }

        public static int CurrentRound(IClientBattleFacade facade)
        {
            try
            {
                return facade != null && facade.Queue != null ? facade.Queue.CurrentRound : 0;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("BattleFacadeState.CurrentRound", exception);
                return 0;
            }
        }
    }
}
