using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>A small soft light.</summary>
    public struct Glow
    {
        public Vector3 Place;
        /// <summary>Half its width, in metres.</summary>
        public float Size;
        /// <summary>Already multiplied by its brightness.</summary>
        public Vector3 Colour;
        public float Core;
    }

    /// <summary>
    /// Fireflies that reward being still. They wander the room, gather round a hand that is held out calmly, and scatter
    /// from one that moves quickly. While the hands paint, a glow also shows where each of them is pointing.
    /// </summary>
    public sealed class Fireflies
    {
        // To be tuned by trying it. Metres and seconds.
        public const int Flies = 90, Count = Flies + 2;
        private const float CalmSpeed = 0.35f, QuickSpeed = 1.8f, CallReach = 2.2f, ScareReach = 0.9f, Wander = 0.28f, Fastest = 2.6f, SureReach = 0.5f;

        private struct Fly { public Vector2 Place, Speed; public float Seed, Out, Show; }

        private readonly WallMap _map;
        private readonly Random _random = new Random(9);
        private readonly Fly[] _flies = new Fly[Flies];
        private readonly Glow[] _glows = new Glow[Count];
        private float _time, _left, _right;

        public Fireflies(WallMap map)
        {
            _map = map;
            for (int i = 0; i < Flies; i++)
            {
                // More of them in front of the person than behind.
                float round = 2 * Next() - 1;
                _flies[i] = new Fly { Place = new Vector2(round * (0.35f + 0.65f * Math.Abs(round)) * map.Around / 2, 0.2f + 2.1f * Next()), Seed = Next(), Out = 1.03f + 0.5f * Next() };
            }
        }

        public Glow[] Glows => _glows;
        public bool Visible { get; private set; }

        /// <param name="level">How many are out, 0 to 1.</param>
        /// <param name="paint">How much the hands are painting, 0 to 1.</param>
        public void Update(WallHands hands, in MusicState music, float level, float paint, float dt)
        {
            if (dt <= 0) return;
            _time += dt;
            Visible = false;
            Vector3 warm = Maths.Colour(0.13f, 0.55f, 1), petal = Maths.Colour(music.PetalHue, 0.6f, 1);
            for (int i = 0; i < Flies; i++)
            {
                ref var f = ref _flies[i];
                float wanted = i < level * Flies ? 1 : 0;
                f.Show = Math.Clamp(f.Show + Math.Sign(wanted - f.Show) * dt / 1.5f, 0, 1);
                if (f.Show <= 0) { _glows[i] = default; continue; }
                Visible = true;
                Move(ref f, i, hands, dt);
                // Each one lights up in its own time, and all of them a little with the beat.
                float blink = 0.35f + 0.65f * MathF.Pow(0.5f + 0.5f * MathF.Sin(_time * (1.1f + 1.4f * f.Seed) + 40 * f.Seed), 2);
                float light = f.Show * blink * (0.8f + 0.35f * music.Pulse);
                _glows[i] = new Glow { Place = OnWall(f.Place, f.Out), Size = 0.055f * (0.7f + 0.6f * f.Seed) * f.Out, Colour = warm * light, Core = 1 };
            }
            Hand(hands.Left, ref _left, Flies);
            Hand(hands.Right, ref _right, Flies + 1);

            void Hand(in WallHand hand, ref float show, int at)
            {
                show += ((hand.Known ? hand.Reach * paint : 0) - show) * Maths.Follow(dt, 0.12f);
                if (show < 0.01f || !hand.Known) { _glows[at] = default; return; }
                Visible = true;
                _glows[at] = new Glow { Place = OnWall(hand.Place, 1), Size = 0.24f + 0.03f * MathF.Sin(3 * _time), Colour = petal * (0.7f * show), Core = 0.6f };
            }
        }

        private void Move(ref Fly f, int i, WallHands hands, float dt)
        {
            float phase = 50 * f.Seed;
            var wanted = new Vector2(MathF.Sin(0.7f * _time + phase) + 0.6f * MathF.Sin(1.7f * _time + 2.1f * phase),
                0.7f * MathF.Cos(0.9f * _time + 1.3f * phase) + 0.4f * MathF.Sin(2.1f * _time + phase)) * Wander;
            wanted.Y += 1.5f * (Math.Max(0, 0.15f - f.Place.Y) - Math.Max(0, f.Place.Y - 2.9f));
            Meet(hands.Left, f, ref wanted, i);
            Meet(hands.Right, f, ref wanted, i);
            float fast = wanted.Length();
            if (fast > Fastest) wanted *= Fastest / fast;
            f.Speed += (wanted - f.Speed) * Maths.Follow(dt, 0.25f);
            f.Place += f.Speed * dt;
            f.Place.X = _map.Across(0, f.Place.X);
        }

        private void Meet(in WallHand hand, in Fly f, ref Vector2 wanted, int i)
        {
            if (!hand.Known || hand.Reach < SureReach) return;
            var to = new Vector2(_map.Across(f.Place.X, hand.Place.X), hand.Place.Y - f.Place.Y);
            float away = Math.Max(to.Length(), 0.01f), speed = hand.Speed.Length();
            float calm = 1 - Maths.Smooth((speed - CalmSpeed) / (QuickSpeed - CalmSpeed));
            to /= away;
            if (away < CallReach)
            {
                // They circle at their own distances, so that a swarm forms and not a dot.
                float ring = 0.12f + 0.38f * f.Seed, near = 1 - away / CallReach;
                var round = new Vector2(-to.Y, to.X) * (i % 2 == 0 ? 1 : -1);
                wanted += calm * (to * Math.Clamp(2.4f * (away - ring), -1, 1.1f) + round * 0.75f * near);
            }
            if (away < ScareReach) wanted -= (1 - calm) * to * 2.6f * (1 - away / ScareReach);
        }

        private Vector3 OnWall(Vector2 place, float beyond)
        {
            var eye = _map.Room.Eye;
            return eye + (_map.Place(place.X, place.Y) - eye) * beyond;
        }

        private float Next() => (float)_random.NextDouble();
    }
}
