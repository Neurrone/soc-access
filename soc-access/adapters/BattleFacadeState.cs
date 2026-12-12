using System;
using SongsOfConquest.Client.Battle;
using SongsOfConquest.Common.Ai;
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
        /// <summary>The team the local player is playing right now; -1 when there is none.</summary>
        public static int LocalTeamId(IClientBattleFacade facade)
        {
            try
            {
                if (facade == null || facade.Teams == null)
                {
                    return -1;
                }

                int localTeamId = facade.Teams.LocalTeamIdInControl;
                if (localTeamId >= 0)
                {
                    return localTeamId;
                }

                return facade.Teams.Current != null ? facade.Teams.Current.Id : -1;
            }
            catch (Exception exception)
            {
                LogOnce.Warn("BattleFacadeState.LocalTeamId", exception);
                return -1;
            }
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
