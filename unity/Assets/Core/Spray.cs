using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>One drop of water or one bubble, as the graphics card needs it.</summary>
    public struct DropLook
    {
        public Vector3 Place;
        public float Size;
        /// <summary>Where it was a moment ago, for its streak.</summary>
        public Vector3 Tail;
        /// <summary>0 for a drop, 1 for a bubble.</summary>
        public float Kind;
        public Vector3 Colour;
        public float Light;
    }

    /// <summary>
    /// Drops thrown up by quick hands and breaking waves, which fall back into the water, and bubbles that stream from the
    /// hands under water and rise to the surface.
    /// </summary>
    public sealed class Spray
    {
        // To be tuned by trying it. Metres and seconds.
        public const int Most = 900;
        private const float Gravity = 5.2f, SplashSpeed = 1.5f, DropsPerMetre = 34, BubblesPerMetre = 26, BubbleRise = 0.75f, StreakSeconds = 0.035f, FallSpeed = 1.1f;

        private struct Drop { public Vector2 Place, Speed; public float Out, Life, Size, Seed; public bool Bubble; }

        private readonly WallMap _map;
        private readonly Random _random = new Random(17);
        private readonly Drop[] _drops = new Drop[Most];
        private readonly DropLook[] _looks = new DropLook[Most];
        private int _next;
        private float _time, _leftOwed, _rightOwed, _crestOwed;

        public Spray(WallMap map) { _map = map; }

        /// <summary>Those in use come first.</summary>
        public DropLook[] Looks => _looks;
        public int Count { get; private set; }
        public int Bubbles { get; private set; }

        public void Update(WallHands hands, Tide tide, in Daylight light, float level, float dt)
        {
            if (dt <= 0) return;
            _time += dt;
            if (level > 0.3f)
            {
                Hand(hands.Left, tide, ref _leftOwed, dt);
                Hand(hands.Right, tide, ref _rightOwed, dt);
                Crests(tide, dt);
            }
            Count = Bubbles = 0;
            for (int i = 0; i < Most; i++)
            {
                ref var d = ref _drops[i];
                if (d.Life <= 0) continue;
                d.Life -= dt;
                float water = tide.At(d.Place.X);
                if (d.Bubble)
                {
                    float wobble = MathF.Sin(9 * _time + 40 * d.Seed);
                    d.Speed.X += (0.22f * wobble - d.Speed.X) * Maths.Follow(dt, 0.35f);
                    d.Speed.Y += (BubbleRise * (0.6f + 9 * d.Size) - d.Speed.Y) * Maths.Follow(dt, 0.4f);
                    if (d.Place.Y > water - 0.02f) d.Life = Math.Min(d.Life, 0.05f);
                }
                else
                {
                    d.Speed.Y -= Gravity * dt;
                    if (d.Speed.Y < 0 && d.Place.Y < Math.Max(water, 0)) { d.Life = 0; continue; }
                }
                d.Place += d.Speed * dt;
                if (d.Life <= 0) continue;
                if (d.Bubble) Bubbles++;
                float show = Math.Min(1, d.Life * 5) * level;
                _looks[Count++] = new DropLook
                {
                    Place = OnWall(d.Place, d.Out), Tail = OnWall(d.Place - d.Speed * StreakSeconds, d.Out), Size = d.Size, Kind = d.Bubble ? 1 : 0,
                    Colour = Vector3.Lerp(light.Foam, light.Shallow + light.SunColour * 0.25f, d.Bubble ? 0.5f : 0.15f), Light = show * (0.7f + 0.6f * d.Seed)
                };
            }
        }

        private void Hand(in WallHand hand, Tide tide, ref float owed, float dt)
        {
            float speed = hand.Speed.Length();
            if (!hand.Known || hand.Reach < 0.35f) { owed = 0; return; }
            float water = tide.At(hand.Place.X), below = water - hand.Place.Y;
            bool under = tide.Under > 0.5f || below > 0.25f;
            if (under)
            {
                // A still hand lets a few go, and a quick one leaves a trail of them.
                owed += (1.6f + speed * BubblesPerMetre * Math.Min(1, speed)) * dt;
                for (; owed >= 1; owed--)
                    Add(hand.Place - hand.Step * Next() + Around(0.09f), 0.25f * hand.Speed + Around(0.25f), 0.012f + 0.045f * Next() * Next(), 2.2f + 2 * Next(), true);
            }
            else if (speed > SplashSpeed && below > -0.6f)
            {
                owed += (speed - SplashSpeed) * DropsPerMetre * dt;
                for (; owed >= 1; owed--)
                    Add(new Vector2(hand.Place.X - hand.Step.X * Next(), Math.Min(hand.Place.Y, water + 0.05f)) + Around(0.1f), 0.55f * hand.Speed + new Vector2(0, 0.9f) + Around(0.9f), 0.008f + 0.016f * Next(), 2.5f, false);
            }
        }

        /// <summary>Waves that fall back throw drops off their tops.</summary>
        private void Crests(Tide tide, float dt)
        {
            if (tide.Under > 0.5f) return;
            _crestOwed += 130 * dt;
            for (; _crestOwed >= 1; _crestOwed--)
            {
                float s = (Next() - 0.5f) * _map.Around, rising = tide.Rising(s), water = tide.At(s);
                if (Math.Abs(rising) < FallSpeed || water < tide.Level + 0.25f) continue;
                Add(new Vector2(s, water), new Vector2(0, 0.7f + 0.5f * Math.Abs(rising)) + Around(0.8f), 0.007f + 0.014f * Next(), 2.5f, false);
            }
        }

        /// <summary>A great wave: spray in the air all round the room, or a rush of bubbles for those under it.</summary>
        public void Burst(Tide tide, bool bubbles, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float s = (Next() - 0.5f) * _map.Around;
                if (bubbles) Add(new Vector2(s, 2.2f * Next()), new Vector2(0, 0.6f) + Around(1.6f), 0.012f + 0.05f * Next() * Next(), 1.4f + 2.6f * Next(), true);
                else Add(new Vector2(s, Math.Max(0, tide.At(s)) + 0.1f), new Vector2(0, 2.2f + 2.6f * Next()) + Around(1.2f), 0.008f + 0.02f * Next(), 3, false);
            }
        }

        private void Add(Vector2 place, Vector2 speed, float size, float life, bool bubble)
        {
            _drops[_next] = new Drop { Place = place, Speed = speed, Out = 0.96f + 0.35f * Next(), Life = life, Size = size, Seed = Next(), Bubble = bubble };
            _next = (_next + 1) % Most;
        }

        private Vector3 OnWall(Vector2 place, float beyond)
        {
            var eye = _map.Room.Eye;
            return eye + (_map.Place(place.X, place.Y) - eye) * beyond;
        }

        private Vector2 Around(float far) => new Vector2(2 * Next() - 1, 2 * Next() - 1) * far;
        private float Next() => (float)_random.NextDouble();
    }
}
