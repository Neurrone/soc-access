using SongsOfConquestAccess.UI;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// A countdown the game runs for the player (multiplayer-plan.md A4): the map's turn timer, the
    /// battle's, or the pre-battle page's. The adapter reads the game's own clock and keeps the
    /// countdown's state (<see cref="TurnCountdown"/>); the wording is the announcer's and the
    /// screens'.
    /// </summary>
    public interface ITurnTimer
    {
        /// <summary>The whole seconds left, rounded up, while a countdown runs for the player, or -1
        /// while none does (no timer, someone else's turn, the turn already ended).</summary>
        int SecondsLeft();

        /// <summary>Advance the countdown's state by this frame and answer what is due. Called once a
        /// frame, by the announcer alone.</summary>
        TurnTimerCue Poll();
    }
}
