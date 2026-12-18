using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Audio.Synth;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Audio
{
    public enum CueCategory
    {
        Terrain,
        Overworld,
        Combat,

        /// <summary>Not a tile sound: the options draw it on the Audio tab rather than in the
        /// glossary, and the tile cues' master switch leaves it alone.</summary>
        Scanner
    }

    public sealed class CueDefinition
    {
        private readonly Func<CueSpec> _buildSpec;
        private CueSpec _defaultSpec;

        public CueDefinition(string key, CueCategory category, ModString name, CueSpec defaultSpec)
        {
            Key = key;
            Category = category;
            Name = name;
            _defaultSpec = defaultSpec;
        }

        /// <summary>A cue whose sound is built the first time it is asked for: a recorded one, whose
        /// length is only known once its file is read, and which is never read for a cue that never
        /// plays.</summary>
        public CueDefinition(string key, CueCategory category, ModString name, Func<CueSpec> buildSpec)
        {
            Key = key;
            Category = category;
            Name = name;
            _buildSpec = buildSpec;
        }

        public string Key { get; }

        public CueCategory Category { get; }

        public ModString Name { get; }

        /// <summary>Untuned spec; callers that mutate it must clone first.</summary>
        public CueSpec DefaultSpec
        {
            get
            {
                if (_defaultSpec == null && _buildSpec != null)
                {
                    _defaultSpec = _buildSpec();
                }

                return _defaultSpec;
            }
        }
    }

    /// <summary>
    /// The registry of every tile cue: key, category, localized name and default sound.
    /// Adding a cue is one entry here plus one ModString.
    /// </summary>
    public static class CueLibrary
    {
        // Ground, what stands or grows on it, and the weather over it: each a recorded sound, read
        // from sounds/tiles/<key>.wav.
        public const string TerrainGrass = "terrain_grass";
        public const string TerrainDirt = "terrain_dirt";
        public const string TerrainSand = "terrain_sand";
        public const string TerrainRoad = "terrain_road";
        public const string TerrainPaving = "terrain_paving";
        public const string TerrainBridge = "terrain_bridge";
        public const string TerrainWater = "terrain_water";
        public const string TerrainFishing = "terrain_fishing";
        public const string TerrainTrees = "terrain_trees";
        public const string TerrainBamboo = "terrain_bamboo";
        public const string TerrainBushes = "terrain_bushes";
        public const string TerrainMushrooms = "terrain_mushrooms";
        public const string TerrainMagic = "terrain_magic";
        public const string TerrainMountain = "terrain_mountain";
        public const string TerrainRocks = "terrain_rocks";
        public const string TerrainWall = "terrain_wall";
        public const string TerrainPalisade = "terrain_palisade";
        public const string TerrainRuins = "terrain_ruins";
        public const string TerrainStructures = "terrain_structures";
        public const string TerrainFarmland = "terrain_farmland";
        public const string TerrainStumps = "terrain_stumps";
        public const string TerrainExcavation = "terrain_excavation";
        public const string TerrainBodies = "terrain_bodies";
        public const string TerrainBones = "terrain_bones";
        public const string TerrainFire = "terrain_fire";
        public const string TerrainSnow = "terrain_snow";
        public const string TerrainFireflies = "terrain_fireflies";
        public const string TerrainFog = "terrain_fog";
        public const string TerrainLight = "terrain_light";
        public const string TerrainImpassable = "terrain_impassable";
        public const string ElevationUp = "elevation_up";
        public const string ElevationDown = "elevation_down";
        public const string EntityFriendly = "entity_friendly";
        public const string EntityEnemy = "entity_enemy";
        public const string MoveDenied = "move_denied";
        public const string SweepWielder = "sweep_wielder";
        public const string SweepSettlement = "sweep_settlement";
        public const string SweepResource = "sweep_resource";
        public const string SweepPickup = "sweep_pickup";
        public const string HexDanger = "hex_danger";
        public const string HexActive = "hex_active";
        public const string ScannerBeep = "scanner_beep";

        [ModOwned("the cue table, built once")]
        private static readonly List<CueDefinition> _allCues = BuildCues();
        private static readonly Dictionary<string, CueDefinition> _cuesByKey = BuildIndex(_allCues);

        /// <summary>Glossary order: grouped by category, terrain first.</summary>
        public static IReadOnlyList<CueDefinition> AllCues
        {
            get { return _allCues; }
        }

        public static CueDefinition GetCue(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            CueDefinition definition;
            return _cuesByKey.TryGetValue(key, out definition) ? definition : null;
        }

        public static ModString GetCategoryName(CueCategory category)
        {
            switch (category)
            {
                case CueCategory.Overworld:
                    return ModStrings.Audio.CategoryOverworld;
                case CueCategory.Combat:
                    return ModStrings.Audio.CategoryCombat;
                default:
                    return ModStrings.Audio.CategoryTerrain;
            }
        }

        /// <summary>Silence between one stinger and the next.</summary>
        public const float StackGapSeconds = 0.04f;

        /// <summary>How long after the ground the first stinger comes in, as Civilization V Access
        /// lays its stingers over its terrain beds.</summary>
        public const float StingerOffsetSeconds = 0.1f;

        /// <summary>How far the elevation tone glides for each level of height between two tiles.
        /// </summary>
        public const float GlideSemitonesPerStep = 3f;

        /// <summary>The most levels one glide spans: the map's eight heights.</summary>
        public const int MaxGlideSteps = 8;

        /// <summary>A recorded sound at the default cue volume plays at the level it was recorded
        /// at; the synthesised cues were tuned at full scale under that same default.</summary>
        private const float SampleGain = 100f / ModSettings.CueVolumeDefault;

        /// <summary>The recordings play at half their recorded level, so the ground sits under the
        /// stingers and the elevation glide, which keep their own level.</summary>
        private const float RecordingLevel = 0.5f;

        /// <summary>The scanner beep is a quiet recording; this lifts its peak to the stingers'.</summary>
        private const float ScannerBeepLevel = 1.5f;

        /// <summary>
        /// Plays the cue flat and centred with the user's live settings applied. The clip
        /// cache is keyed on the cue key alone, so every setter that changes a cue must
        /// call <see cref="SynthCuePlayer.InvalidateCache"/> for it.
        /// </summary>
        public static void PlayCue(string key)
        {
            PlayCue(key, 0f, 0f);
        }

        /// <summary>Extra semitones stack on the user's pitch setting.</summary>
        public static void PlayCue(string key, float extraSemitones)
        {
            PlayCue(key, extraSemitones, 0f);
        }

        public static void PlayCue(string key, float extraSemitones, float delaySeconds)
        {
            PlayCue(key, extraSemitones, delaySeconds, 0f, 1f, 0);
        }

        /// <summary>Directional play: pan is absolute, gain multiplies the user's volume setting.
        /// <paramref name="glideSteps"/> widens a gliding cue to span that many levels of height.
        /// </summary>
        public static void PlayCue(string key, float extraSemitones, float delaySeconds, float panOffset, float gainScale, int glideSteps)
        {
            if (IsSilenced(key))
            {
                return;
            }

            CueSpec spec = GetEffectiveSpec(key);
            if (spec == null)
            {
                return;
            }

            string cacheKey = key;
            if (glideSteps > 1)
            {
                int steps = Math.Min(glideSteps, MaxGlideSteps);
                spec = WithGlideSteps(spec, steps);
                cacheKey = key + SynthCuePlayer.VariantSeparator + steps;
            }

            SynthCuePlayer.Play(
                cacheKey,
                spec,
                panOffset,
                ModSettings.GetCueVolume(key) / 100f * gainScale,
                ModSettings.GetCuePitchSemitones(key) + extraSemitones,
                delaySeconds);
        }

        /// <summary>The spec with its glide spanning <paramref name="steps"/> levels: the default
        /// spec glides one.</summary>
        private static CueSpec WithGlideSteps(CueSpec spec, int steps)
        {
            CueSpec wide = spec.Clone();
            for (int i = 0; i < wide.Segments.Count; i++)
            {
                if (wide.Segments[i] != null && wide.Segments[i].Waveform == CueWaveform.Glide)
                {
                    wide.Segments[i].GlideSemitones *= steps;
                }
            }

            return wide;
        }

        /// <summary>
        /// Plays the cue for the audio glossary: the user's volume, pitch and duration applied, but
        /// neither the cue's own enabled flag nor the master switch consulted. A player listening to
        /// a cue in the glossary is deciding whether to turn it on, so a silenced cue still has to be
        /// audible there.
        /// </summary>
        public static void PreviewCue(string key)
        {
            CueSpec spec = GetEffectiveSpec(key);
            if (spec == null)
            {
                return;
            }

            SynthCuePlayer.Play(
                key,
                spec,
                0f,
                ModSettings.GetCueVolume(key) / 100f,
                ModSettings.GetCuePitchSemitones(key),
                0f);
        }

        /// <summary>
        /// Plays a tile-cue stack: the ground layer at once, the stingers after it one by one
        /// (<see cref="ComputeDelaySeconds"/>).
        /// </summary>
        public static void PlayCues(IReadOnlyList<TileCue> cues)
        {
            PlayCues(cues, 0f, 1f, 0f);
        }

        /// <summary>
        /// Plays the stack with a direction encoded on top of it: <paramref name="semitoneOffset"/>
        /// adds to each cue's own pitch offset and <paramref name="gainScale"/> multiplies the
        /// user's per-cue volume. Delays are unaffected.
        /// </summary>
        public static void PlayCues(IReadOnlyList<TileCue> cues, float panOffset, float gainScale, float semitoneOffset)
        {
            if (cues == null)
            {
                return;
            }

            float[] delays = ComputeDelaySeconds(cues, GetAudibleDurationSeconds);
            for (int i = 0; i < cues.Count; i++)
            {
                PlayCue(cues[i].Key, cues[i].Semitones + semitoneOffset, delays[i], panOffset, gainScale, cues[i].GlideSteps);
            }
        }

        /// <summary>
        /// Pure delay planning; the duration lookup returns 0 for cues that will not sound. The
        /// ground layer starts at once. The stingers start <see cref="StingerOffsetSeconds"/> after
        /// it, or at once when nothing in the stack is ground, and each waits for the one before to
        /// finish; a silenced stinger takes no room.
        /// </summary>
        public static float[] ComputeDelaySeconds(IReadOnlyList<TileCue> cues, Func<string, float> durationSeconds)
        {
            float[] delays = new float[cues.Count];
            float next = 0f;
            for (int i = 0; i < cues.Count; i++)
            {
                if (!cues[i].IsStinger && durationSeconds(cues[i].Key) > 0f)
                {
                    next = StingerOffsetSeconds;
                    break;
                }
            }

            for (int i = 0; i < cues.Count; i++)
            {
                if (!cues[i].IsStinger)
                {
                    continue;
                }

                delays[i] = next;
                float duration = durationSeconds(cues[i].Key);
                if (duration > 0f)
                {
                    next += duration + StackGapSeconds;
                }
            }

            return delays;
        }

        /// <summary>
        /// How long the whole stack sounds, for callers that must not start another
        /// stack on top of it. Pure; the live lookup is <see cref="GetStackDurationSeconds"/>.
        /// </summary>
        public static float ComputeStackDurationSeconds(IReadOnlyList<TileCue> cues, Func<string, float> durationSeconds)
        {
            if (cues == null || cues.Count == 0)
            {
                return 0f;
            }

            float[] delays = ComputeDelaySeconds(cues, durationSeconds);
            float end = 0f;
            for (int i = 0; i < cues.Count; i++)
            {
                float finish = delays[i] + durationSeconds(cues[i].Key);
                if (finish > end)
                {
                    end = finish;
                }
            }

            return end;
        }

        /// <summary>Whether the player has turned this cue off, or turned the tile sounds off and
        /// this is one of them.</summary>
        private static bool IsSilenced(string key)
        {
            CueDefinition cue = GetCue(key);
            bool isTileSound = cue == null || cue.Category != CueCategory.Scanner;
            return (isTileSound && !ModSettings.TileCuesEnabled) || !ModSettings.GetCueEnabled(key);
        }

        public static float GetStackDurationSeconds(IReadOnlyList<TileCue> cues)
        {
            return ComputeStackDurationSeconds(cues, GetAudibleDurationSeconds);
        }

        /// <summary>Zero for cues the user has silenced, so they take no room in a schedule.</summary>
        public static float GetAudibleDurationSeconds(string key)
        {
            if (IsSilenced(key))
            {
                return 0f;
            }

            CueSpec spec = GetEffectiveSpec(key);
            if (spec == null)
            {
                return 0f;
            }

            float endMs = 0f;
            for (int i = 0; i < spec.Segments.Count; i++)
            {
                float segmentEnd = spec.Segments[i].StartMs + spec.Segments[i].DurationMs;
                if (segmentEnd > endMs)
                {
                    endMs = segmentEnd;
                }
            }

            return endMs / 1000f;
        }

        /// <summary>Default spec with the duration setting applied; volume and pitch are render offsets.</summary>
        public static CueSpec GetEffectiveSpec(string key)
        {
            return GetEffectiveSpec(key, ModSettings.GetCueDurationScale(key));
        }

        /// <summary>
        /// At the default scale the shared default spec is returned as it is: every cue play would
        /// otherwise clone the spec and each of its segments. Nothing mutates what this returns -
        /// the renderer and the clip cache only read it - so the shared instance is safe. A caller
        /// that wants to edit a spec must clone it.
        /// </summary>
        public static CueSpec GetEffectiveSpec(string key, int durationScale)
        {
            CueDefinition definition = GetCue(key);
            if (definition == null || definition.DefaultSpec == null)
            {
                return null;
            }

            float scale = durationScale / 100f;
            if (scale <= 0f || scale == 1f)
            {
                return definition.DefaultSpec;
            }

            CueSpec spec = definition.DefaultSpec.Clone();
            for (int i = 0; i < spec.Segments.Count; i++)
            {
                CueSegment segment = spec.Segments[i];
                if (segment == null)
                {
                    continue;
                }

                segment.StartMs = segment.StartMs * scale;
                // A recording can be cut short but not drawn out: past its end there is nothing to
                // play, and the fade would land on silence after a click.
                segment.DurationMs = segment.Waveform == CueWaveform.Sample
                    ? Math.Min(segment.DurationMs, segment.DurationMs * scale)
                    : segment.DurationMs * scale;
            }

            return spec;
        }

        private static List<CueDefinition> BuildCues()
        {
            List<CueDefinition> cues = new List<CueDefinition>();

            AddSample(cues, TerrainGrass, ModStrings.Audio.TerrainGrass);
            AddSample(cues, TerrainDirt, ModStrings.Audio.TerrainDirt);
            AddSample(cues, TerrainSand, ModStrings.Audio.TerrainSand);
            AddSample(cues, TerrainRoad, ModStrings.Audio.TerrainRoad);
            AddSample(cues, TerrainPaving, ModStrings.Audio.TerrainPaving);
            AddSample(cues, TerrainBridge, ModStrings.Audio.TerrainBridge);
            AddSample(cues, TerrainWater, ModStrings.Audio.TerrainWater);
            AddSample(cues, TerrainFishing, ModStrings.Audio.TerrainFishing);
            AddSample(cues, TerrainTrees, ModStrings.Audio.TerrainTrees);
            AddSample(cues, TerrainBamboo, ModStrings.Audio.TerrainBamboo);
            AddSample(cues, TerrainBushes, ModStrings.Audio.TerrainBushes);
            AddSample(cues, TerrainMushrooms, ModStrings.Audio.TerrainMushrooms);
            AddSample(cues, TerrainMagic, ModStrings.Audio.TerrainMagic);
            AddSample(cues, TerrainMountain, ModStrings.Audio.TerrainMountain);
            AddSample(cues, TerrainRocks, ModStrings.Audio.TerrainRocks);
            AddSample(cues, TerrainWall, ModStrings.Audio.TerrainWall);
            AddSample(cues, TerrainPalisade, ModStrings.Audio.TerrainPalisade);
            AddSample(cues, TerrainRuins, ModStrings.Audio.TerrainRuins);
            AddSample(cues, TerrainStructures, ModStrings.Audio.TerrainStructures);
            AddSample(cues, TerrainFarmland, ModStrings.Audio.TerrainFarmland);
            AddSample(cues, TerrainStumps, ModStrings.Audio.TerrainStumps);
            AddSample(cues, TerrainExcavation, ModStrings.Audio.TerrainExcavation);
            AddSample(cues, TerrainBodies, ModStrings.Audio.TerrainBodies);
            AddSample(cues, TerrainBones, ModStrings.Audio.TerrainBones);
            AddSample(cues, TerrainFire, ModStrings.Audio.TerrainFire);
            AddSample(cues, TerrainSnow, ModStrings.Audio.TerrainSnow);
            AddSample(cues, TerrainFireflies, ModStrings.Audio.TerrainFireflies);
            // Laid under a tile out of sight as well as over a fog brush, so at half its level, as
            // Civilization V Access lays its own fog under the terrain.
            AddSample(cues, TerrainFog, ModStrings.Audio.TerrainFog, 0.5f);
            AddSample(cues, TerrainLight, ModStrings.Audio.TerrainLight);
            AddSample(cues, TerrainImpassable, ModStrings.Audio.TerrainImpassable);

            // The slope from the tile the cursor left: a soft tone gliding up or down 0.25 s, one
            // step of GlideSemitonesPerStep for each level, from C5. Its peak sits about 8 dB under
            // full scale at the default volume, under the ground it plays over.
            cues.Add(new CueDefinition(
                ElevationUp,
                CueCategory.Terrain,
                ModStrings.Audio.ElevationUp,
                GlideSpec(ElevationUp, GlideSemitonesPerStep)));
            cues.Add(new CueDefinition(
                ElevationDown,
                CueCategory.Terrain,
                ModStrings.Audio.ElevationDown,
                GlideSpec(ElevationDown, -GlideSemitonesPerStep)));

            // Affiliation is one sound language: these also mark troops on the battlefield, so
            // they keep the context-free names "Ally" and "Enemy".
            cues.Add(new CueDefinition(
                EntityFriendly,
                CueCategory.Overworld,
                ModStrings.Audio.EntityFriendly,
                Spec(EntityFriendly, Tone(CueWaveform.Sine, 392f, 0f, 45f, 4f, 18f))));
            cues.Add(new CueDefinition(
                EntityEnemy,
                CueCategory.Overworld,
                ModStrings.Audio.EntityEnemy,
                Spec(
                    EntityEnemy,
                    Tone(CueWaveform.Triangle, 294f, 0f, 30f, 4f, 12f),
                    Tone(CueWaveform.Triangle, 294f, 40f, 30f, 4f, 12f))));
            // The wielder stinger, a low rising triangle horn over the ground the wielder stands on,
            // and followed by the affiliation marker, so it avoids the affiliation timbres.
            cues.Add(new CueDefinition(
                SweepWielder,
                CueCategory.Overworld,
                ModStrings.Audio.SweepWielder,
                Spec(
                    SweepWielder,
                    Tone(CueWaveform.Triangle, 262f, 0f, 30f, 4f, 10f),
                    Tone(CueWaveform.Triangle, 349f, 30f, 35f, 4f, 14f))));
            // A settlement, a resource deposit and a pickup are what their tile sounds like, and
            // the sweep pings them with the same recordings.
            AddSample(cues, SweepSettlement, ModStrings.Audio.SweepSettlement, CueCategory.Overworld, 1f);
            AddSample(cues, SweepResource, ModStrings.Audio.SweepResource, CueCategory.Overworld, 1f);
            AddSample(cues, SweepPickup, ModStrings.Audio.SweepPickup, CueCategory.Overworld, 1f);

            cues.Add(new CueDefinition(
                MoveDenied,
                CueCategory.Overworld,
                ModStrings.Audio.MoveDenied,
                Spec(
                    MoveDenied,
                    Tone(CueWaveform.Sine, 180f, 0f, 35f, 4f, 8f),
                    Tone(CueWaveform.Sine, 120f, 35f, 35f, 4f, 20f))));

            // A falling tritone: the one dissonant interval in the set, so danger never reads
            // as a variant of another cue. Dropped a tritone rather than an octave: at 200 Hz a
            // 30 ms note is six cycles and clicks.
            cues.Add(new CueDefinition(
                HexDanger,
                CueCategory.Combat,
                ModStrings.Audio.HexDanger,
                Spec(
                    HexDanger,
                    Tone(CueWaveform.Triangle, 400f, 0f, 35f, 4f, 12f),
                    Tone(CueWaveform.Triangle, 283f, 40f, 35f, 4f, 12f))));
            // B4: a major third over the ally and a major sixth over the enemy, so the acting
            // troop's stack fuses instead of beating (A4 over G4 beat at 48 Hz).
            cues.Add(new CueDefinition(
                HexActive,
                CueCategory.Combat,
                ModStrings.Audio.HexActive,
                Spec(
                    HexActive,
                    Tone(CueWaveform.Sine, 494f, 0f, 30f, 4f, 12f),
                    Tone(CueWaveform.Sine, 494f, 40f, 30f, 4f, 12f))));

            // The scanner's one sound, on the map and the battlefield alike: a short tone, from the
            // Civilization V accessibility mod, panned and pitched toward the result.
            cues.Add(new CueDefinition(
                ScannerBeep,
                CueCategory.Scanner,
                ModStrings.Audio.ScannerBeep,
                () => SampleSpec(ScannerBeep, ScannerBeepLevel)));

            return cues;
        }

        /// <summary>The name of a recorded cue's file in the sample folder: its key.</summary>
        public static string SampleFileName(string key)
        {
            return key + ".wav";
        }

        private static void AddSample(List<CueDefinition> cues, string key, ModString name, float gain = 1f)
        {
            AddSample(cues, key, name, CueCategory.Terrain, gain);
        }

        private static void AddSample(List<CueDefinition> cues, string key, ModString name, CueCategory category, float gain)
        {
            cues.Add(new CueDefinition(key, category, name, () => SampleSpec(key, RecordingLevel * gain)));
        }

        /// <summary>The whole recording, faded in over a millisecond and out over the last eight so
        /// the duration setting can cut it short without a click. A file that cannot be read is an
        /// empty spec, which plays nothing and takes no room among the stingers.</summary>
        private static CueSpec SampleSpec(string key, float gain)
        {
            CueSpec spec = new CueSpec(key, 1f);
            string file = SampleFileName(key);
            SampleBank.Sample sample = SampleBank.Get(file);
            if (sample == null)
            {
                return spec;
            }

            CueSegment segment = Tone(CueWaveform.Sample, 0f, 0f, sample.DurationMs, 1f, 8f);
            segment.SampleFile = file;
            segment.Gain = SampleGain * gain;
            spec.Segments.Add(segment);
            return spec;
        }

        private static CueSpec GlideSpec(string key, float semitones)
        {
            CueSegment segment = Tone(CueWaveform.Glide, 523.25f, 0f, 250f, 8f, 50f);
            segment.GlideSemitones = semitones;
            segment.Gain = 0.4f * SampleGain;
            return Spec(key, segment);
        }

        private static Dictionary<string, CueDefinition> BuildIndex(List<CueDefinition> cues)
        {
            Dictionary<string, CueDefinition> index = new Dictionary<string, CueDefinition>();
            for (int i = 0; i < cues.Count; i++)
            {
                index[cues[i].Key] = cues[i];
            }

            return index;
        }

        private static CueSpec Spec(string name, params CueSegment[] segments)
        {
            CueSpec spec = new CueSpec(name, 1f);
            for (int i = 0; i < segments.Length; i++)
            {
                spec.Segments.Add(segments[i]);
            }

            return spec;
        }

        private static CueSegment Tone(
            CueWaveform waveform,
            float frequencyHz,
            float startMs,
            float durationMs,
            float attackMs,
            float releaseMs)
        {
            CueSegment segment = new CueSegment();
            segment.Waveform = waveform;
            segment.FrequencyHz = frequencyHz;
            segment.StartMs = startMs;
            segment.DurationMs = durationMs;
            segment.AttackMs = attackMs;
            segment.ReleaseMs = releaseMs;
            return segment;
        }

        private static CueSegment Band(
            float frequencyHz,
            float noiseQ,
            float startMs,
            float durationMs,
            float attackMs,
            float releaseMs)
        {
            CueSegment segment = Tone(CueWaveform.Noise, frequencyHz, startMs, durationMs, attackMs, releaseMs);
            segment.NoiseQ = noiseQ;
            return segment;
        }
    }
}
