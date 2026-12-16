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
    /// Says the other players' ready marks in the online lobby, which the game draws as an icon on each
    /// row. Called once a frame from <c>SocAccessMod.Update</c> rather than from the lobby's screen, so
    /// it goes on while the chat, a dropdown or a settings page is open over the lobby. What has been
    /// said is on the lobby's adapter. Every line is said without interrupting. An offline lobby has one
    /// client, the local one, and so says nothing.
    /// </summary>
    public static class LobbyReadyAnnouncer
    {
        [ModOwned("a scratch list, refilled before every read")]
        private static readonly List<PlayerFlag> Players = new List<PlayerFlag>();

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
                lobby.ReadPlayersReady(Players);
                List<PlayerLine> lines = LobbyReadyLines.Of(lobby.ReadyWatch, Time.unscaledTime, Players, lobby.LocalClientId);
                for (int i = 0; lines != null && i < lines.Count; i++)
                {
                    Say(Text(lines[i], lobby));
                }
            }
            catch (Exception exception)
            {
                LogOnce.Warn("LobbyReadyAnnouncer: the lobby's ready marks", exception);
            }
        }

        private static string Text(PlayerLine line, AdventureLobbyPlayersAdapter lobby)
        {
            switch (line.Kind)
            {
                case PlayerLineKind.AllDone:
                    return ModText.Get(ModStrings.Screens.AllPlayersReady);
                case PlayerLineKind.AllOthersDone:
                    return ModText.Get(ModStrings.Screens.AllOtherPlayersReady);
                default:
                    string name = lobby.PlayerName(line.Id);
                    return string.IsNullOrWhiteSpace(name)
                        ? null
                        : ModText.Get(
                            line.Kind == PlayerLineKind.Done ? ModStrings.Screens.PlayerReady : ModStrings.Screens.PlayerNotReady,
                            name);
            }
        }

        private static void Say(string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                SpeechPipeline.Output(new SpeechRequest(text, interrupt: false));
            }
        }
    }
}
