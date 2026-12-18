using System.Text.RegularExpressions;
using SongsOfConquest.Common.Localization;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Scopes;
using SongsOfConquestAccess.UI;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>The game's own localized text, ready to be spoken: what
    /// <see cref="GameText.Get(ILocalizationHandler, string, string, object[])"/> answers, split on
    /// its line breaks and stripped of the tags the game's renderer draws.</summary>
    public static class SpokenText
    {
        public static string Get(
            ILocalizationHandler localization,
            string key,
            string fallback,
            params object[] args)
        {
            return SpokenLines.Clean(GameText.Get(localization, key, fallback, args));
        }

        /// <summary>As above, through the localization handler the game currently holds.</summary>
        public static string Get(string key, string fallback, params object[] args)
        {
            return SpokenLines.Clean(GameText.Get(key, fallback, args));
        }

        /// <summary>A number the game grouped in thousands with a space put back together: the
        /// wielder's experience is drawn "1 830" (AdventureCommanderDetails sets a space as its group
        /// separator), and a language's own format may group with a no-break or narrow space, which
        /// a screen reader says as two numbers. Only groups of exactly three digits after a lead of
        /// one to three, so two numbers that merely sit side by side are left apart.</summary>
        public static string JoinDigitGroups(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text ?? string.Empty;
            }

            return DigitGroups.Replace(text, match => SpaceInNumber.Replace(match.Value, string.Empty));
        }

        [ModOwned("a compiled pattern nobody writes")]
        private static readonly Regex DigitGroups = new Regex(@"(?<![\d.,])\d{1,3}(?:[ \u00A0\u202F\u2009]\d{3})+(?![\d.,]?\d)", RegexOptions.Compiled);

        [ModOwned("a compiled pattern nobody writes")]
        private static readonly Regex SpaceInNumber = new Regex(@"[ \u00A0\u202F\u2009]", RegexOptions.Compiled);

        /// <summary>A drawn amount with its minus sign joined back onto the digits: the game spaces
        /// the sign away from the number in its cost labels ("- 30"), which a screen reader says as a
        /// dash and then a number rather than as a loss.</summary>
        public static string JoinMinusSign(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            return Regex.Replace(text, @"-\s+(\d)", "-$1");
        }
    }
}
