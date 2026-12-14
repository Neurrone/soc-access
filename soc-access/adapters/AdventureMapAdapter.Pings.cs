using System;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.MinimapPinging;
using SongsOfConquestAccess.Events;
using SongsOfConquestAccess.UI;
using UnityEngine;
using Zenject;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// The minimap's partner pings (multiplayer-plan.md B3). The game binds
    /// <see cref="IMinimapPingManager"/> in the adventure scene only for an online game; its
    /// <c>Ping(x, y)</c> is what the minimap's right click calls, and it sends the tile to the client of
    /// every human in the sender's partnership, the sender's own included, at most once a quarter
    /// second. A ping received raises <c>OnPingReceived</c> with the sender's team and the tile; the
    /// minimap draws and sounds it only when that team is in partnership with the team in control,
    /// and the same check is made here.
    /// </summary>
    public sealed partial class AdventureMapAdapter
    {
        private IMinimapPingManager _pingManager;
        private bool _pingManagerProbed;
        private Action<MinimapPingUpdate> _pingHandler;
        private IPlatformNameManager _pingNames;

        /// <summary>The tile of the last ping heard while this adventure has been up, or null.</summary>
        public Vector2Int? LastPingTile { get; private set; }

        /// <summary>Whether this game has a ping manager: an online game.</summary>
        public bool CanPing
        {
            get { return PingManager != null; }
        }

        private IMinimapPingManager PingManager
        {
            get
            {
                if (!_pingManagerProbed)
                {
                    _pingManagerProbed = true;
                    _pingManager = Reflect.Resolve<IMinimapPingManager>(_container);
                }

                return _pingManager;
            }
        }

        /// <summary>Ping a tile through the game's own manager, as the minimap's right click does. The
        /// game drops a ping inside its quarter-second limit without a word.</summary>
        public bool Ping(Vector2Int tile)
        {
            IMinimapPingManager manager = PingManager;
            if (manager == null)
            {
                return false;
            }

            manager.Ping(tile.x, tile.y);
            return true;
        }

        private void AttachPings()
        {
            IMinimapPingManager manager = PingManager;
            if (manager == null || _pingHandler != null)
            {
                return;
            }

            _pingHandler = HandlePingReceived;
            manager.OnPingReceived = (Action<MinimapPingUpdate>)Delegate.Combine(manager.OnPingReceived, _pingHandler);
        }

        private void DetachPings()
        {
            if (_pingManager != null && _pingHandler != null)
            {
                _pingManager.OnPingReceived = (Action<MinimapPingUpdate>)Delegate.Remove(_pingManager.OnPingReceived, _pingHandler);
            }

            _pingHandler = null;
        }

        private void HandlePingReceived(MinimapPingUpdate update)
        {
            try
            {
                int localTeam = LocalTeamId;
                if (_facade == null || _facade.Teams == null || !_facade.Teams.IsInPartnership(localTeam, update.team))
                {
                    return;
                }

                Vector2Int tile = new Vector2Int(update.x, update.y);
                LastPingTile = tile;
                bool isOwn = update.team == localTeam;
                string sender = isOwn ? null : PlayerName(update.team);
                AccessibilityEventBus.Publish(new MapPingEvent(sender, isOwn, GetTile(tile)));
            }
            catch (Exception exception)
            {
                LogFailureOnce("reading a received ping", exception);
            }
        }

        private string PlayerName(int teamId)
        {
            if (_pingNames == null && ProjectContext.HasInstance && ProjectContext.Instance.Container != null)
            {
                _pingNames = ProjectContext.Instance.Container.TryResolve<IPlatformNameManager>();
            }

            ITeamState team = _facade.Teams.Get(teamId);
            // The name as the game draws it carries the platform icon as a sprite tag.
            return _pingNames != null && team != null ? SpokenLines.Clean(_pingNames.GetName(team)) : null;
        }
    }
}
