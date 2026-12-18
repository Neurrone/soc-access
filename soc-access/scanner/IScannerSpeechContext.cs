using System.Collections.Generic;
using SongsOfConquestAccess.Speech;
using SongsOfConquestAccess.Speech.Spatial;

namespace SongsOfConquestAccess.Scanner
{
    public interface IScannerSpeechContext
    {
        SpeechRequest ToSpeechRequest();

        /// <summary>The facts the result line is made of, each on its own, for the cluster
        /// announcement to choose from.</summary>
        List<AnnouncementPart> BuildParts();
    }
}
