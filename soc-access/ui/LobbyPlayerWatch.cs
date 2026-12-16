using System;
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

        /// <summary>The player has come in and got no seat: said in place of <see cref="Joined"/>.</summary>
        JoinedWithoutSeat,
        Left,
        Kicked,

        /// <summary>The player took another seat; the value is its team id.</summary>
        MovedSeat,

        /// <summary>The player had a seat and has none. The one line the local player gets too.</summary>
        LostSeat,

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
    /// after either, they are only noted. A player without a seat may be between two, or about to be
    /// given one, so having none is answered only once it has held for <see cref="NoSeatSettleSeconds"/>,
    /// or <see cref="JoinSeatSettleSeconds"/> for a player who has just come in. The local player is
    /// answered only for losing their seat. A player who held a seat when the page was last showing
    /// this lobby, and has none when it shows again, has lost it; nothing else done in between is said.
    /// </summary>
    public sealed class LobbyPlayerWatch
    {
        public const float PresenceSettleSeconds = 0.5f;
        public const float ChoiceSettleSeconds = 1f;
        public const float JoinSeatSettleSeconds = 2f;
        public const float NoSeatSettleSeconds = 5f;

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

            // Known to have no seat, so the next one is said, also when it is the one they had.
            public bool HasNoSeat;

            public Choice Faction;
            public Choice Partnership;
            public float ChoicesQuietUntil;
        }

        private readonly Dictionary<int, int> _seatsHeld;
        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly List<LobbyPlayerLine> _lines = new List<LobbyPlayerLine>();
        private readonly List<int> _gone = new List<int>();
        private readonly List<int> _kicked = new List<int>();
        private bool _started;
        private float _quietUntil;
        private object _map;
        private int _observation;

        /// <param name="seatsHeld">The seats held when the lobby was last watched, by client id
        /// (<see cref="LobbySeatMemory"/>); read when the watch starts and kept up to date from then on.</param>
        public LobbyPlayerWatch(Dictionary<int, int> seatsHeld)
        {
            _seatsHeld = seatsHeld;
        }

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

            bool starting = !_started;
            if (starting)
            {
                _started = true;
                _quietUntil = now + ChoiceSettleSeconds;
                _map = map;
            }

            bool mapChanged = !Equals(map, _map);
            _map = map;
            _observation++;
            TakeKicks(localId);
            for (int i = 0; i < players.Count; i++)
            {
                int held;
                if (starting && _seatsHeld.TryGetValue(players[i].Id, out held))
                {
                    _entries[players[i].Id] = new Entry
                    {
                        IsIn = players[i].Id != localId,
                        Seats = players[i].Seats,
                        SettledSeats = held,
                        SeatsSince = now,
                        ChoicesQuietUntil = now + ChoiceSettleSeconds
                    };
                }

                if (players[i].Id != localId)
                {
                    ObservePlayer(now, players[i], mapChanged);
                }
                else
                {
                    ObserveLocalPlayer(now, players[i]);
                }
            }

            ObserveAbsent(now);
            HoldSeats();
            return _lines;
        }

        private void HoldSeats()
        {
            _seatsHeld.Clear();
            foreach (KeyValuePair<int, Entry> pair in _entries)
            {
                if (pair.Value.SettledSeats != 0 && !pair.Value.IsKicked)
                {
                    _seatsHeld[pair.Key] = pair.Value.SettledSeats;
                }
            }
        }

        private bool IsLocalPlayerIn(IReadOnlyList<LobbyPlayer> players, int localId)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Id == localId)
                {
                    // Once in, they stay in while the lobby lets somebody else in.
                    return _started || !players[i].Arriving;
                }
            }

            return false;
        }

        private void TakeKicks(int localId)
        {
            for (int i = 0; i < _kicked.Count; i++)
            {
                Entry entry;
                if (!_entries.TryGetValue(_kicked[i], out entry))
                {
                    continue;
                }

                if (_kicked[i] == localId)
                {
                    // The game tells them itself.
                    entry.IsKicked = true;
                }
                else if (entry.IsIn)
                {
                    entry.IsIn = false;
                    entry.IsKicked = true;
                    entry.LostSeat = false;
                    _lines.Add(new LobbyPlayerLine(LobbyPlayerLineKind.Kicked, _kicked[i]));
                }
            }

            _kicked.Clear();
        }

        private void ObserveLocalPlayer(float now, LobbyPlayer player)
        {
            Entry entry;
            if (!_entries.TryGetValue(player.Id, out entry))
            {
                entry = new Entry();
                _entries[player.Id] = entry;
            }

            entry.Observation = _observation;
            if (player.Seats != entry.Seats)
            {
                entry.Seats = player.Seats;
                entry.SeatsSince = now;
            }

            if (entry.Seats != 0)
            {
                entry.SettledSeats = entry.Seats;
            }
            else if (!entry.IsKicked)
            {
                ObserveNoSeat(now, player.Id, entry);
            }
        }

        private void ObserveNoSeat(float now, int id, Entry entry)
        {
            if (entry.SettledSeats != 0 && now - entry.SeatsSince >= NoSeatSettleSeconds)
            {
                entry.SettledSeats = 0;
                entry.HasNoSeat = true;
                _lines.Add(new LobbyPlayerLine(LobbyPlayerLineKind.LostSeat, id));
            }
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

            if (player.Seats != entry.Seats)
            {
                entry.Seats = player.Seats;
                entry.SeatsSince = now;
                entry.ChoicesQuietUntil = now + ChoiceSettleSeconds;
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
                else if (now - Math.Max(entry.ArrivedAt, entry.SeatsSince)
                    >= (entry.Seats != 0 ? PresenceSettleSeconds : JoinSeatSettleSeconds))
                {
                    entry.IsIn = true;
                    entry.HasNoSeat = entry.Seats == 0;
                    _lines.Add(new LobbyPlayerLine(
                        entry.HasNoSeat ? LobbyPlayerLineKind.JoinedWithoutSeat : LobbyPlayerLineKind.Joined, player.Id));
                }
            }

            if (entry.IsIn && entry.Seats == 0)
            {
                if (now < _quietUntil && entry.SettledSeats == 0)
                {
                    entry.HasNoSeat = true;
                }

                ObserveNoSeat(now, player.Id, entry);
            }

            if (mapChanged)
            {
                entry.ChoicesQuietUntil = now + ChoiceSettleSeconds;
            }

            if (entry.Seats != 0 && entry.Seats != entry.SettledSeats && now - entry.SeatsSince >= PresenceSettleSeconds)
            {
                // The seat a player is first given goes with their arrival; giving up one of two seats
                // is not a move. A player known to have no seat is said to take any they get.
                int taken = entry.Seats & ~entry.SettledSeats;
                if ((entry.SettledSeats != 0 || entry.HasNoSeat) && taken != 0 && now >= _quietUntil)
                {
                    _lines.Add(new LobbyPlayerLine(LobbyPlayerLineKind.MovedSeat, player.Id, FirstSeat(taken)));
                }

                entry.SettledSeats = entry.Seats;
                entry.HasNoSeat = false;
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
