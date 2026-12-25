using System;

namespace ProjectAwesome.Core
{
    /// <summary>Track analysis, stored as plain JSON. Field names are the file format.</summary>
    [Serializable]
    public sealed class Track
    {
        public string title;
        public string file;
        public float bpm;
        /// <summary>Time of any one beat. The beats form an even grid through it.</summary>
        public float beatAt;
        public float startAt;
        public float endAt;
        public Section[] sections;
        /// <summary>When the avatar turns to petals and back, in time order. Without any, it stays light.</summary>
        public PetalCue[] petals;
        /// <summary>What else the room offers and when, in time order. Without any, only the laser figure.</summary>
        public SceneCue[] scenes;
        /// <summary>When sparks gather on the avatar before it catches fire, in time order.</summary>
        public KindleCue[] kindles;
        /// <summary>The exact moments when something happens all at once.</summary>
        public Moment[] moments;
        /// <summary>What free mode offers with this track, as one scene. Without it, painting, fireworks and the laser figure.</summary>
        public SceneCue[] free;
        /// <summary>The picture that stands for it when choosing a song: "flower", "flame" or "wave".</summary>
        public string emblem;
    }

    /// <summary>From this moment, move towards these amounts of petals.</summary>
    [Serializable]
    public sealed class PetalCue
    {
        /// <summary>In seconds.</summary>
        public float at;
        /// <summary>How many seconds to take. With 0, the person's own movement sets the pace.</summary>
        public float over;
        /// <summary>How much of the avatar is petals, from 0 to 1. The rest is light.</summary>
        public float body;
        /// <summary>The share of the other petals that drift about the room, from 0 to 1.</summary>
        public float air;
        /// <summary>
        /// When the laser figure bursts into petals, in seconds. The avatar hurries, if it must, to be whole by then.
        /// With 0, the figure goes as soon as the avatar is whole.
        /// </summary>
        public float burst;
    }

    /// <summary>Sparks gather on the avatar from one moment until another, when it catches fire. The scenes light the fire itself.</summary>
    [Serializable]
    public sealed class KindleCue
    {
        /// <summary>In seconds.</summary>
        public float at, fire;
    }

    [Serializable]
    public sealed class Section
    {
        public string name;
        public float start;
        /// <summary>Whether the voice is prominent.</summary>
        public bool voice;
        /// <summary>How full the visuals may be, from 0 to 1.</summary>
        public float intensity;
        /// <summary>Main colour, from 0 to 1 around the colour wheel.</summary>
        public float hue;
        /// <summary>The avatar's colour, on the same wheel. Kept well away from hue, so the two never blend together.</summary>
        public float avatarHue;
        /// <summary>From avatarHue to the avatar's second colour, which moving parts turn towards. Either way round.</summary>
        public float avatarAccent;
        /// <summary>
        /// The colour of the petals, and the step to their second one. They take the colours of whatever they are about to
        /// become, from the first loose petal until the last has gone, so these may only change while few are about.
        /// </summary>
        public float petalHue, petalAccent;
        /// <summary>From 0 for petals in full colour to 1 for pale ones, whose second colour is nearly white.</summary>
        public float petalPale;
        /// <summary>The time of day at the start, for a track with the sea. It moves steadily towards that of the next section.</summary>
        public float hour;
    }

    /// <summary>What the music is doing at one moment.</summary>
    public struct MusicState
    {
        public float Time;
        public double Beat;
        /// <summary>1 on the beat, falling towards 0 before the next.</summary>
        public float Pulse;
        public float Intensity, Hue;
        /// <summary>The avatar's main and second colours while it is light.</summary>
        public float AvatarHue, AvatarAccentHue;
        /// <summary>The main and second colours of the petals, on the avatar and in the air.</summary>
        public float PetalHue, PetalAccentHue;
        /// <summary>How pale they are, 0 to 1.</summary>
        public float PetalPale;
        public Section Section;
        /// <summary>How much of the avatar should be petals now, and how much it is heading for.</summary>
        public float Petals, PetalGoal;
        /// <summary>The share of the other petals that should be drifting about the room.</summary>
        public float PetalAir;
        /// <summary>Seconds until the laser figure should burst into petals, less than 0 afterwards. Null when the music does not say.</summary>
        public float? BurstIn;
        /// <summary>Seconds until the avatar should catch fire, once sparks have begun to gather, and less than 0 afterwards. Null when none have.</summary>
        public float? FireIn;
        /// <summary>How long they take to gather, in all.</summary>
        public float FireOver;
        /// <summary>How long a beat lasts.</summary>
        public float BeatSeconds;
        /// <summary>What the room offers now. Null when the track does not say.</summary>
        public SceneCue Scene;
        /// <summary>The time of day over the sea, from 0 to 24.</summary>
        public float Hour;
    }

    public sealed class TrackTimeline
    {
        private const float BlendSeconds = 1.5f, AvatarWander = 0.035f;
        private readonly Track _track;
        private readonly PetalCue[] _cues;
        private readonly SceneCue[] _scenes;
        private readonly KindleCue[] _kindles;

        public TrackTimeline(Track track)
        {
            if (track == null) throw new ArgumentNullException(nameof(track));
            if (!(track.bpm > 0)) throw new ArgumentException("A track needs a tempo.");
            if (track.sections == null || track.sections.Length == 0) throw new ArgumentException("A track needs at least one section.");
            for (int i = 1; i < track.sections.Length; i++)
                if (track.sections[i].start <= track.sections[i - 1].start) throw new ArgumentException("Sections must be in time order.");
            _cues = track.petals ?? Array.Empty<PetalCue>();
            for (int i = 1; i < _cues.Length; i++)
                if (_cues[i].at < _cues[i - 1].at + _cues[i - 1].over || _cues[i].at <= _cues[i - 1].at)
                    throw new ArgumentException("Petal cues must be in time order, each ending before the next begins.");
            for (int i = 0; i < _cues.Length; i++)
                if (_cues[i].burst != 0 && (_cues[i].burst < _cues[i].at + _cues[i].over || (i + 1 < _cues.Length && _cues[i].burst >= _cues[i + 1].at)))
                    throw new ArgumentException("A burst must come after its petals have been called, and before the next cue.");
            _scenes = track.scenes ?? Array.Empty<SceneCue>();
            for (int i = 1; i < _scenes.Length; i++)
                if (_scenes[i].at <= _scenes[i - 1].at) throw new ArgumentException("Scenes must be in time order.");
            _kindles = track.kindles ?? Array.Empty<KindleCue>();
            for (int i = 0; i < _kindles.Length; i++)
                if (_kindles[i].fire <= _kindles[i].at || (i > 0 && _kindles[i].at <= _kindles[i - 1].fire))
                    throw new ArgumentException("Sparks must begin to gather before the fire comes, and after the one before.");
            _track = track;
        }

        public MusicState At(float time)
        {
            double beat = (time - _track.beatAt) * _track.bpm / 60.0;
            float phase = (float)(beat - Math.Floor(beat));
            int i = 0;
            while (i + 1 < _track.sections.Length && time >= _track.sections[i + 1].start) i++;
            var now = _track.sections[i];
            var before = i > 0 ? _track.sections[i - 1] : now;
            float blend = Maths.Smooth((time - now.start) / BlendSeconds);
            // Wanders slowly, in its own time and not the figure's.
            float wander = AvatarWander * (float)Math.Sin(time * 0.23f);
            float avatarHue = Maths.LerpHue(before.avatarHue, now.avatarHue, blend) + wander;
            float petalHue = Maths.LerpHue(before.petalHue, now.petalHue, blend) + wander;
            var next = i + 1 < _track.sections.Length ? _track.sections[i + 1] : now;
            float through = next.start > now.start ? Math.Clamp((time - now.start) / (next.start - now.start), 0, 1) : 0;
            var (petals, petalGoal, air, burstIn) = PetalsAt(time);
            KindleCue kindle = null;
            foreach (var k in _kindles) if (time >= k.at) kindle = k;
            return new MusicState
            {
                Time = time,
                Beat = beat,
                Pulse = (float)Math.Exp(-4.5 * phase),
                Intensity = Maths.Lerp(before.intensity, now.intensity, blend),
                Hue = Maths.LerpHue(before.hue, now.hue, blend),
                AvatarHue = Maths.Wrap(avatarHue),
                AvatarAccentHue = Maths.Wrap(avatarHue + Maths.Lerp(before.avatarAccent, now.avatarAccent, blend)),
                PetalHue = Maths.Wrap(petalHue),
                PetalAccentHue = Maths.Wrap(petalHue + Maths.Lerp(before.petalAccent, now.petalAccent, blend)),
                PetalPale = Maths.Lerp(before.petalPale, now.petalPale, blend),
                Section = now,
                Petals = petals,
                PetalGoal = petalGoal,
                PetalAir = air,
                BurstIn = burstIn,
                FireIn = kindle?.fire - time,
                FireOver = kindle != null ? kindle.fire - kindle.at : 0,
                BeatSeconds = 60 / _track.bpm,
                Scene = SceneAt(time),
                Hour = Maths.Lerp(now.hour, next.hour, through)
            };
        }

        private SceneCue SceneAt(float time)
        {
            SceneCue now = null;
            foreach (var s in _scenes) if (time >= s.at) now = s;
            return now;
        }

        private (float body, float goal, float air, float? burstIn) PetalsAt(float time)
        {
            int i = -1;
            while (i + 1 < _cues.Length && time >= _cues[i + 1].at) i++;
            if (i < 0) return (0, 0, 0, null);
            var now = _cues[i];
            float t = now.over > 0 ? Math.Min(1, (time - now.at) / now.over) : 1;
            float bodyBefore = i > 0 ? _cues[i - 1].body : 0, airBefore = i > 0 ? _cues[i - 1].air : 0;
            return (Maths.Lerp(bodyBefore, now.body, t), now.body, Maths.Lerp(airBefore, now.air, t),
                now.burst > 0 ? now.burst - time : (float?)null);
        }
    }

    /// <summary>
    /// Playback position arrives in steps, because sound is processed in blocks. This runs smoothly between
    /// them, and jumps only when the position really has moved, such as when seeking.
    /// </summary>
    public sealed class SmoothClock
    {
        private const float JumpSeconds = 0.12f;
        public float Time { get; private set; }
        public void Reset(float time) => Time = time;

        public float Update(float reported, float dt, bool playing)
        {
            if (!playing) return Time;
            Time += dt;
            float error = reported - Time;
            if (Math.Abs(error) > JumpSeconds) Time = reported;
            else Time += error * Maths.Follow(dt, 0.5f);
            return Time;
        }
    }
}
