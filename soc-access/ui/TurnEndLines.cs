using System.Collections.Generic;

namespace SongsOfConquestAccess.UI
{
    /// <summary>
    /// The other humans' turn ends on the map, as lines. One instance per game and local team.
    ///
    /// A new round clears every player's mark, so it starts the watch again and says nothing. An end of
    /// turn that moved the game on to a human's turn says nothing either: that turn is named by the
    /// game's own "Your turn" or the mod's "{0}'s turn". One that moved it on to an AI's is said,
    /// because nothing else is.
    /// </summary>
    public sealed class TurnEndLines
    {
        private readonly PlayerFlagWatch _watch = new PlayerFlagWatch();
        private int _round = -1;

        /// <param name="others">Every living human of another copy of the game.</param>
        /// <param name="localPlaying">Whether a living local human has not ended their turn this
        /// round.</param>
        /// <param name="humanTurn">Whether the current turn holds a living human.</param>
        public List<PlayerLine> Of(
            float now,
            int round,
            int turn,
            IReadOnlyList<PlayerFlag> others,
            bool localPlaying,
            bool humanTurn)
        {
            if (round != _round)
            {
                _round = round;
                _watch.Clear();
            }

            IReadOnlyList<PlayerFlagChange> changes = _watch.Observe(now, others, turn);
            if (changes.Count == 0)
            {
                return null;
            }

            bool allEnded = true;
            for (int i = 0; i < others.Count; i++)
            {
                allEnded = allEnded && _watch.Said(others[i].Id);
            }

            bool completed = false;
            List<PlayerLine> lines = new List<PlayerLine>();
            for (int i = 0; i < changes.Count; i++)
            {
                PlayerFlagChange change = changes[i];
                if (change.Value && change.TagBefore != turn && humanTurn)
                {
                    continue;
                }

                if (change.Value && allEnded)
                {
                    completed = true;
                }
                else
                {
                    lines.Add(new PlayerLine(change.Value ? PlayerLineKind.Done : PlayerLineKind.Undone, change.Id));
                }
            }

            if (completed && localPlaying)
            {
                lines.Add(new PlayerLine(PlayerLineKind.AllOthersDone, -1));
            }

            return lines;
        }
    }
}
