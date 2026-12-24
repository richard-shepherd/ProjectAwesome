using System;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// How the embers in the room drift. They rise by themselves, and the hands swirl them: a sweep to one side carries
    /// all of them round the room that way, and a lift sends them up. Where each one is, the shader works out.
    /// </summary>
    public sealed class Embers
    {
        // To be tuned by trying it. Metres, seconds and radians.
        private const float SwirlPerMetre = 0.45f, FastestSwirl = 2.2f, SwirlSeconds = 1.3f, RisePerMetre = 0.35f, FastestRise = 3, Calm = 0.35f;

        private float _swirl, _lift;

        /// <summary>How far round they have been carried, and how far they have risen.</summary>
        public float Turned { get; private set; }
        public float Risen { get; private set; }
        /// <summary>How fast they go now, for the length of their tails.</summary>
        public float Swirl => _swirl;
        public float Rise { get; private set; }

        public void Update(WallHands hands, in MusicState music, float dt)
        {
            if (dt <= 0) return;
            float across = 0, up = 0;
            Add(hands.Left, ref across, ref up);
            Add(hands.Right, ref across, ref up);
            _swirl += (Math.Clamp(across * SwirlPerMetre, -FastestSwirl, FastestSwirl) - _swirl) * Maths.Follow(dt, Math.Abs(across) > 1 ? 0.12f : SwirlSeconds);
            _lift += (Math.Clamp(up * RisePerMetre, 0, FastestRise) - _lift) * Maths.Follow(dt, up > 1 ? 0.12f : SwirlSeconds);
            Rise = Calm + 0.9f * music.Intensity * music.Intensity + _lift;
            // Kept small, so that they never lose their precision. Both repeat exactly.
            Turned = (Turned + _swirl * dt) % (2 * MathF.PI);
            Risen = (Risen + Rise * dt) % Height;
        }

        /// <summary>After rising this far, an ember begins again at the bottom.</summary>
        public const float Height = 5;

        private static void Add(in WallHand hand, ref float across, ref float up)
        {
            if (!hand.Known || hand.Reach < 0.3f) return;
            across += hand.Speed.X;
            up += Math.Max(0, hand.Speed.Y);
        }
    }
}
