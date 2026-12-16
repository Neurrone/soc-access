using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Scopes;
using SongsOfConquestAccess.Speech;
using SongsOfConquestAccess.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// Says when another player joins or leaves the online lobby, takes another slot, or changes their
    /// faction or team, and when anyone, the local player included, is left without a slot. Called once a frame from <c>SocAccessMod.Update</c>, for the reason
    /// <see cref="LobbyReadyAnnouncer"/> is, and before it, so a player is said to have joined before
    /// they are said to be ready. What has been said is on the lobby's adapter. Every line is said
    /// without interrupting. An AI's seat has no client and so says nothing. Another player's starting
    /// wielder is not said: the game draws it to everyone else as unknown.
    /// </summary>
    public static class LobbyPlayerAnnouncer
    {
        [ModOwned("a scratch list, refilled before every read")]
        private static readonly List<LobbyPlayer> Players = new List<LobbyPlayer>();

        public static void Tick(ScreenManager screens)
        {
            AdventureLobbyPlayersScreen screen = screens != null ? screens.Get<AdventureLobbyPlayersScreen>() : null;
            AdventureLobbyPlayersAdapter lobby = screen != null ? screen.Live : null;
            if (lobby == null)
            {
                return;
            }

            try
            {
                lobby.ReadPlayers(Players);
                IReadOnlyList<LobbyPlayerLine> lines =
                    lobby.PlayerWatch.Observe(Time.unscaledTime, Players, lobby.LocalClientId, lobby.Map);
                lobby.RememberPlayerNames(Players);
                for (int i = 0; i < lines.Count; i++)
                {
                    string text = Text(lines[i], lobby);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        SpeechPipeline.Output(new SpeechRequest(text, interrupt: false));
                    }
                }
            }
            catch (Exception exception)
            {
                LogOnce.Warn("LobbyPlayerAnnouncer: the lobby's players", exception);
            }
        }

        private static string Text(LobbyPlayerLine line, AdventureLobbyPlayersAdapter lobby)
        {
            if (line.Id == lobby.LocalClientId)
            {
                return line.Kind == LobbyPlayerLineKind.LostSeat
                    ? ModText.Get(ModStrings.Screens.YouHaveNoSlot)
                    : null;
            }

            string name = lobby.RememberedPlayerName(line.Id);
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            switch (line.Kind)
            {
                case LobbyPlayerLineKind.Joined:
                    return ModText.Get(ModStrings.Screens.PlayerJoinedLobby, name);
                case LobbyPlayerLineKind.JoinedWithoutSeat:
                    return ModText.Get(ModStrings.Screens.PlayerJoinedLobbyWithoutSlot, name);
                case LobbyPlayerLineKind.LostSeat:
                    return ModText.Get(ModStrings.Screens.PlayerHasNoSlot, name);
                case LobbyPlayerLineKind.Left:
                    return ModText.Get(ModStrings.Screens.PlayerLeftLobby, name);
                case LobbyPlayerLineKind.Kicked:
                    return ModText.Get(ModStrings.Screens.PlayerKickedFromLobby, name);
                case LobbyPlayerLineKind.MovedSeat:
                    // The numbers the row draws: one more than the game's own indexes.
                    return ModText.Get(ModStrings.Screens.PlayerMovedToSlot, name, line.Value + 1);
                case LobbyPlayerLineKind.MovedTeam:
                    return ModText.Get(ModStrings.Screens.PlayerMovedToTeam, name, line.Value + 1);
                default:
                    string faction = lobby.FactionName(line.Value);
                    return string.IsNullOrWhiteSpace(faction)
                        ? null
                        : ModText.Get(ModStrings.Screens.PlayerChoseFaction, name, faction);
            }
        }
    }
}
