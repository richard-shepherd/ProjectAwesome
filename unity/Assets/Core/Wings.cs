using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>One feather, as the graphics card needs it. Metres, on the avatar's plane.</summary>
    public struct Feather
    {
        public Vector2 Root, Along;
        public float Length, Width;
        /// <summary>How strongly it burns, 0 to 1.</summary>
        public float Heat;
        public float Seed;
    }

    /// <summary>
    /// Burning wings on the avatar. Each one follows an arm: they hang half folded while it is down, and open and rise as
    /// it lifts, a little late and with some swing, so that lowering the arms quickly is a wing beat.
    /// </summary>
    public sealed class Wings
    {
        // To be tuned by eye. Metres, seconds and radians.
        private const int Each = 30;
        public const int Count = 2 * Each;
        private const float Stiff = 70, Damping = 9, GrowSeconds = 0.8f, FoldSeconds = 1.4f, Inner = 0.55f, Outer = 0.72f, SwingHeat = 0.12f;

        private readonly Feather[] _all = new Feather[Count];
        private readonly float[] _open = new float[2], _speed = new float[2];
        private float _grown, _time;

        public Feather[] All => _all;
        public bool Visible { get; private set; }
        /// <summary>How far the left and right one have opened: 0 folded, 1 spread wide.</summary>
        public float Open(bool right) => _open[right ? 1 : 0];

        /// <param name="level">Whether they are wanted, 0 to 1.</param>
        public void Update(AvatarShape body, in MusicState music, float level, float dt)
        {
            if (dt <= 0) return;
            _time += dt;
            _grown = Math.Clamp(_grown + (level > 0.5f ? dt / GrowSeconds : -dt / FoldSeconds), 0, 1);
            Vector2 left = body.Places[(int)Joint.LeftShoulder], right = body.Places[(int)Joint.RightShoulder];
            float there = Math.Min(body.Strengths[(int)Joint.LeftShoulder], body.Strengths[(int)Joint.RightShoulder]);
            Visible = _grown > 0 && there > 0.01f;
            Wing(0, body, left, right, Joint.LeftWrist, Joint.LeftHip, music, there, dt);
            Wing(1, body, right, left, Joint.RightWrist, Joint.RightHip, music, there, dt);
        }

        private void Wing(int side, AvatarShape body, Vector2 shoulder, Vector2 other, Joint wrist, Joint hip, in MusicState music, float there, float dt)
        {
            float bottom = body.Places[(int)hip].Y, top = shoulder.Y + 0.45f, seen = body.Strengths[(int)wrist];
            float wanted = 0.22f + 0.78f * Maths.Smooth((body.Places[(int)wrist].Y - bottom) / Math.Max(0.2f, top - bottom)) * seen + 0.03f * MathF.Sin(1.7f * _time) + 0.03f * music.Pulse;
            // In small steps, so that a slow frame cannot make the spring run away.
            for (float left = dt; left > 0; left -= 1 / 120f)
            {
                float step = Math.Min(left, 1 / 120f);
                _speed[side] += ((wanted - _open[side]) * Stiff - _speed[side] * Damping) * step;
                _open[side] = Math.Clamp(_open[side] + _speed[side] * step, 0, 1.25f);
            }
            float open = _open[side], outward = shoulder.X >= other.X ? 1 : -1;
            Vector2 Turn(float angle) => new Vector2(outward * MathF.Cos(angle), MathF.Sin(angle));
            // Two bones: up and out from the shoulder, and then out and down when folded, or on upwards when open.
            var root = shoulder + new Vector2(-0.07f * outward, 0.02f);
            float first = Maths.Lerp(0.95f, 0.72f, open), second = Maths.Lerp(-0.95f, 0.42f, open);
            var elbow = root + Turn(first) * (Inner * Maths.Lerp(0.72f, 1, open));
            var tip = elbow + Turn(second) * (Outer * Maths.Lerp(0.6f, 1, open));
            float heat = there * Math.Min(1.3f, 0.75f + 0.2f * music.Pulse + SwingHeat * Math.Abs(_speed[side]));
            for (int i = 0; i < Each; i++)
            {
                // The long ones first and a shorter row over them. Those at the tip come last.
                bool cover = i >= 18;
                float t = cover ? (i - 18) / 11f : i / 17f;
                var at = t < 0.42f ? Vector2.Lerp(root, elbow, t / 0.42f) : Vector2.Lerp(elbow, tip, (t - 0.42f) / 0.58f);
                // From hanging straight down near the body to pointing along the wing at its tip.
                float fan = Maths.Lerp(-1.62f, second + 0.05f, MathF.Pow(t, Maths.Lerp(2.6f, 1.25f, open)));
                float ripple = 0.045f * MathF.Sin(2.6f * _time + 5 * t + side) - 0.05f * _speed[side] * t;
                float grown = Maths.Smooth((_grown * 1.7f - 0.7f * t) / 1f), length = Maths.Lerp(0.5f, 1.02f, MathF.Sqrt(t)) * (cover ? 0.5f : 1) * Maths.Lerp(0.82f, 1, open);
                float seed = (i * 0.618f + 0.37f * side) % 1;
                _all[side * Each + i] = new Feather
                {
                    Root = at, Along = Turn(fan + ripple), Length = length * grown * (0.92f + 0.16f * seed), Width = (cover ? 0.062f : 0.075f) * (0.6f + 0.4f * grown), Heat = heat * grown, Seed = seed
                };
            }
        }
    }
}
