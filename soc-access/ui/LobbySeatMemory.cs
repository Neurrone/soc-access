using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.UI
{
    /// <summary>
    /// WHO HELD A SEAT WHEN THE LOBBY PAGE WAS LAST SHOWING. The page's adapter goes when the host leaves
    /// for the map pages, and a smaller map chosen there costs somebody their seat before the page is
    /// back. Keyed on the game's lobby object, so another lobby starts with nothing.
    /// </summary>
    [Scoped(ContextPart.Subject)]
    public sealed class LobbySeatMemory
    {
        private readonly WeakReference _lobby = new WeakReference(null);
        private Dictionary<int, int> _seats = new Dictionary<int, int>();

        /// <summary>The seats last held in this lobby by client id, which its watch keeps up to date.</summary>
        public Dictionary<int, int> For(object lobby)
        {
            if (lobby == null || !ReferenceEquals(_lobby.Target, lobby))
            {
                _lobby.Target = lobby;
                _seats = new Dictionary<int, int>();
            }

            return _seats;
        }
    }
}
