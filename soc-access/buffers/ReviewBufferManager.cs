using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Buffers
{
    public sealed class ReviewBufferManager
    {
        private readonly ReviewBufferKind[] _order =
        {
            ReviewBufferKind.Ui,
            ReviewBufferKind.AdventureMapNotifications,
            ReviewBufferKind.CombatEvents,
            ReviewBufferKind.Chat
        };

        // The buffers kept where no store answers: the UI buffer while no game is readable (the main
        // menu, a lobby, a loading screen), the chat buffer always (it is never cleared, so it outlives
        // every game and lobby), and every kind in the tests. A player's and a battle's own
        // are in their stores.
        [ModOwned("the UI buffer outside a game, and the tests' buffers; a player's and a battle's own are in their stores")]
        private readonly Dictionary<ReviewBufferKind, ReviewBuffer> _buffers =
            new Dictionary<ReviewBufferKind, ReviewBuffer>();

        // The combat-events buffer of the battle being fought, kept in its BattleScope
        // (adapter-lifetime-plan.md, Phase 7); null outside a battle. Without one the manager keeps
        // the buffer itself, as the tests build it.
        private readonly Func<ReviewBuffer> _battleCombatEvents;

        // The map-notifications buffer of the team in control, kept in its PlayerScope (Phase 7);
        // null where no game is readable. Without one the manager keeps the buffer itself.
        private readonly Func<ReviewBuffer> _playerNotifications;

        // The "last spoken" (UI) buffer of the team in control, kept in its PlayerScope (Phase 7,
        // owner decision 2 in multiplayer-plan.md); null where no game is readable, where the
        // manager's own is used.
        private readonly Func<ReviewBuffer> _playerUi;

        [ModOwned("which buffer the person is reading")]
        private ReviewBufferKind _currentKind = ReviewBufferKind.Ui;

        // The kinds the screens on the stack show, set every frame by the screen manager; applied to
        // a battle's buffer whenever it is asked for, since a new battle brings a new one.
        [ModOwned("which buffers the screens on the stack show, set every frame by the screen manager")]
        private readonly HashSet<ReviewBufferKind> _visible = new HashSet<ReviewBufferKind>();

        public ReviewBufferManager()
            : this(null)
        {
        }

        public ReviewBufferManager(
            Func<ReviewBuffer> battleCombatEvents,
            Func<ReviewBuffer> playerNotifications = null,
            Func<ReviewBuffer> playerUi = null)
        {
            _battleCombatEvents = battleCombatEvents;
            _playerNotifications = playerNotifications;
            _playerUi = playerUi;
            Add(new ReviewBuffer(ReviewBufferKind.Ui, followLatest: false));
            if (_playerNotifications == null)
            {
                Add(new ReviewBuffer(ReviewBufferKind.AdventureMapNotifications, followLatest: true));
            }

            if (_battleCombatEvents == null)
            {
                Add(new ReviewBuffer(ReviewBufferKind.CombatEvents, followLatest: true));
            }

            Add(new ReviewBuffer(ReviewBufferKind.Chat, followLatest: true));

            SetVisibleBuffers(new[] { ReviewBufferKind.Ui });
        }

        public ReviewBuffer CurrentBuffer
        {
            get
            {
                ReviewBuffer buffer = Buffer(_currentKind);
                if (buffer == null || !buffer.IsVisible)
                {
                    _currentKind = FirstVisibleKind();
                    buffer = Buffer(_currentKind);
                }

                return buffer;
            }
        }

        public void SetVisibleBuffers(IEnumerable<ReviewBufferKind> kinds)
        {
            _visible.Clear();
            _visible.Add(ReviewBufferKind.Ui);

            // The chat buffer is shown everywhere once a message has arrived, and nowhere before.
            ReviewBuffer chat = Buffer(ReviewBufferKind.Chat);
            if (chat != null && chat.Count > 0)
            {
                _visible.Add(ReviewBufferKind.Chat);
            }

            if (kinds != null)
            {
                foreach (ReviewBufferKind kind in kinds)
                {
                    _visible.Add(kind);
                }
            }

            foreach (ReviewBufferKind kind in _order)
            {
                ReviewBuffer buffer = Buffer(kind);
                if (buffer != null)
                {
                    buffer.IsVisible = _visible.Contains(kind);
                }
            }

            ReviewBuffer current = Buffer(_currentKind);
            if (current == null || !current.IsVisible)
            {
                _currentKind = FirstVisibleKind();
            }
        }

        /// <summary>The buffer of a kind as it stands this frame - the player's or the battle's own
        /// where a store holds it - or null where there is none.</summary>
        public ReviewBuffer BufferFor(ReviewBufferKind kind)
        {
            return Buffer(kind);
        }

        public void ReplaceLines(ReviewBufferKind kind, IEnumerable<string> lines)
        {
            Buffer(kind)?.ReplaceLines(lines);
        }

        public void AppendLine(ReviewBufferKind kind, string line)
        {
            Buffer(kind)?.AppendLine(line);
        }

        public void Clear(ReviewBufferKind kind)
        {
            Buffer(kind)?.Clear();
        }

        public void SetCurrentBuffer(ReviewBufferKind kind)
        {
            ReviewBuffer buffer = Buffer(kind);
            if (buffer == null || !buffer.IsVisible)
            {
                return;
            }

            if (buffer.FollowLatest)
            {
                buffer.MoveLastLine();
            }

            _currentKind = kind;
        }

        public ReviewBuffer MovePreviousVisibleBuffer()
        {
            return MoveVisibleBuffer(-1);
        }

        public ReviewBuffer MoveNextVisibleBuffer()
        {
            return MoveVisibleBuffer(1);
        }

        public ReviewBufferLineMove MovePreviousBufferLine()
        {
            ReviewBuffer buffer = CurrentBuffer;
            return new ReviewBufferLineMove(buffer, buffer.MovePreviousLine());
        }

        public ReviewBufferLineMove MoveNextBufferLine()
        {
            ReviewBuffer buffer = CurrentBuffer;
            return new ReviewBufferLineMove(buffer, buffer.MoveNextLine());
        }

        public ReviewBufferLineMove MoveFirstBufferLine()
        {
            ReviewBuffer buffer = CurrentBuffer;
            return new ReviewBufferLineMove(buffer, buffer.MoveFirstLine());
        }

        public ReviewBufferLineMove MoveLastBufferLine()
        {
            ReviewBuffer buffer = CurrentBuffer;
            return new ReviewBufferLineMove(buffer, buffer.MoveLastLine());
        }

        private void Add(ReviewBuffer buffer)
        {
            _buffers[buffer.Kind] = buffer;
        }

        /// <summary>The buffer of a kind, or null: the combat events outside a battle, the map
        /// notifications where no game is readable.</summary>
        private ReviewBuffer Buffer(ReviewBufferKind kind)
        {
            if (kind == ReviewBufferKind.CombatEvents && _battleCombatEvents != null)
            {
                return Scoped(kind, _battleCombatEvents());
            }

            if (kind == ReviewBufferKind.AdventureMapNotifications && _playerNotifications != null)
            {
                return Scoped(kind, _playerNotifications());
            }

            if (kind == ReviewBufferKind.Ui && _playerUi != null)
            {
                ReviewBuffer player = _playerUi();
                if (player != null)
                {
                    return Scoped(kind, player);
                }
            }

            ReviewBuffer buffer;
            return _buffers.TryGetValue(kind, out buffer) ? buffer : null;
        }

        /// <summary>A buffer a context store holds, shown as the screens on the stack ask: a new
        /// battle or another player brings another buffer.</summary>
        private ReviewBuffer Scoped(ReviewBufferKind kind, ReviewBuffer buffer)
        {
            if (buffer != null)
            {
                buffer.IsVisible = _visible.Contains(kind);
            }

            return buffer;
        }

        private ReviewBuffer MoveVisibleBuffer(int delta)
        {
            int currentIndex = IndexOf(_currentKind);
            if (currentIndex < 0)
            {
                currentIndex = 0;
            }

            int index = currentIndex;
            do
            {
                index += delta;
                if (index < 0)
                {
                    index = _order.Length - 1;
                }
                else if (index >= _order.Length)
                {
                    index = 0;
                }

                ReviewBuffer buffer = Buffer(_order[index]);
                if (buffer != null && buffer.IsVisible)
                {
                    _currentKind = buffer.Kind;
                    if (buffer.FollowLatest)
                    {
                        buffer.MoveLastLine();
                    }

                    return buffer;
                }
            }
            while (index != currentIndex);

            return CurrentBuffer;
        }

        private ReviewBufferKind FirstVisibleKind()
        {
            for (int i = 0; i < _order.Length; i++)
            {
                ReviewBuffer buffer = Buffer(_order[i]);
                if (buffer != null && buffer.IsVisible)
                {
                    return buffer.Kind;
                }
            }

            return ReviewBufferKind.Ui;
        }

        private int IndexOf(ReviewBufferKind kind)
        {
            for (int i = 0; i < _order.Length; i++)
            {
                if (_order[i] == kind)
                {
                    return i;
                }
            }

            return -1;
        }
    }

    /// <summary>The combat-events review buffer of one battle, held in its
    /// <see cref="BattleScope{T}"/> (adapter-lifetime-plan.md, Phase 7): a new battle starts an empty
    /// one and nothing of the last fight is left to review.</summary>
    [Scoped(ContextPart.Battle)]
    public sealed class BattleCombatEvents
    {
        public readonly ReviewBuffer Buffer = new ReviewBuffer(ReviewBufferKind.CombatEvents, followLatest: true);
    }

    /// <summary>The map-notifications review buffer of one player, held in their
    /// <see cref="PlayerScope{T}"/> (adapter-lifetime-plan.md, Phase 7): a hot-seat hand-over switches
    /// to the incoming player's notifications, neither player can page into the other's, and another
    /// game starts an empty one.</summary>
    [Scoped(ContextPart.Player)]
    public sealed class PlayerNotifications
    {
        public readonly ReviewBuffer Buffer = new ReviewBuffer(ReviewBufferKind.AdventureMapNotifications, followLatest: true);
    }

    /// <summary>The "last spoken" (UI) review buffer of one player, held in their
    /// <see cref="PlayerScope{T}"/> (adapter-lifetime-plan.md, Phase 7; owner decision 2 in
    /// multiplayer-plan.md): it switches to the incoming player's own lines at a hot-seat hand-over
    /// and comes back intact on the player's next turn.</summary>
    [Scoped(ContextPart.Player)]
    public sealed class PlayerLastSpoken
    {
        public readonly ReviewBuffer Buffer = new ReviewBuffer(ReviewBufferKind.Ui, followLatest: false);
    }

    public sealed class ReviewBufferLineMove
    {
        public ReviewBufferLineMove(ReviewBuffer buffer, ReviewBufferMoveResult result)
        {
            Buffer = buffer;
            Result = result;
        }

        public ReviewBuffer Buffer { get; private set; }

        public ReviewBufferMoveResult Result { get; private set; }
    }
}
