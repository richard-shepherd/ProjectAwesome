using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// Sets the avatar on fire. It remembers where every part of the body has been, and how hotly it burnt there, so that
    /// each flame can go on rising from the place where it began and moving limbs trail fire behind them. Crossing the
    /// arms and holding them there lights it, with flames building at the chest first, and doing it again puts it out.
    /// </summary>
    public sealed class AvatarFire
    {
        // To be tuned by trying it. Metres and seconds.
        public const int Samples = 160;
        public const float Step = 1 / 60f;
        private const float HoldSeconds = 0.8f, CrossedBy = 0.10f, SureEnough = 0.6f, Chest = 1.2f;
        private const float SpreadSpeed = 1.9f, MusicSpreadSpeed = 6, DieSeconds = 0.7f, FlareSeconds = 0.9f, HintReach = 0.42f, Furthest = 3;

        private readonly Vector4[] _history = new Vector4[Samples * AvatarShape.JointCount];
        private readonly float[] _burn = new float[AvatarShape.JointCount];
        private float _sinceSample, _held, _reach, _flare, _quiet = 100;
        private bool _mustRelease, _music, _byMusic;

        /// <summary>For each sample in turn, every joint: x, y, how hotly it burns, and how lively it is.</summary>
        public Vector4[] History => _history;
        /// <summary>Which sample is the newest, and how long ago it was taken.</summary>
        public int Newest { get; private set; }
        public float SinceNewest => _sinceSample;
        /// <summary>Whether it is alight, or being lit.</summary>
        public bool Alight { get; private set; }
        /// <summary>Whether there are any flames to draw, including the last ones dying away.</summary>
        public bool Visible => _quiet < Samples * Step;
        /// <summary>How much of the body burns, 0 to 1.</summary>
        public float Share { get; private set; }

        public void Toggle()
        {
            Alight = !Alight;
            _byMusic = false;
            if (Alight) { _reach = Math.Max(_reach, 0.1f); _flare = 1; }
        }

        /// <summary>
        /// The music lights it or puts it out, but only at the moment when the music changes. In between, the person can
        /// do the opposite. It spreads faster then, because it has to arrive on the beat.
        /// </summary>
        /// <param name="kindled">Whether the body is already glowing all over. Then it all catches at once.</param>
        public void Follow(bool music, bool kindled = false)
        {
            if (music == _music) return;
            _music = music;
            if (Alight != music) Toggle(); else if (music) _flare = 1;
            _byMusic = music;
            if (music && kindled) _reach = Furthest;
        }

        public void Update(AvatarShape body, float dt)
        {
            if (dt <= 0) return;
            bool crossed = Crossed(body);
            if (!crossed) _mustRelease = false;
            _held = Math.Clamp(_held + (crossed && !_mustRelease ? dt : -2 * dt), 0, HoldSeconds);
            if (_held >= HoldSeconds) { _held = 0; _mustRelease = true; Toggle(); }

            // It spreads from the chest to the hands and feet.
            _reach = Alight ? Math.Min(Furthest, _reach + (_byMusic ? MusicSpreadSpeed : SpreadSpeed) * dt) : 0;
            _flare = Math.Max(0, _flare - dt / FlareSeconds);
            var chest = new Vector2((body.Places[(int)Joint.LeftShoulder].X + body.Places[(int)Joint.RightShoulder].X) / 2, Chest);
            float hint = Alight ? 0 : HintReach * _held / HoldSeconds, total = 0;
            for (int i = 0; i < _burn.Length; i++)
            {
                float away = Vector2.Distance(body.Places[i], chest);
                float wanted = Math.Max(Maths.Smooth((_reach - away) / 0.3f), 0.8f * Maths.Smooth((hint - away + 0.1f) / 0.2f));
                _burn[i] += (wanted - _burn[i]) * Maths.Follow(dt, wanted > _burn[i] ? 0.08f : DieSeconds / 2);
                if (_burn[i] < 0.01f && wanted <= 0) _burn[i] = 0;
                total += _burn[i];
            }
            Share = total / _burn.Length;
            _quiet = total > 0 && body.Visible ? 0 : _quiet + dt;

            _sinceSample += dt;
            while (_sinceSample >= Step)
            {
                _sinceSample -= Step;
                Newest = (Newest + 1) % Samples;
                for (int i = 0; i < _burn.Length; i++)
                    _history[Newest * AvatarShape.JointCount + i] = new Vector4(body.Places[i], _burn[i] * body.Strengths[i], Math.Max(body.Energies[i], _flare));
            }
        }

        /// <summary>The wrists have passed each other, in front of the body.</summary>
        private static bool Crossed(AvatarShape body)
        {
            Vector2 left = body.Places[(int)Joint.LeftWrist], right = body.Places[(int)Joint.RightWrist];
            float top = body.Places[(int)Joint.LeftShoulder].Y + 0.15f, bottom = (body.Places[(int)Joint.LeftHip].Y + top) / 2 - 0.1f;
            return Math.Min(body.Strengths[(int)Joint.LeftWrist], body.Strengths[(int)Joint.RightWrist]) > SureEnough
                && left.X > right.X + CrossedBy && Math.Max(left.Y, right.Y) < top && Math.Min(left.Y, right.Y) > bottom;
        }
    }
}
