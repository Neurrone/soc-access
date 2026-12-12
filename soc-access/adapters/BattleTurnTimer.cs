using System;
using System.Reflection;
using HarmonyLib;
using SongsOfConquest.Client.Battle;
using SongsOfConquest.Common;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.Server.Battle;
using SongsOfConquestAccess.UI;
using Zenject;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// THE BATTLE'S TURN TIMER (multiplayer-plan.md A4), read from the battle container's
    /// <c>IBattleTurnTimerManager</c>: <c>TimeLeftInSeconds</c>, reset on every troop's turn, and its
    /// private <c>SystemIsActive</c> (an adventure battle with turn timers on, or an online
    /// battleground). Running on a local human side's turn (<c>Teams.IsCurrentLocal</c> and a human
    /// team, what the battle's own countdown HUD asks); every troop's turn is a new countdown
    /// (<c>Queue.CurrentTurn</c>).
    /// </summary>
    public sealed class BattleTurnTimer : ITurnTimer
    {
        /// <summary>The manager starts at <c>float.MaxValue</c> before the battle begins.</summary>
        private const float NoTime = 1000000f;

        private readonly IClientBattleFacade _facade;
        private readonly IBattleTurnTimerManager _manager;
        private readonly MethodInfo _systemIsActive;
        private readonly TurnCountdown _countdown = new TurnCountdown();

        public BattleTurnTimer(DiContainer container, IClientBattleFacade facade)
        {
            _facade = facade;
            _manager = Reflect.Resolve<IBattleTurnTimerManager>(container);
            _systemIsActive = _manager != null ? AccessTools.Method(_manager.GetType(), "SystemIsActive") : null;
        }

        public int SecondsLeft()
        {
            try
            {
                if (_manager == null || _facade == null || _systemIsActive == null
                    || !(bool)_systemIsActive.Invoke(_manager, null)
                    || !_facade.IsBattleActive
                    || !_facade.Teams.IsCurrentLocal)
                {
                    return -1;
                }

                ITeamState current = _facade.Teams.Current;
                if (current == null || !current.IsHumanPlayer())
                {
                    return -1;
                }

                float left = _manager.TimeLeftInSeconds();
                return left >= NoTime ? -1 : TurnTimerWarnings.WholeSeconds(left);
            }
            catch (Exception exception)
            {
                LogOnce.Warn("BattleTurnTimer: reading the battle's turn timer", exception);
                return -1;
            }
        }

        public TurnTimerCue Poll()
        {
            int seconds = SecondsLeft();
            return _countdown.Observe(seconds >= 0 ? _facade.Queue.CurrentTurn : 0, seconds);
        }
    }
}
