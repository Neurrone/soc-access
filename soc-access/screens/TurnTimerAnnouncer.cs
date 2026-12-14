using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Speech;
using SongsOfConquestAccess.UI;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// THE TURN TIMERS' VOICE (multiplayer-plan.md A4), called once a frame from
    /// <c>SocAccessMod.Update</c> rather than from a screen, so the warnings go on while a town, the
    /// wielder sheet or any other page is open over the map. Stateless: each countdown's state is on
    /// the adapter over it (<see cref="ITurnTimer"/>), which lives as long as the timer it reads.
    ///
    /// Four countdowns, asked in this order, the first that speaks being the one said: a dialog's
    /// (a question the game asks with a time-out, B6), the pre-battle page's, the battle's, the map's. All of them are advanced every frame their page is
    /// up, so none says a stale threshold when it becomes the one heard. Every line is said without
    /// interrupting.
    /// </summary>
    public static class TurnTimerAnnouncer
    {
        public static void Tick(ScreenManager screens)
        {
            if (screens == null)
            {
                return;
            }

            TurnTimerCue dialog = Poll(Dialog(screens));
            TurnTimerCue preBattle = Poll(PreBattle(screens));
            TurnTimerCue combat = Poll(Combat(screens));
            TurnTimerCue map = Poll(Map(screens));
            TurnTimerCue cue = dialog.Kind != TurnTimerCueKind.None
                ? dialog
                : preBattle.Kind != TurnTimerCueKind.None
                    ? preBattle
                    : combat.Kind != TurnTimerCueKind.None ? combat : map;
            if (cue.Kind != TurnTimerCueKind.None)
            {
                SpeechPipeline.Output(new SpeechRequest(TurnTimerText.Remaining(cue.Seconds), interrupt: false));
            }
        }

        /// <summary>The time left on the countdown running for the player, in the same order, then the
        /// opponent's battle countdown while the game draws it, or -1 with none.</summary>
        public static int SecondsLeft(ScreenManager screens)
        {
            if (screens == null)
            {
                return -1;
            }

            int seconds = SecondsLeft(Dialog(screens));
            if (seconds < 0)
            {
                seconds = SecondsLeft(PreBattle(screens));
            }

            if (seconds < 0)
            {
                seconds = SecondsLeft(Combat(screens));
            }

            if (seconds < 0)
            {
                seconds = SecondsLeft(Map(screens));
            }

            if (seconds < 0)
            {
                // Another human's battle turn, while the game draws their countdown (B7); never
                // announced, only answered here.
                BattleTurnTimer battle = Combat(screens) as BattleTurnTimer;
                seconds = battle != null ? battle.OpponentSecondsLeft() : -1;
            }

            return seconds;
        }

        /// <summary>The time-left key (Ctrl+T): the time left, or nothing at all with no timer the game
        /// shows.</summary>
        public static void SpeakTimeLeft(ScreenManager screens)
        {
            int seconds = SecondsLeft(screens);
            if (seconds >= 0)
            {
                SpeechPipeline.Output(new SpeechRequest(TurnTimerText.Remaining(seconds), interrupt: false));
            }
        }

        private static TurnTimerCue Poll(ITurnTimer timer)
        {
            return timer != null ? timer.Poll() : TurnTimerCue.None;
        }

        private static int SecondsLeft(ITurnTimer timer)
        {
            return timer != null ? timer.SecondsLeft() : -1;
        }

        /// <summary>The message dialog's countdown, where its source runs one (the system popup's
        /// time-out); none on the other dialogs.</summary>
        private static ITurnTimer Dialog(ScreenManager screens)
        {
            MessageDialogScreen screen = screens.Get<MessageDialogScreen>();
            return screen != null ? screen.Live as ITurnTimer : null;
        }

        private static ITurnTimer PreBattle(ScreenManager screens)
        {
            PreBattleMenuScreen screen = screens.Get<PreBattleMenuScreen>();
            return screen != null ? screen.Live : null;
        }

        private static ITurnTimer Combat(ScreenManager screens)
        {
            CombatScreen screen = screens.Get<CombatScreen>();
            return screen != null && screen.Live != null ? screen.Live.TurnTimer : null;
        }

        private static ITurnTimer Map(ScreenManager screens)
        {
            AdventureMapScreen screen = screens.Get<AdventureMapScreen>();
            return screen != null && screen.Live != null && screen.Live.Hud != null ? screen.Live.Hud.TurnTimer : null;
        }
    }
}
