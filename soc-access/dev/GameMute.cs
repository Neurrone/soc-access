using System;
using Lavapotion.Sound;
using Lavapotion.Utilities;
using SongsOfConquest.Client;
using SongsOfConquestAccess.Speech;
using UnityEngine;
using Zenject;

namespace SongsOfConquestAccess.Dev
{
    /// <summary>
    /// Total silence for a development run: nothing reaches the screen reader, and the game's and
    /// the mod's own sounds are off. Every line is still logged and still served by GET /speech.
    ///
    /// The switch is kept in the AppDomain, so it survives a hot reload. The volume is the game's
    /// master RTPC, set past <c>SetCategoryVolume</c> so the player's saved volume is untouched.
    /// </summary>
    public static class GameMute
    {
        private const string DataKey = "SongsOfConquestAccess.Muted";

        public static bool Muted
        {
            get { return AppDomain.CurrentDomain.GetData(DataKey) is bool muted && muted; }
        }

        /// <summary>The launch's own answer, unless an earlier load of the mod already has one.</summary>
        public static void Initialize(bool muteFromConfig)
        {
            if (AppDomain.CurrentDomain.GetData(DataKey) == null)
            {
                AppDomain.CurrentDomain.SetData(
                    DataKey,
                    muteFromConfig || Environment.GetEnvironmentVariable("SOCACCESS_NO_SPEECH") == "1");
            }
        }

        public static void Set(bool muted)
        {
            if (muted == Muted)
            {
                return;
            }

            if (muted)
            {
                // Before the switch, which would hold this call back too.
                SpeechPipeline.Silence();
            }

            AppDomain.CurrentDomain.SetData(DataKey, muted);
            if (!muted)
            {
                AudioListener.volume = 1f;
                SetMaster(SavedMaster());
            }
        }

        /// <summary>Holds the sound off while muted: the game sets its volumes during boot, after the
        /// mod has loaded.</summary>
        public static void Tick()
        {
            if (Muted)
            {
                AudioListener.volume = 0f;
                SetMaster(0f);
            }
        }

        private static void SetMaster(float volume)
        {
            ISoundManager sound = SoundManager.Instance;
            if (sound != null && sound.IsInitialized)
            {
                sound.SetRTCPValue(WWiseSoundCategory.MasterVolume.ToString(), volume);
            }
        }

        private static float SavedMaster()
        {
            string key = SoundManager.GetCategoryKey(WWiseSoundCategory.MasterVolume);
            IPlayerPrefs prefs = ProjectContext.HasInstance
                ? ProjectContext.Instance.Container.TryResolve<IPlayerPrefs>()
                : null;
            return prefs != null && prefs.HasKey(key) ? prefs.GetFloat(key) : 1f;
        }
    }
}
