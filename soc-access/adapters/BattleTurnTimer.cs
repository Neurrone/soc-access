using System;
using System.Reflection;
using HarmonyLib;
using SongsOfConquest.Client.Battle;
using SongsOfConquest.Common;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.Server.Battle;
using SongsOfConquest.Client.UI;
using SongsOfConquestAccess.UI;
using UnityEngine;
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
    ///
    /// The game also draws ANOTHER human's countdown (B7): its <c>BattleTurnTimerHUD</c> shows the
    /// same clock for any human's turn under 45 seconds, with no label saying whose. That time is
    /// read only while the HUD draws it (<see cref="OpponentSecondsLeft"/>) and is never announced.
    /// </summary>
    public sealed class BattleTurnTimer : ITurnTimer
    {
        /// <summary>The manager starts at <c>float.MaxValue</c> before the battle begins.</summary>
        private const float NoTime = 1000000f;

        private readonly IClientBattleFacade _facade;
        private readonly IBattleTurnTimerManager _manager;
        private readonly MethodInfo _systemIsActive;
        private readonly TurnCountdown _countdown = new TurnCountdown();
        private readonly Transform _hudContainer;
        private readonly UITextMesh _hudText;

        public BattleTurnTimer(DiContainer container, IClientBattleFacade facade, Component sceneRoot)
        {
            _facade = facade;
            _manager = Reflect.Resolve<IBattleTurnTimerManager>(container);
            _systemIsActive = _manager != null ? AccessTools.Method(_manager.GetType(), "SystemIsActive") : null;
            BattleTurnTimerHUD hud = FindHud(sceneRoot);
            _hudContainer = hud != null ? Reflect.Typed<Transform>(hud, "_container") : null;
            _hudText = hud != null ? Reflect.Typed<UITextMesh>(hud, "_timerText") : null;
        }

        /// <summary>The battle scene's countdown HUD, found once: a walk of the scene's root objects
        /// when the adapter is built.</summary>
        private static BattleTurnTimerHUD FindHud(Component sceneRoot)
        {
            if (sceneRoot == null)
            {
                return null;
            }

            foreach (GameObject root in sceneRoot.gameObject.scene.GetRootGameObjects())
            {
                BattleTurnTimerHUD hud = root.GetComponentInChildren<BattleTurnTimerHUD>(true);
                if (hud != null)
                {
                    return hud;
                }
            }

            return null;
        }

        /// <summary>Whether the game draws its battle countdown now: its container shown and its
        /// text on (the text goes off at once when a new turn hides the container, which then
        /// shrinks for a fifth of a second).</summary>
        private bool IsCountdownDrawn()
        {
            return _hudContainer != null && _hudText != null
                && _hudContainer.gameObject.activeInHierarchy
                && _hudText.gameObject.activeInHierarchy;
        }

        /// <summary>The whole seconds left on another side's turn while the game draws that side's
        /// countdown, or -1.</summary>
        public int OpponentSecondsLeft()
        {
            try
            {
                if (_manager == null || _facade == null || !_facade.IsBattleActive)
                {
                    return -1;
                }

                return TurnTimerWarnings.OpponentSeconds(
                    _facade.Teams.IsCurrentLocal, IsCountdownDrawn(), _manager.TimeLeftInSeconds());
            }
            catch (Exception exception)
            {
                LogOnce.Warn("BattleTurnTimer: reading the opponent's battle countdown", exception);
                return -1;
            }
        }

        /// <summary>The time the battle shows the player: their own side's while it runs, otherwise
        /// the other side's while the game draws it; -1 for neither.</summary>
        public int ShownSecondsLeft()
        {
            int own = SecondsLeft();
            return own >= 0 ? own : OpponentSecondsLeft();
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
