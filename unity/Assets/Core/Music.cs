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
    }

    /// <summary>What the music is doing at one moment.</summary>
    public struct MusicState
    {
        public float Time;
        public double Beat;
        /// <summary>1 on the beat, falling towards 0 before the next.</summary>
        public float Pulse;
        public float Intensity, Hue;
        /// <summary>The avatar's main and second colours.</summary>
        public float AvatarHue, AvatarAccentHue;
        public Section Section;
    }

    public sealed class TrackTimeline
    {
        private const float BlendSeconds = 1.5f, AvatarWander = 0.035f;
        private readonly Track _track;

        public TrackTimeline(Track track)
        {
            if (track == null) throw new ArgumentNullException(nameof(track));
            if (!(track.bpm > 0)) throw new ArgumentException("A track needs a tempo.");
            if (track.sections == null || track.sections.Length == 0) throw new ArgumentException("A track needs at least one section.");
            for (int i = 1; i < track.sections.Length; i++)
                if (track.sections[i].start <= track.sections[i - 1].start) throw new ArgumentException("Sections must be in time order.");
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
            float avatarHue = Maths.LerpHue(before.avatarHue, now.avatarHue, blend) + AvatarWander * (float)Math.Sin(time * 0.23f);
            return new MusicState
            {
                Time = time,
                Beat = beat,
                Pulse = (float)Math.Exp(-4.5 * phase),
                Intensity = Maths.Lerp(before.intensity, now.intensity, blend),
                Hue = Maths.LerpHue(before.hue, now.hue, blend),
                AvatarHue = Maths.Wrap(avatarHue),
                AvatarAccentHue = Maths.Wrap(avatarHue + Maths.Lerp(before.avatarAccent, now.avatarAccent, blend)),
                Section = now
            };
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
