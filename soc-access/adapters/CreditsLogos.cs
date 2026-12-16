using SongsOfConquest.Client.UI;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// Whose logo a picture in the credits is. The game writes the name nowhere but in the picture, so
    /// each name here was read off the picture itself, and is spelled as it is there. Keyed on the
    /// sprite that is drawn and not on the credits' own key for it, because the two disagree: the
    /// Rise Eternal credits ask for that game's logo and the scene gives them the Wwise one.
    /// </summary>
    public static class CreditsLogos
    {
        /// <summary>The name, or null for no picture and for one that is not a known logo.</summary>
        public static string NameOf(UIImage image)
        {
            return image != null && image.Sprite != null ? NameOf(image.Sprite.name) : null;
        }

        private static string NameOf(string sprite)
        {
            switch (sprite)
            {
                case "SoC-GameLogotype": return "Songs of Conquest";
                case "LavapotionLogo": return "Lavapotion";
                case "CSPLogo": return "Coffee Stain";
                case "PiktivLogo": return "Piktiv";
                case "BitwaveLogo": return "Bitwave";
                case "StudioKonkret": return "Studio Konkret";
                case "SwipeRightLogo": return "Swipe Right";
                case "HyperLuminalGames": return "Hyper Luminal Games";
                case "UnlocTeamLogo": return "UnlocTeam";
                case "LionbridgeLogo": return "Lionbridge";
                case "LocpickLogo": return "Locpick";
                case "AmittLogo": return "Amitt";
                case "IntroWwiseLogo": return "Wwise";
                default: return null;
            }
        }
    }
}
