using System;

namespace SongsOfConquestAccess.UI
{
    /// <summary>What a turn timer has to say this frame (multiplayer-plan.md A4): nothing, the time a
    /// countdown starts with, or a warning threshold it has just reached.</summary>
    public enum TurnTimerCueKind
    {
        None,
        Start,
        Warning
    }

    public struct TurnTimerCue
    {
        public static readonly TurnTimerCue None = new TurnTimerCue(TurnTimerCueKind.None, 0);

        public TurnTimerCue(TurnTimerCueKind kind, int seconds)
        {
            Kind = kind;
            Seconds = seconds;
        }

        public TurnTimerCueKind Kind { get; private set; }

        /// <summary>The whole seconds left the cue is about.</summary>
        public int Seconds { get; private set; }
    }

    /// <summary>
    /// THE THRESHOLD RULE, pure: time is counted in whole seconds rounded up, so a two-minute turn
    /// starts at 120 and its next warning is the minute; warnings fall on every whole minute, then on
    /// 30 and 10 seconds.
    /// </summary>
    public static class TurnTimerWarnings
    {
        /// <summary>How far past a threshold a countdown may already be and still be warned about it:
        /// one whole second, so a frame that steps from 121 straight to 119 still says "2 minutes",
        /// while a countdown that jumped well past one (a resync) says nothing stale.</summary>
        public const int Tolerance = 1;

        /// <summary>The whole seconds left, rounded up; 0 for nothing left or no number.</summary>
        public static int WholeSeconds(float secondsLeft)
        {
            if (float.IsNaN(secondsLeft) || secondsLeft <= 0f)
            {
                return 0;
            }

            return secondsLeft >= int.MaxValue ? int.MaxValue : (int)Math.Ceiling(secondsLeft);
        }

        /// <summary>The whole seconds left on another side's battle turn that the game shows the
        /// player, or -1: only while that side is not the player's own and the game draws its
        /// countdown (its battle HUD shows it for a human's turn under 45 seconds, B7). The game
        /// draws 00:00 once the time has run out and the turn has not yet passed.</summary>
        public static int OpponentSeconds(bool currentIsLocal, bool countdownDrawn, float secondsLeft)
        {
            return !currentIsLocal && countdownDrawn ? WholeSeconds(secondsLeft) : -1;
        }

        public static bool IsThreshold(int seconds)
        {
            return seconds > 0 && (seconds % 60 == 0 || seconds == 30 || seconds == 10);
        }

        /// <summary>The threshold the countdown reached going from <paramref name="previous"/> to
        /// <paramref name="current"/> whole seconds, or -1: one it has just crossed downwards and is
        /// at most <see cref="Tolerance"/> past.</summary>
        public static int Reached(int previous, int current)
        {
            if (previous < 0 || current < 0 || current >= previous)
            {
                return -1;
            }

            for (int t = current; t <= current + Tolerance && t < previous; t++)
            {
                if (IsThreshold(t))
                {
                    return t;
                }
            }

            return -1;
        }
    }

    /// <summary>
    /// One countdown's state, held by the adapter over the timer (the map's, the battle's, the
    /// pre-battle page's): which countdown it last saw and the whole second it last saw it at. Fed
    /// once a frame with the countdown's identity and the seconds left (-1 while none runs for the
    /// player), it answers the cue that is due. A countdown it has not seen before - a new turn, a
    /// timer switched on, a new adapter - is a start.
    /// </summary>
    public sealed class TurnCountdown
    {
        private long _key;
        private bool _running;
        private int _last = -1;

        public TurnTimerCue Observe(long key, int seconds)
        {
            if (seconds < 0)
            {
                _running = false;
                _last = -1;
                return TurnTimerCue.None;
            }

            if (!_running || _key != key)
            {
                _running = true;
                _key = key;
                _last = seconds;
                return seconds > 0 ? new TurnTimerCue(TurnTimerCueKind.Start, seconds) : TurnTimerCue.None;
            }

            int reached = TurnTimerWarnings.Reached(_last, seconds);
            _last = seconds;
            return reached >= 0 ? new TurnTimerCue(TurnTimerCueKind.Warning, reached) : TurnTimerCue.None;
        }
    }
}
