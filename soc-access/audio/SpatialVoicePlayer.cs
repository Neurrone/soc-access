using System;
using SongsOfConquestAccess.Scopes;
using UnityEngine;

namespace SongsOfConquestAccess.Audio
{
    /// <summary>
    /// Plays the spatial voice's lines: one stereo source, flat (spatialBlend 0, no pan), because the
    /// head model has already baked the placement into the samples. One line at a time; a new line
    /// stops the one playing. The clip of a line is destroyed when the next replaces it.
    /// </summary>
    [ModOwned("the spatial voice's own audio source, disposed in Stop")]
    public static class SpatialVoicePlayer
    {
        private static GameObject _gameObject;
        private static AudioSource _source;
        private static AudioClip _clip;

        /// <summary>Whether a line is sounding now.</summary>
        public static bool IsPlaying
        {
            get { return _source != null && _source.isPlaying; }
        }

        /// <summary>Play interleaved stereo <paramref name="samples"/> at <paramref name="sampleRate"/>,
        /// cutting off whatever was playing. Main thread only.</summary>
        public static void Play(float[] samples, int sampleRate)
        {
            try
            {
                Stop();
                int frames = samples != null ? samples.Length / 2 : 0;
                if (frames <= 0 || sampleRate <= 0)
                {
                    return;
                }

                AudioSource source = EnsureSource();
                _clip = AudioClip.Create("SongsOfConquestAccess_SpatialVoice", frames, 2, sampleRate, false);
                ClipSamples.Set(_clip, samples);
                source.clip = _clip;
                source.time = 0f;
                source.Play();
            }
            catch (Exception exception)
            {
                SocAccessMod.Instance?.LogWarning("Failed to play the spatial voice: " + exception.Message);
            }
        }

        /// <summary>Stop the line playing, if any, and release its clip.</summary>
        public static void Stop()
        {
            if (_source != null)
            {
                _source.Stop();
                _source.clip = null;
            }

            if (_clip != null)
            {
                UnityEngine.Object.Destroy(_clip);
                _clip = null;
            }
        }

        public static void DisposeAll()
        {
            Stop();
            if (_gameObject != null)
            {
                UnityEngine.Object.Destroy(_gameObject);
                _gameObject = null;
            }

            _source = null;
        }

        private static AudioSource EnsureSource()
        {
            if (_source != null && _gameObject != null)
            {
                return _source;
            }

            _gameObject = new GameObject("SongsOfConquestAccess_SpatialVoice");
            _gameObject.hideFlags = HideFlags.HideInHierarchy;
            UnityEngine.Object.DontDestroyOnLoad(_gameObject);
            _source = _gameObject.AddComponent<AudioSource>();
            _source.loop = false;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.panStereo = 0f;
            _source.volume = 1f;
            _source.pitch = 1f;
            return _source;
        }
    }
}
