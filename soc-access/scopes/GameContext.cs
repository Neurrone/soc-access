using System;

namespace SongsOfConquestAccess.Scopes
{
    /// <summary>
    /// WHOSE GAME THE MOD IS DESCRIBING THIS FRAME: the game, the team in control of it, the battle
    /// being fought and the side the local player has in it (adapter-lifetime-plan.md, Phase 7). Read
    /// from the game once per frame by <see cref="SocAccessMod"/> (<c>GameContextReader</c>), never
    /// from a hook, so a hot reload reads the same context the previous load did.
    ///
    /// Compared by value. <see cref="With"/> answers the same instance when nothing moved, and a new
    /// context keeps the previous <see cref="Player"/> object when the game and team did not move, so
    /// a key built from either costs a reference comparison a frame and allocates nothing.
    /// </summary>
    public sealed class GameContext : IEquatable<GameContext>
    {
        /// <summary>No team: no game is readable, or the game has no local team in control.</summary>
        public const int NoTeam = -1;

        /// <summary>No game, no battle: the main menu, a lobby, a loading screen.</summary>
        public static readonly GameContext None = new GameContext(null, NoTeam, NoTurn, null, NoTeam, null);

        /// <summary>No turn: no game is readable.</summary>
        public const int NoTurn = -1;

        private GameContext(object game, int team, int turn, object battle, int battleSide, PlayerKey player)
        {
            Game = game;
            Team = team;
            Turn = turn;
            Battle = battle;
            BattleSide = battleSide;
            Player = player;
        }

        /// <summary>The running game: the client's adventure facade, one per game session. A manual
        /// battle keeps it (the facade lives in the game's client context, not in the scene); a new
        /// game, a loaded save, a restart and the next campaign mission each answer with another. Null
        /// where no game is readable, which is never taken as a change of game.</summary>
        public object Game { get; }

        /// <summary>The adventure team in control (<c>Teams.LocalTeamInControlId</c>): the local team
        /// whose turn it is, else the first local team; but <see cref="NoTeam"/> on another team's turn
        /// in a game with more than one local human, defeated ones counted (an AI's turn in hot-seat), which the game
        /// gives to none of them (<c>GameContextReader.TeamOf</c>). Changes at a hot-seat hand-over.</summary>
        public int Team { get; }

        /// <summary>The game's turn counter (<c>Teams.CurrentTurn</c>), which moves on at every
        /// team's turn end, forced or not, and so at every hot-seat hand-over. What belonged to the
        /// turn that ended - a carry - is keyed on it. <see cref="NoTurn"/> where no game is
        /// readable.</summary>
        public int Turn { get; }

        /// <summary>The battle being fought: its scene installer, one per fight. Null outside a
        /// battle.</summary>
        public object Battle { get; }

        /// <summary>The team the local player acts for in the battle (the battle facade's
        /// <c>Teams.LocalTeamIdInControl</c>), or <see cref="NoTeam"/> when the battle has no local
        /// side - a spectated battle - or there is no battle. In a battle between two local humans it
        /// follows the side whose troop is acting.</summary>
        public int BattleSide { get; }

        /// <summary>The game and the team together, as one key: equal, and the same object, for as long
        /// as neither moves. Null while no game is readable.</summary>
        public PlayerKey Player { get; }

        /// <summary>Whether a battle is being fought in which the local player has a side.</summary>
        public bool HasLocalSide
        {
            get { return Battle != null && BattleSide != NoTeam; }
        }

        /// <summary>The context for what was read this frame, with no turn read: this one when
        /// nothing moved.</summary>
        public GameContext With(object game, int team, object battle, int battleSide)
        {
            return With(game, team, NoTurn, battle, battleSide);
        }

        /// <summary>The context for what was read this frame: this one when nothing moved.</summary>
        public GameContext With(object game, int team, int turn, object battle, int battleSide)
        {
            if (game == null)
            {
                team = NoTeam;
                turn = NoTurn;
            }

            if (battle == null)
            {
                battleSide = NoTeam;
            }

            if (ReferenceEquals(game, Game) && team == Team && turn == Turn && ReferenceEquals(battle, Battle) && battleSide == BattleSide)
            {
                return this;
            }

            PlayerKey player = Player != null && ReferenceEquals(game, Player.Game) && team == Player.Team
                ? Player
                : (game == null ? null : new PlayerKey(game, team));
            return new GameContext(game, team, turn, battle, battleSide, player);
        }

        /// <summary>Whether <paramref name="other"/> is the same turn of the same player in the same
        /// game: what a carry is kept for.</summary>
        public bool IsSameTurn(GameContext other)
        {
            return other != null && ReferenceEquals(Game, other.Game) && Team == other.Team && Turn == other.Turn;
        }

        public bool Equals(GameContext other)
        {
            return other != null
                && ReferenceEquals(Game, other.Game)
                && Team == other.Team
                && Turn == other.Turn
                && ReferenceEquals(Battle, other.Battle)
                && BattleSide == other.BattleSide;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as GameContext);
        }

        public override int GetHashCode()
        {
            return Hash(Game) ^ (Team * 397) ^ (Turn * 7) ^ (Hash(Battle) * 31) ^ (BattleSide * 7919);
        }

        public override string ToString()
        {
            return "game " + Describe(Game) + ", team " + Team + ", turn " + Turn + ", battle " + Describe(Battle) + ", side " + BattleSide;
        }

        private static int Hash(object value)
        {
            return value == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value);
        }

        private static string Describe(object value)
        {
            return value == null ? "none" : "#" + Hash(value);
        }
    }

    /// <summary>A game and the team in control of it: what a <see cref="PlayerScope{T}"/> entry and a
    /// screen that describes the player's own things are keyed on. Compared by value.</summary>
    public sealed class PlayerKey : IEquatable<PlayerKey>
    {
        public PlayerKey(object game, int team)
        {
            Game = game;
            Team = team;
        }

        public object Game { get; }

        public int Team { get; }

        public bool Equals(PlayerKey other)
        {
            return other != null && ReferenceEquals(Game, other.Game) && Team == other.Team;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as PlayerKey);
        }

        public override int GetHashCode()
        {
            return (Game == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Game)) ^ (Team * 397);
        }
    }
}
