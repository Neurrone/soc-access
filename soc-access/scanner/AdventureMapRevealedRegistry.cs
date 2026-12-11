using System.Collections.Generic;
using SongsOfConquestAccess.Scopes;
using UnityEngine;

namespace SongsOfConquestAccess.Scanner
{
    public enum AdventureMapRevealedKind
    {
        MapEntity,
        Wielder
    }

    public sealed class AdventureMapRevealedEntry
    {
        public AdventureMapRevealedEntry(
            long sequence,
            string key,
            Vector2Int position,
            int stableReference,
            AdventureMapRevealedKind kind)
        {
            Sequence = sequence;
            Key = key ?? string.Empty;
            Position = position;
            StableReference = stableReference;
            Kind = kind;
        }

        public long Sequence { get; private set; }

        public string Key { get; private set; }

        /// <summary>Where the find was made. Only what cannot be resolved again is kept: the object
        /// itself is looked up by <see cref="StableReference"/> when the list is read, and named and
        /// placed from the game then, so the list follows a language switch and a wielder's walk.</summary>
        public Vector2Int Position { get; private set; }

        public int StableReference { get; private set; }

        public AdventureMapRevealedKind Kind { get; private set; }
    }

    /// <summary>
    /// What ONE PLAYER has FOUND in one adventure game, held in a <see cref="PlayerScope{T}"/>
    /// (adapter-lifetime-plan.md, Phase 7). A discovery is decided from the team's own exploration,
    /// fog and scouting detail, and in hot seat the map is handed from one player to the next inside
    /// one game, so one list for the whole game read out player one's finds to player two - inside
    /// fog player two never explored. The store answers the team in control's list, so a hand-over
    /// moves to another list, handing the map back finds the first player's where they left it, and
    /// another game drops them all.
    /// </summary>
    [Scoped(ContextPart.Player)]
    public sealed class AdventureMapRevealedRegistry
    {
        private readonly Dictionary<string, AdventureMapRevealedEntry> _entriesByKey =
            new Dictionary<string, AdventureMapRevealedEntry>();

        private readonly List<string> _order = new List<string>();

        private long _nextSequence;

        public IReadOnlyList<AdventureMapRevealedEntry> Entries()
        {
            List<AdventureMapRevealedEntry> entries = new List<AdventureMapRevealedEntry>();
            for (int i = 0; i < _order.Count; i++)
            {
                AdventureMapRevealedEntry entry;
                if (_entriesByKey.TryGetValue(_order[i], out entry))
                {
                    entries.Add(entry);
                }
            }

            return entries;
        }

        public void AddOrUpdate(
            string key,
            Vector2Int position,
            int stableReference,
            AdventureMapRevealedKind kind)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            AdventureMapRevealedEntry existing;
            if (_entriesByKey.TryGetValue(key, out existing))
            {
                _entriesByKey[key] = new AdventureMapRevealedEntry(
                    existing.Sequence,
                    key,
                    position,
                    stableReference,
                    kind);
                return;
            }

            _entriesByKey[key] = new AdventureMapRevealedEntry(
                _nextSequence++,
                key,
                position,
                stableReference,
                kind);
            _order.Add(key);
        }

        public bool Remove(string key)
        {
            if (string.IsNullOrWhiteSpace(key) || !_entriesByKey.Remove(key))
            {
                return false;
            }

            _order.Remove(key);
            return true;
        }

        public bool Contains(string key)
        {
            return !string.IsNullOrWhiteSpace(key) && _entriesByKey.ContainsKey(key);
        }
    }
}
