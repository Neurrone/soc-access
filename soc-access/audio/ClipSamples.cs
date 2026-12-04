using System;
using UnityEngine;

namespace SongsOfConquestAccess.Audio
{
    /// <summary>
    /// <c>AudioClip.SetData(float[], int)</c>, bound by signature: Unity 6 added an overload taking
    /// <c>ReadOnlySpan</c>, a type net472 does not have, so a plain call does not compile.
    /// </summary>
    public static class ClipSamples
    {
        private static readonly Func<AudioClip, float[], int, bool> SetData =
            (Func<AudioClip, float[], int, bool>)Delegate.CreateDelegate(
                typeof(Func<AudioClip, float[], int, bool>),
                typeof(AudioClip).GetMethod("SetData", new[] { typeof(float[]), typeof(int) }));

        public static void Set(AudioClip clip, float[] samples)
        {
            SetData(clip, samples, 0);
        }
    }
}
