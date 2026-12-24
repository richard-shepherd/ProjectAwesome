using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// Riding a wave. Leaning, or lowering one arm and raising the other as surfers do, steers: the board tips and the
    /// wave swings round the person. A lively rider goes faster. A hand held out drags through the wall of water.
    /// </summary>
    public sealed class Surfing
    {
        // To be tuned by trying it. Metres, radians and seconds.
        private const float LeanGain = 2.6f, ArmGain = 0.55f, SteerSeconds = 0.35f, FormSeconds = 3.2f, LeaveSeconds = 2.2f, SprayFall = 0.9f;
        private float _formed;

        /// <summary>How much of the wave has curled over, 0 to 1.</summary>
        public float Formed => Maths.Smooth(_formed);
        /// <summary>From -1 for leaning hard to the left to 1 to the right.</summary>
        public float Lean { get; private set; }
        /// <summary>How far it has travelled, in metres, and how fast it goes now.</summary>
        public float Travelled { get; private set; }
        public float Speed { get; private set; }
        /// <summary>How much spray the turns throw up, 0 to 1.</summary>
        public float Carve { get; private set; }
        /// <summary>The middle of the board, and how much of it there is.</summary>
        public Vector2 Board { get; private set; }
        public float Shown { get; private set; }

        /// <summary>The wave curls over at once.</summary>
        public void Throw() => _formed = Math.Max(_formed, 0.45f);

        public void Update(AvatarShape body, in MusicState music, float level, float energy, float dt)
        {
            if (dt <= 0) return;
            _formed = Math.Clamp(_formed + (level > 0.5f ? dt / FormSeconds : -dt / LeaveSeconds), 0, 1);
            Vector2 P(Joint j) => body.Places[(int)j];
            float there = body.Strengths[(int)Joint.LeftShoulder];
            var shoulders = (P(Joint.LeftShoulder) + P(Joint.RightShoulder)) / 2;
            var hips = (P(Joint.LeftHip) + P(Joint.RightHip)) / 2;
            float arms = Math.Min(body.Strengths[(int)Joint.LeftWrist], body.Strengths[(int)Joint.RightWrist]) * (P(Joint.LeftWrist).Y - P(Joint.RightWrist).Y);
            float wanted = there < 0.3f ? 0 : Math.Clamp((shoulders.X - hips.X) * LeanGain + arms * ArmGain, -1, 1), before = Lean;
            Lean += (wanted - Lean) * Maths.Follow(dt, SteerSeconds);
            Carve += (Math.Clamp(Math.Abs(Lean - before) / dt * 0.6f, 0, 1) - Carve) * Maths.Follow(dt, Math.Abs(Lean - before) / dt * 0.6f > Carve ? 0.08f : SprayFall);
            Speed = 2.6f + 2.4f * music.Intensity + 2.2f * energy + 0.5f * music.Pulse;
            // Both patterns repeat after this far, so the number never grows large.
            Travelled = (Travelled + Speed * dt) % 256;
            // Kept level with the feet, but it lags a little behind them.
            var feet = (P(Joint.LeftAnkle) + P(Joint.RightAnkle)) / 2;
            Board += (new Vector2(feet.X, Math.Clamp(feet.Y, 0, 0.6f) - 0.07f) - Board) * Maths.Follow(dt, 0.06f);
            Shown = Formed * there;
        }
    }
}
