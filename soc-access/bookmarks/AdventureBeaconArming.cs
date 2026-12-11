using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Bookmarks
{
    /// <summary>
    /// WHICH BOOKMARK SLOTS ONE PLAYER HAS TURNED A BEACON ON FOR, remembered past the thing that
    /// holds the beacons, in the player's <see cref="PlayerScope{T}"/> (adapter-lifetime-plan.md,
    /// Phase 7; owner decision 4 in multiplayer-plan.md).
    ///
    /// A beacon is armed on <see cref="Audio.AdventureBeaconAudio"/>, which belongs to the map
    /// cursor, which is built over one adventure-scene adapter: a manual battle unloads and reloads
    /// that scene, so every beacon the player had on would go silent with it. Kept here, a beacon the
    /// player never switched off comes back with the map. The store is per game and team, as the
    /// bookmark file is (<see cref="AdventureBookmarkGameIdentity.FileName"/>), so a hot-seat
    /// hand-over reads the incoming player's arming and another game starts with none.
    ///
    /// IN MEMORY ONLY, deliberately: the bookmark file records a position and nothing else, and its
    /// format is not changed for this. So a beacon does not survive quitting the game, loading a
    /// save or a hot reload.
    /// </summary>
    [Scoped(ContextPart.Player)]
    public sealed class AdventureBeaconArming
    {
        private readonly HashSet<string> _armed = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Whether the player has a beacon on for this slot.</summary>
        public bool IsArmed(string slot)
        {
            return slot != null && _armed.Contains(slot);
        }

        /// <summary>Record what the player just did with the slot's beacon. A slot that is turned off
        /// - by the player, or because the bookmark it pointed at is no longer there - is forgotten.</summary>
        public void Remember(string slot, bool armed)
        {
            if (slot == null)
            {
                return;
            }

            if (armed)
            {
                _armed.Add(slot);
            }
            else
            {
                _armed.Remove(slot);
            }
        }
    }
}
