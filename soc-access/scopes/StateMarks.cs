using System;

namespace SongsOfConquestAccess.Scopes
{
    /// <summary>The part of the <see cref="GameContext"/> a piece of state belongs to.</summary>
    public enum ContextPart
    {
        /// <summary>The running game (<see cref="GameContext.Game"/>).</summary>
        Game,

        /// <summary>The game and the team in control of it (<see cref="GameContext.Player"/>).</summary>
        Player,

        /// <summary>The game, the team in control and the turn being played (<see cref="GameContext.Turn"/>):
        /// what belongs to one turn, which a turn end, forced or not, and a hand-over both end.</summary>
        Turn,

        /// <summary>The battle being fought (<see cref="GameContext.Battle"/>).</summary>
        Battle,

        /// <summary>The battle and the local side in it (<see cref="GameContext.BattleSide"/>).</summary>
        BattleSide,

        /// <summary>What an adapter slot's key names - the menu object, its subject and, where the
        /// screen asks, the player - or a game object the state is keyed on and compares on every read
        /// (an adapter's list identity, a pooled row, the adapter a grid was built over). It goes when
        /// that object goes, so it is as wrong after a hand-over as the slot's key lets it be.</summary>
        Subject,
    }

    /// <summary>
    /// STATE KEPT FOR ONE CONTEXT, NAMED AT ITS DECLARATION (AGENTS.md, Screen Resolution): the field
    /// remembers the context it was filled in - or an object that moves with it, such as the adapter
    /// built once per battle - and compares it every time it is read, or holds only a
    /// <see cref="PlayerScope{T}"/> or <see cref="BattleScope{T}"/>. On a type, the mark covers every
    /// field the type declares and every readonly field that holds one. <c>StateLintTests</c> refuses a mutable static field, or a
    /// mutable field on a screen or on a singleton the mod owns, that carries neither this mark nor
    /// <see cref="ModOwnedAttribute"/>.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Event | AttributeTargets.Class | AttributeTargets.Struct,
        AllowMultiple = false,
        Inherited = false)]
    public sealed class ScopedAttribute : Attribute
    {
        public ScopedAttribute(ContextPart part)
        {
            Part = part;
        }

        public ContextPart Part { get; }
    }

    /// <summary>
    /// STATE THAT BELONGS TO THE PERSON OR TO THE MOD, NOT TO ANY GAME, TEAM OR BATTLE (AGENTS.md,
    /// Screen Resolution): settings, keybinds, custom scanner slots, bookmarks on disk, and the mod's
    /// own machinery - a handle on a native resource, the speech plumbing, a reflection handle, a
    /// frame stamp, a said-text baseline. The reason says why a hand-over, a new game or a new battle
    /// cannot make it wrong. On a type, the mark covers every field the type declares and every
    /// readonly field that holds one.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Event | AttributeTargets.Class | AttributeTargets.Struct,
        AllowMultiple = false,
        Inherited = false)]
    public sealed class ModOwnedAttribute : Attribute
    {
        public ModOwnedAttribute(string reason)
        {
            Reason = reason;
        }

        public string Reason { get; }
    }
}
