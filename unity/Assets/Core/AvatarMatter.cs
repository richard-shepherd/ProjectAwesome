using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// Turns the avatar into sand or water. Either one rises through the body from the feet up, and leaves it from the head
    /// down: sand crumbles and pours away, and water drains. When one takes over from the other, it rises over it. It also
    /// remembers where the body has been, so that what falls off a moving limb starts from where that limb was.
    /// </summary>
    public sealed class AvatarMatter
    {
        // To be tuned by trying it. Metres and seconds.
        public const int Samples = 130;
        public const float Step = 1 / 60f, Empty = -0.35f, Full = 2.6f;
        private const float SandSpeed = 0.75f, WaterSpeed = 1.5f, RushSpeed = 7, LivelyFaster = 1.2f, Edge = 0.3f;

        private readonly Vector4[] _history = new Vector4[Samples * AvatarShape.JointCount];
        private float _sinceSample, _quiet = 100, _rush, _musicSand, _musicWater;
        private int _chosen = -1; // by the person: 0 light, 1 sand, 2 water

        /// <summary>For each sample in turn, every joint: x, y, how much of it there is, and how lively it is.</summary>
        public Vector4[] History => _history;
        public int Newest { get; private set; }
        public float SinceNewest => _sinceSample;
        /// <summary>How high up the body each has risen, in metres from the floor.</summary>
        public float Sand { get; private set; } = Empty;
        public float Water { get; private set; } = Empty;
        /// <summary>From 1 when what falls is all sand to 0 when it is all water.</summary>
        public float Sandy { get; private set; } = 1;
        /// <summary>Whether there is any of it to draw, on the body.</summary>
        public bool Visible => Sand > Empty || Water > Empty;
        /// <summary>The same, counting what is still falling.</summary>
        public bool Falling => _quiet < Samples * Step;
        public bool ByHand => _chosen >= 0;

        /// <summary>What it is made of, or turning into.</summary>
        public string Name => WantsWater ? "water" : WantsSand ? "sand" : null;
        private bool WantsWater => ByHand ? _chosen == 2 : _musicWater > 0;
        private bool WantsSand => ByHand ? _chosen == 1 : !WantsWater && _musicSand > 0;

        /// <summary>The next one of light, sand and water, until the music next changes it.</summary>
        public void Next() => _chosen = WantsWater ? 0 : WantsSand ? 2 : 1;

        /// <summary>It happens all at once, as when a wave breaks over the person.</summary>
        public void Rush() => _rush = 0.8f;

        /// <summary>How much of a part at this height is covered, 0 to 1.</summary>
        public float Cover(float height) => Math.Max(Maths.Smooth((Sand - height) / Edge), Maths.Smooth((Water - height) / Edge));

        public void Update(AvatarShape body, float sand, float water, float energy, float dt)
        {
            if (dt <= 0) return;
            if (sand != _musicSand || water != _musicWater) _chosen = -1;
            (_musicSand, _musicWater) = (sand, water);
            _rush = Math.Max(0, _rush - dt);
            float faster = 1 + LivelyFaster * energy;
            // The old one stays underneath until the new one has covered it.
            Sand = Head(Sand, WantsSand, WantsWater && Water < Full, SandSpeed * faster, dt);
            Water = Head(Water, WantsWater, WantsSand && Sand < Full, WaterSpeed * faster, dt);
            Sandy = Math.Clamp(Sandy + (WantsWater || !WantsSand && Water > Sand ? -dt : dt) * 3, 0, 1);

            float total = 0;
            for (int i = 0; i < AvatarShape.JointCount; i++) total += Cover(body.Places[i].Y);
            _quiet = total > 0.01f && body.Visible ? 0 : _quiet + dt;
            _sinceSample += dt;
            while (_sinceSample >= Step)
            {
                _sinceSample -= Step;
                Newest = (Newest + 1) % Samples;
                for (int i = 0; i < AvatarShape.JointCount; i++)
                    _history[Newest * AvatarShape.JointCount + i] = new Vector4(body.Places[i], Cover(body.Places[i].Y) * body.Strengths[i], body.Energies[i]);
            }
        }

        private float Head(float now, bool wanted, bool held, float speed, float dt)
        {
            if (held && !wanted) return now;
            if (_rush > 0) speed = RushSpeed;
            // Once the other has covered it, nobody sees it go.
            if (!wanted && (WantsSand || WantsWater)) return Empty;
            return Math.Clamp(now + (wanted ? speed : -speed) * dt, Empty, Full);
        }
    }
}
