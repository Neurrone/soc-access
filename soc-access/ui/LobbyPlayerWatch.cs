using System.Collections.Generic;

namespace SongsOfConquestAccess.UI
{
    /// <summary>One human connected to the lobby, as the game has them this frame.</summary>
    public struct LobbyPlayer
    {
        public int Id;

        /// <summary>The seats the player holds, one bit each by team id; 0 for a player in none.</summary>
        public int Seats;

        /// <summary>The faction index and the partnership index of the player's first seat.</summary>
        public int Faction;
        public int Partnership;

        /// <summary>The player has no seat and the lobby is still letting someone in, so this may be a
        /// player who is not in yet.</summary>
        public bool Arriving;
    }

    public enum LobbyPlayerLineKind
    {
        Joined,
        Left,
        Kicked,

        /// <summary>The player took another seat; the value is its team id.</summary>
        MovedSeat,

        /// <summary>The value is the faction index.</summary>
        ChoseFaction,

        /// <summary>The value is the partnership index.</summary>
        MovedTeam
    }

    public struct LobbyPlayerLine
    {
        public LobbyPlayerLine(LobbyPlayerLineKind kind, int id, int value = 0)
        {
            Kind = kind;
            Id = id;
            Value = value;
        }

        public LobbyPlayerLineKind Kind;
        public int Id;
        public int Value;
    }

    /// <summary>
    /// THE OTHER PLAYERS' COMINGS, GOINGS AND CHOICES IN THE ONLINE LOBBY, AS LINES. Fed every frame with
    /// everyone connected. Arriving, leaving and changing seats are answered once they have held for
    /// <see cref="PresenceSettleSeconds"/>, a faction or team once it has held for
    /// <see cref="ChoiceSettleSeconds"/>, so only the last of several picks is said. The game resets a
    /// seat's faction and team when someone takes it and every seat's when the map changes: for a while
    /// after either, they are only noted. The local player is never answered.
    /// </summary>
    public sealed class LobbyPlayerWatch
    {
        public const float PresenceSettleSeconds = 0.5f;
        public const float ChoiceSettleSeconds = 1f;

        private struct Choice
        {
            private int _said;
            private int _value;
            private float _since;

            public void Note(int value)
            {
                _said = value;
                _value = value;
            }

            public bool IsDue(float now, int value)
            {
                if (value != _value)
                {
                    _value = value;
                    _since = now;
                }

                if (_value == _said || now - _since < ChoiceSettleSeconds)
                {
                    return false;
                }

                _said = _value;
                return true;
            }
        }

        private sealed class Entry
        {
            public bool IsIn;

            // Said to have been kicked. The game keeps the player connected until they confirm its
            // message, so until then, or until they have a seat again, nothing more is said of them.
            public bool IsKicked;
            public bool LostSeat;

            public float ArrivedAt;
            public int Observation;
            public bool IsAbsent;
            public float AbsentSince;

            // The last seats held, kept while the player is between two seats, and the seats now.
            public int SettledSeats;
            public int Seats;
            public float SeatsSince;

            public Choice Faction;
            public Choice Partnership;
            public float ChoicesQuietUntil;
        }

        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly List<LobbyPlayerLine> _lines = new List<LobbyPlayerLine>();
        private readonly List<int> _gone = new List<int>();
        private readonly List<int> _kicked = new List<int>();
        private bool _started;
        private float _quietUntil;
        private object _map;
        private int _observation;

        /// <summary>Whether a player is in the lobby and their seats have settled, so that the name drawn
        /// for them is theirs.</summary>
        public bool IsSettled(int id)
        {
            Entry entry;
            return _entries.TryGetValue(id, out entry) && entry.IsIn && entry.Seats == entry.SettledSeats;
        }

        /// <summary>The host has kicked a player: the next <see cref="Observe"/> says so, in place of
        /// their leaving.</summary>
        public void Kick(int id)
        {
            _kicked.Add(id);
        }

        /// <summary>The lines due now, departures first. The list is reused by the next call.</summary>
        /// <param name="players">Everyone connected, the local player included.</param>
        /// <param name="map">What stands for the lobby's map; another one is a map change.</param>
        public IReadOnlyList<LobbyPlayerLine> Observe(float now, IReadOnlyList<LobbyPlayer> players, int localId, object map)
        {
            _lines.Clear();
            if (!IsLocalPlayerIn(players, localId))
            {
                // Not in yet, or no longer connected: the others have not all left.
                _entries.Clear();
                _kicked.Clear();
                _started = false;
                return _lines;
            }

            if (!_started)
            {
                _started = true;
                _quietUntil = now + ChoiceSettleSeconds;
                _map = map;
            }

            bool mapChanged = !Equals(map, _map);
            _map = map;
            _observation++;
            TakeKicks();
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Id != localId)
                {
                    ObservePlayer(now, players[i], mapChanged);
                }
            }

            ObserveAbsent(now);
            return _lines;
        }

        private static bool IsLocalPlayerIn(IReadOnlyList<LobbyPlayer> players, int localId)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Id == localId)
                {
                    return !players[i].Arriving;
                }
            }

            return false;
        }

        private void TakeKicks()
        {
            for (int i = 0; i < _kicked.Count; i++)
            {
                Entry entry;
                if (_entries.TryGetValue(_kicked[i], out entry) && entry.IsIn)
                {
                    entry.IsIn = false;
                    entry.IsKicked = true;
                    entry.LostSeat = false;
                    _lines.Add(new LobbyPlayerLine(LobbyPlayerLineKind.Kicked, _kicked[i]));
                }
            }

            _kicked.Clear();
        }

        private void ObservePlayer(float now, LobbyPlayer player, bool mapChanged)
        {
            Entry entry;
            if (!_entries.TryGetValue(player.Id, out entry))
            {
                entry = new Entry { ArrivedAt = now, Seats = player.Seats, SeatsSince = now, ChoicesQuietUntil = now + ChoiceSettleSeconds };
                _entries[player.Id] = entry;
            }

            entry.Observation = _observation;
            entry.IsAbsent = false;

            if (entry.IsKicked)
            {
                entry.LostSeat = entry.LostSeat || player.Seats == 0;
                if (!entry.LostSeat || player.Seats == 0)
                {
                    return;
                }

                // In a seat again: they have come back, as a player just connected.
                entry = new Entry { ArrivedAt = now, Seats = player.Seats, SeatsSince = now, ChoicesQuietUntil = now + ChoiceSettleSeconds, Observation = _observation };
                _entries[player.Id] = entry;
            }

            if (!entry.IsIn)
            {
                if (player.Arriving)
                {
                    entry.ArrivedAt = now;
                }

                if (now < _quietUntil)
                {
                    entry.IsIn = !player.Arriving;
                }
                else if (now - entry.ArrivedAt >= PresenceSettleSeconds)
                {
                    entry.IsIn = true;
                    _lines.Add(new LobbyPlayerLine(LobbyPlayerLineKind.Joined, player.Id));
                }
            }

            if (player.Seats != entry.Seats)
            {
                entry.Seats = player.Seats;
                entry.SeatsSince = now;
                entry.ChoicesQuietUntil = now + ChoiceSettleSeconds;
            }

            if (mapChanged)
            {
                entry.ChoicesQuietUntil = now + ChoiceSettleSeconds;
            }

            if (entry.Seats != 0 && entry.Seats != entry.SettledSeats && now - entry.SeatsSince >= PresenceSettleSeconds)
            {
                // The seat a player is first given goes with their arrival; giving up one of two seats
                // is not a move.
                int taken = entry.Seats & ~entry.SettledSeats;
                if (entry.SettledSeats != 0 && taken != 0 && now >= _quietUntil)
                {
                    _lines.Add(new LobbyPlayerLine(LobbyPlayerLineKind.MovedSeat, player.Id, FirstSeat(taken)));
                }

                entry.SettledSeats = entry.Seats;
            }

            if (player.Seats == 0 || now < entry.ChoicesQuietUntil)
            {
                entry.Faction.Note(player.Faction);
                entry.Partnership.Note(player.Partnership);
                return;
            }

            if (entry.Faction.IsDue(now, player.Faction))
            {
                _lines.Add(new LobbyPlayerLine(LobbyPlayerLineKind.ChoseFaction, player.Id, player.Faction));
            }

            if (entry.Partnership.IsDue(now, player.Partnership))
            {
                _lines.Add(new LobbyPlayerLine(LobbyPlayerLineKind.MovedTeam, player.Id, player.Partnership));
            }
        }

        private void ObserveAbsent(float now)
        {
            _gone.Clear();
            foreach (KeyValuePair<int, Entry> pair in _entries)
            {
                Entry entry = pair.Value;
                if (entry.Observation == _observation)
                {
                    continue;
                }

                if (!entry.IsAbsent)
                {
                    entry.IsAbsent = true;
                    entry.AbsentSince = now;
                }

                if (now - entry.AbsentSince >= PresenceSettleSeconds)
                {
                    _gone.Add(pair.Key);
                }
            }

            int left = 0;
            for (int i = 0; i < _gone.Count; i++)
            {
                if (_entries[_gone[i]].IsIn && now >= _quietUntil)
                {
                    _lines.Insert(left++, new LobbyPlayerLine(LobbyPlayerLineKind.Left, _gone[i]));
                }

                _entries.Remove(_gone[i]);
            }
        }

        private static int FirstSeat(int seats)
        {
            int seat = 0;
            while ((seats & (1 << seat)) == 0)
            {
                seat++;
            }

            return seat;
        }
    }
}
