using System.Collections.Generic;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Client.Gamestate.Facade;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common;
using SongsOfConquest.Common.Ai;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquestAccess.UI;
using Zenject;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// Which humans at other copies of the game have ended their turn this round, read from the round
    /// data the turn order's icons are drawn from (<c>TeamQueueEntryBehaviour.GetCurrentTeamQueueState</c>).
    /// One per game and local team (a <c>PlayerScope</c> entry), so what has been said survives a manual
    /// battle, which replaces the map and its adapter. In single-player and hot-seat every human is local
    /// and <see cref="Others"/> is empty.
    /// </summary>
    public sealed class OtherPlayersTurns
    {
        private readonly List<PlayerFlag> _others = new List<PlayerFlag>();
        private IPlatformNameManager _names;

        /// <summary>What has been said of them.</summary>
        public TurnEndLines Lines { get; } = new TurnEndLines();

        /// <summary>Every living human of another copy, by team id: whether they have ended their turn.
        /// A disconnected one counts until the host kills the team or gives it to the AI, as the game
        /// waits for them.</summary>
        public IReadOnlyList<PlayerFlag> Others
        {
            get { return _others; }
        }

        public int Round { get; private set; }

        public int Turn { get; private set; }

        /// <summary>Whether a living local human has not ended their turn this round.</summary>
        public bool IsLocalPlaying { get; private set; }

        /// <summary>Whether the current turn holds a living human.</summary>
        public bool IsHumanTurn { get; private set; }

        /// <summary>Read the game now. False where it has no round to read.</summary>
        public bool Read(IClientAdventureFacade game)
        {
            _others.Clear();
            IsLocalPlaying = false;
            IsHumanTurn = false;
            IClientTeamFacade teams = game != null ? game.Teams : null;
            if (teams == null || teams.GetRoundData() == null || teams.GetCurrentTurn() == null)
            {
                return false;
            }

            Round = teams.CurrentRound;
            Turn = teams.CurrentTurn;
            ITeamState[] all = teams.All;
            for (int i = 0; i < all.Length; i++)
            {
                ITeamState team = all[i];
                if (team == null || !team.IsAlive || team.AiMode != AiMode.Off || team.GetIsNeutral())
                {
                    continue;
                }

                AdventureTurnTeamData data = teams.GetTurnData(team.Id);
                if (data == null)
                {
                    continue;
                }

                IsHumanTurn = IsHumanTurn || teams.IsInCurrentTurn(team.Id);
                if (teams.GetIsLocal(team.Id))
                {
                    IsLocalPlaying = IsLocalPlaying || !data.IsReadyToEndTurn;
                }
                else
                {
                    _others.Add(new PlayerFlag(team.Id, data.IsReadyToEndTurn));
                }
            }

            return true;
        }

        /// <summary>The name the game draws for a team's player, or null.</summary>
        public string Name(IClientAdventureFacade game, int teamId)
        {
            if (_names == null && ProjectContext.HasInstance && ProjectContext.Instance.Container != null)
            {
                _names = ProjectContext.Instance.Container.TryResolve<IPlatformNameManager>();
            }

            ITeamState team = game.Teams.Get(teamId);
            return _names != null && team != null ? SpokenLines.Clean(_names.GetName(team)) : null;
        }
    }
}
