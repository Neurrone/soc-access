using System;
using System.Reflection;
using HarmonyLib;
using Lavapotion.Networking;
using SongsOfConquest.Client.Adventure;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Client.Gamestate.Facade;
using SongsOfConquest.Common;
using SongsOfConquestAccess.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// THE MAP'S TURN TIMER (multiplayer-plan.md A4), read from the game's own countdown HUD,
    /// <c>AdventureTurnTimerHUD</c>, a child of the end-turn HUD. The HUD exists only in a game with
    /// more than one human (it destroys itself at <c>Start</c> otherwise) and holds the time in private
    /// <c>_timeLeft</c>, set by the server's sync messages and counted down on the local turn.
    ///
    /// Running while the game's own countdown runs: the turn is a local team's
    /// (<c>Teams.IsCurrentLocal</c>, false on an AI's turn), the timer system is on
    /// (<c>AdventureTurnTimerManager.IsSystemActive</c>: timers enabled, the game started, no team in
    /// a battle) and the player has not ended the turn (<c>IsReadyToEndTurn</c>, what the HUD's own
    /// countdown sounds ask).
    ///
    /// A new turn is counted from the first sync the server sends for it: the HUD's value runs on from
    /// the previous turn until then. The sync is seen through the same network callback the HUD listens
    /// on, attached here and released in <see cref="Dispose"/>.
    /// </summary>
    public sealed class AdventureTurnTimer : ITurnTimer, IDisposable
    {
        private const string SyncMessage = "AdvTurnTimerSync";
        private const string EndTurnMessage = "AdvTurnTimerEndTurn";

        /// <summary>The HUD starts at <c>float.MaxValue</c> and the server sends that for a turn no human
        /// plays; anything this large is no timer.</summary>
        private const float NoTime = 1000000f;

        /// <summary>How recently a sync may have arrived before the turn changed and still be the new
        /// turn's: the server sends it in the same dispatch that starts the turn.</summary>
        private const float SyncBeforeTurnWindow = 0.5f;

        private static readonly FieldInfo TimeLeftField = AccessTools.Field(typeof(AdventureTurnTimerHUD), "_timeLeft");
        private static readonly FieldInfo NetworkClientField = AccessTools.Field(typeof(AdventureTurnTimerHUD), "_networkClient");

        private readonly IClientAdventureFacade _facade;
        private readonly AdventureTurnTimerHUD _hud;
        private readonly TurnCountdown _countdown = new TurnCountdown();
        private INetworkClient _client;
        private Action<NetworkMessage> _handler;
        private int _syncs;
        private float _lastSyncAt = float.MinValue;
        private long _turn = long.MinValue;
        private int _syncsAtTurn;
        private bool _syncedBeforeTurn;

        // The teams the server last ended for running out of time, as its own message names them, and
        // kept only until the turn changes: the sync for the NEXT turn (another player's time) can
        // reach the HUD before this client's facade has moved on, and was read as the local player's
        // time after their turn had already ended (multiplayer-plan.md B7).
        private string[] _forcedEndTeams;

        public AdventureTurnTimer(IClientAdventureFacade facade, AdventureTurnTimerHUD hud)
        {
            _facade = facade;
            _hud = hud;
        }

        public int SecondsLeft()
        {
            try
            {
                if (_hud == null || _facade == null || TimeLeftField == null)
                {
                    return -1;
                }

                Attach();
                if (!_facade.Teams.IsCurrentLocal || !AdventureTurnTimerManager.IsSystemActive(_facade))
                {
                    return -1;
                }

                int team = _facade.Teams.LocalTeamInControlId;
                AdventureTurnTeamData data = _facade.Teams.GetTurnData(team);
                if (data == null || data.IsReadyToEndTurn)
                {
                    return -1;
                }

                long turn = ((long)_facade.Teams.CurrentRound << 32) | ((long)(_facade.Teams.CurrentTurn & 0xFFFF) << 16) | (long)(team & 0xFFFF);
                if (turn != _turn)
                {
                    _turn = turn;
                    _syncsAtTurn = _syncs;
                    _syncedBeforeTurn = Time.unscaledTime - _lastSyncAt <= SyncBeforeTurnWindow;
                    _forcedEndTeams = null;
                }

                if (_forcedEndTeams != null && Array.IndexOf(_forcedEndTeams, team.ToString()) >= 0)
                {
                    return -1;
                }

                if (!_syncedBeforeTurn && _syncs == _syncsAtTurn)
                {
                    return -1;
                }

                float left = (float)TimeLeftField.GetValue(_hud);
                return left >= NoTime ? -1 : TurnTimerWarnings.WholeSeconds(left);
            }
            catch (Exception exception)
            {
                LogOnce.Warn("AdventureTurnTimer: reading the map's turn timer", exception);
                return -1;
            }
        }

        public TurnTimerCue Poll()
        {
            int seconds = SecondsLeft();
            return _countdown.Observe(_turn, seconds);
        }

        /// <summary>Listen for the server's syncs on the client the HUD listens on, once the HUD's
        /// <c>Start</c> has handed it one.</summary>
        private void Attach()
        {
            if (_handler != null || NetworkClientField == null)
            {
                return;
            }

            INetworkClient client = NetworkClientField.GetValue(_hud) as INetworkClient;
            if (client == null)
            {
                return;
            }

            _client = client;
            _handler = HandleMessage;
            _client.onMessageReceived += _handler;
        }

        private void HandleMessage(NetworkMessage message)
        {
            if (message.Identifier == SyncMessage)
            {
                _syncs++;
                _lastSyncAt = Time.unscaledTime;
            }
            else if (message.Identifier == EndTurnMessage)
            {
                _forcedEndTeams = message.DataString.Split(',');
            }
        }

        public void Dispose()
        {
            if (_client != null && _handler != null)
            {
                _client.onMessageReceived -= _handler;
            }

            _client = null;
            _handler = null;
        }
    }
}
