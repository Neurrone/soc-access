using System;
using System.Collections.Generic;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>Tooltip text the game asked for and has not written.</summary>
    public static class MissingText
    {
        /// <summary>The lines without any the game has no text for. Its menu factory asks for a
        /// tooltip under every input field's own key and, where none was written (the lobby's game
        /// name), is handed the key back: "Lobby/MapSettings/GameName/Tooltip".</summary>
        public static IReadOnlyList<string> Without(IReadOnlyList<string> lines)
        {
            List<string> kept = new List<string>();
            for (int i = 0; i < lines.Count; i++)
            {
                if (!IsTooltipKey(lines[i]))
                {
                    kept.Add(lines[i]);
                }
            }

            return kept;
        }

        private static bool IsTooltipKey(string line)
        {
            return line != null
                && line.Trim().EndsWith("/Tooltip", StringComparison.Ordinal)
                && line.Trim().IndexOf(' ') < 0;
        }
    }
}
