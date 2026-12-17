using System;
using System.Collections.Generic;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Events;
using SongsOfConquestAccess.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// Says when another copy's human ends their turn, or takes it back, which the game draws as an icon
    /// in the turn order. Called once a frame from <c>SocAccessMod.Update</c> rather than from the map's
    /// screen, so it goes on while a town or any other page is open over the map. In a battle the map is
    /// gone and nothing is read; what changed meanwhile is said once the map is back, unless the round
    /// has changed. Being the last one still playing also plays a sound.
    /// </summary>
    public static class TurnEndAnnouncer
    {
        // The game's own sound for its turn timer appearing (AdventureTurnTimerHUD.Show). Its other
        // timer sound means the last 30 seconds are running out, so it is not used here.
        private const string LastOnePlayingSound = "Common_TurnTimerShow";

        public static void Tick(ScreenManager screens)
        {
            SocAccessMod mod = SocAccessMod.Instance;
            IClientAdventureFacade game = mod != null ? mod.Context.Game as IClientAdventureFacade : null;
            if (game == null || screens == null || !screens.Contains<AdventureMapScreen>())
            {
                return;
            }

            OtherPlayersTurns turns = mod.ForPlayer<OtherPlayersTurns>();
            if (turns == null)
            {
                return;
            }

            try
            {
                if (!turns.Read(game))
                {
                    return;
                }

                List<PlayerLine> lines = turns.Lines.Of(
                    Time.unscaledTime, turns.Round, turns.Turn, turns.Others, turns.IsLocalPlaying, turns.IsHumanTurn);
                for (int i = 0; lines != null && i < lines.Count; i++)
                {
                    bool everyone = lines[i].Kind == PlayerLineKind.AllOthersDone;
                    string name = everyone ? null : turns.Name(game, lines[i].Id);
                    if (everyone)
                    {
                        NativeSoundUtility.PostEvent(LastOnePlayingSound);
                    }

                    if (everyone || !string.IsNullOrWhiteSpace(name))
                    {
                        AccessibilityEventBus.Publish(new TurnEndedEvent(lines[i].Kind, name));
                    }
                }
            }
            catch (Exception exception)
            {
                LogOnce.Warn("TurnEndAnnouncer: the other players' turns", exception);
            }
        }
    }
}
