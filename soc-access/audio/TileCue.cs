namespace SongsOfConquestAccess.Audio
{
    /// <summary>
    /// A cue key plus a pitch offset applied on top of the cue's user pitch setting.
    ///
    /// A tile sounds in two layers. What the tile IS - its ground, what grows or stands on it,
    /// the weather over it - plays at once and together. What is going on there - the slope from
    /// the tile before, a wielder, whose it is, a warning - are stingers: they come in a moment
    /// after (<see cref="CueLibrary.StingerOffsetSeconds"/>) and one after another, so each is heard
    /// over the ground rather than through it.
    /// </summary>
    public readonly struct TileCue
    {
        public TileCue(string key, float semitones)
            : this(key, semitones, false, 0)
        {
        }

        public TileCue(string key, float semitones, bool isStinger, int glideSteps = 0)
        {
            Key = key;
            Semitones = semitones;
            IsStinger = isStinger;
            GlideSteps = glideSteps;
        }

        /// <summary>A stinger in the given cue: a moment after the ground and after the stinger
        /// before it.</summary>
        public static TileCue Stinger(string key)
        {
            return new TileCue(key, 0f, true, 0);
        }

        public string Key { get; }

        public float Semitones { get; }

        /// <summary>Plays after the ground layer and after the stinger before it, rather than at once.
        /// </summary>
        public bool IsStinger { get; }

        /// <summary>For a gliding cue, how many levels of height the glide spans; 0 for any other.
        /// </summary>
        public int GlideSteps { get; }
    }
}
