using System.Collections.Generic;

namespace SongsOfConquestAccess.UI
{
    /// <summary>One player's yes or no as the game has it this frame: ready in the lobby, turn ended on
    /// the map.</summary>
    public struct PlayerFlag
    {
        public PlayerFlag(int id, bool value, int seats = 0)
        {
            Id = id;
            Value = value;
            Seats = seats;
        }

        public int Id;
        public bool Value;

        /// <summary>What the player holds (the lobby's seats, one bit each): when it changes the player
        /// is watched from scratch, as one who has just arrived is.</summary>
        public int Seats;
    }

    /// <summary>A change of a player's flag that is due to be said.</summary>
    public struct PlayerFlagChange
    {
        public int Id;
        public bool Value;

        /// <summary>The tag of the last frame before the change (on the map, the turn counter).</summary>
        public int TagBefore;
    }

    /// <summary>
    /// WHICH PLAYERS' FLAGS HAVE CHANGED SINCE THEY WERE LAST SAID. Fed every frame with the flags the
    /// game has now. A player not seen before, or whose seats changed, is only noted. A change is
    /// answered once it has held for <see cref="SettleSeconds"/>, because the game writes one action as
    /// several commands: a seat keeps the ready mark of the player who left it until the command after
    /// the next player's arrival clears it, and an end of turn is followed by the turn moving on.
    /// </summary>
    public sealed class PlayerFlagWatch
    {
        public const float SettleSeconds = 0.5f;

        private sealed class Entry
        {
            public bool Said;
            public bool Value;
            public int Seats;
            public int Tag;
            public float Since;
            public float QuietUntil;
            public int Observation;
        }

        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly List<PlayerFlagChange> _changes = new List<PlayerFlagChange>();
        private readonly List<int> _gone = new List<int>();
        private int _observation;

        /// <summary>Forget every player: the next frame only notes what it finds.</summary>
        public void Clear()
        {
            _entries.Clear();
        }

        /// <summary>The flag last said or noted for a player, false for one not watched.</summary>
        public bool Said(int id)
        {
            Entry entry;
            return _entries.TryGetValue(id, out entry) && entry.Said;
        }

        /// <summary>The changes due now, in the order the players were given. The list is reused by the
        /// next call.</summary>
        public IReadOnlyList<PlayerFlagChange> Observe(float now, IReadOnlyList<PlayerFlag> players, int tag = 0)
        {
            _changes.Clear();
            _observation++;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerFlag player = players[i];
                Entry entry;
                if (!_entries.TryGetValue(player.Id, out entry) || entry.Seats != player.Seats)
                {
                    entry = new Entry { Seats = player.Seats, QuietUntil = now + SettleSeconds, Value = player.Value };
                    _entries[player.Id] = entry;
                }

                entry.Observation = _observation;
                if (now < entry.QuietUntil || player.Value == entry.Said)
                {
                    entry.Said = player.Value;
                    entry.Value = player.Value;
                    entry.Tag = tag;
                    continue;
                }

                if (player.Value != entry.Value)
                {
                    entry.Value = player.Value;
                    entry.Since = now;
                }

                if (now - entry.Since >= SettleSeconds)
                {
                    entry.Said = player.Value;
                    _changes.Add(new PlayerFlagChange { Id = player.Id, Value = player.Value, TagBefore = entry.Tag });
                    entry.Tag = tag;
                }
            }

            _gone.Clear();
            foreach (KeyValuePair<int, Entry> pair in _entries)
            {
                if (pair.Value.Observation != _observation)
                {
                    _gone.Add(pair.Key);
                }
            }

            for (int i = 0; i < _gone.Count; i++)
            {
                _entries.Remove(_gone[i]);
            }

            return _changes;
        }
    }

    public enum PlayerLineKind
    {
        /// <summary>One player has become ready, or ended their turn.</summary>
        Done,

        /// <summary>One player has taken that back.</summary>
        Undone,

        /// <summary>Everyone but the local player is done.</summary>
        AllOthersDone,

        /// <summary>Everyone, the local player included, is done.</summary>
        AllDone
    }

    public struct PlayerLine
    {
        public PlayerLine(PlayerLineKind kind, int id)
        {
            Kind = kind;
            Id = id;
        }

        public PlayerLineKind Kind;

        /// <summary>The player a line about one player names.</summary>
        public int Id;
    }

    /// <summary>The lobby's readiness, as lines: another player's change, or one line for everyone in
    /// its place when that change (or the local player's own) completes the set.</summary>
    public static class LobbyReadyLines
    {
        /// <param name="players">Every seated human, the local one included.</param>
        public static List<PlayerLine> Of(
            PlayerFlagWatch watch,
            float now,
            IReadOnlyList<PlayerFlag> players,
            int localId)
        {
            List<PlayerLine> lines = null;
            IReadOnlyList<PlayerFlagChange> changes = watch.Observe(now, players);
            if (changes.Count == 0)
            {
                return lines;
            }

            int others = 0;
            bool othersReady = true;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Id != localId)
                {
                    others++;
                    othersReady = othersReady && watch.Said(players[i].Id);
                }
            }

            bool completed = false;
            lines = new List<PlayerLine>();
            for (int i = 0; i < changes.Count; i++)
            {
                PlayerFlagChange change = changes[i];
                if (change.Value && others > 0 && othersReady)
                {
                    completed = true;
                }
                else if (change.Id != localId)
                {
                    lines.Add(new PlayerLine(change.Value ? PlayerLineKind.Done : PlayerLineKind.Undone, change.Id));
                }
            }

            if (completed)
            {
                lines.Add(new PlayerLine(watch.Said(localId) ? PlayerLineKind.AllDone : PlayerLineKind.AllOthersDone, localId));
            }

            return lines;
        }
    }
}
