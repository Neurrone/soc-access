using System;
using SongsOfConquestAccess.Localization;

namespace SongsOfConquestAccess.UI
{
    /// <summary>The words for a turn timer's time left (multiplayer-plan.md A4): whole minutes and
    /// seconds, "2 minutes 30 seconds", said as "{0} remaining" and drawn as the "Time left" row.
    /// </summary>
    public static class TurnTimerText
    {
        public static string Duration(int seconds)
        {
            seconds = Math.Max(0, seconds);
            int minutes = seconds / 60;
            int rest = seconds % 60;
            string minutesText = ModText.Plural(ModStrings.Common.Minutes, minutes, minutes);
            string secondsText = ModText.Plural(ModStrings.Common.Seconds, rest, rest);
            if (minutes == 0)
            {
                return secondsText;
            }

            return rest == 0 ? minutesText : ModText.Get(ModStrings.Common.MinutesAndSeconds, minutesText, secondsText);
        }

        public static string Remaining(int seconds)
        {
            return ModText.Get(ModStrings.Events.TimeRemaining, Duration(seconds));
        }

        public static string Row(int seconds)
        {
            return ModText.Get(ModStrings.Screens.TimeLeft, Duration(seconds));
        }
    }
}
