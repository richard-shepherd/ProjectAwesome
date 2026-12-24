using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>One fish or bird, as the graphics card needs it.</summary>
    public struct Swimmer
    {
        public Vector3 Place;
        /// <summary>Half its length, in metres.</summary>
        public float Size;
        /// <summary>The way it is heading.</summary>
        public Vector3 Ahead;
        /// <summary>How far through a beat of its tail or wings it is, in radians.</summary>
        public float Beat;
        public Vector3 Colour;
        /// <summary>0 to 1.</summary>
        public float Show;
        public float Seed, Bird;
    }

    /// <summary>
    /// Fish in schools, or a flock of gulls. They keep together and wander round the room. A hand held out calmly draws
    /// them after it, wherever it goes, and a sudden one scatters them.
    /// </summary>
    public sealed class Shoal
    {
        // To be tuned by trying it. Metres and seconds.
        private const float Neighbours = 0.75f, TooClose = 0.19f, CallReach = 3.6f, ScareReach = 1.1f, CalmSpeed = 1.1f, QuickSpeed = 3, SureReach = 0.45f;

        private struct One { public Vector2 Place, Speed; public float Out, Size, Seed, Beat, Show; public Vector3 Colour; public int School; }

        private readonly WallMap _map;
        private readonly bool _birds;
        private readonly float _lowest, _highest, _cruise, _fastest;
        private readonly int _schools;
        private readonly One[] _all;
        private readonly Swimmer[] _looks;
        private readonly Vector2[] _push;
        private float _time;

        public Shoal(WallMap map, int count, bool birds)
        {
            _map = map;
            _birds = birds;
            (_lowest, _highest, _cruise, _fastest, _schools) = birds ? (1.95f, 3.3f, 0.55f, 2.2f, 2) : (0.3f, 2.6f, 0.5f, 3.4f, 4);
            _all = new One[count];
            _looks = new Swimmer[count];
            _push = new Vector2[count];
            var random = new Random(birds ? 5 : 41);
            float Next() => (float)random.NextDouble();
            for (int i = 0; i < count; i++)
            {
                int school = i % _schools;
                // Each school has a colour, and a few strangers swim with it.
                float hue = new[] { 0.09f, 0.14f, 0.55f, 0.92f }[Next() < 0.1f ? (school + 1) % 4 : school];
                float size = birds ? 0.10f + 0.07f * Next() : Next() < 0.05f ? 0.17f : 0.06f + 0.05f * Next();
                _all[i] = new One
                {
                    Place = Home(school, 0) + new Vector2(Next() - 0.5f, Next() - 0.5f) * 1.6f, Speed = new Vector2(_cruise, 0), Out = birds ? 1.5f + 1.5f * Next() : 1.04f + 0.7f * Next() * Next(),
                    Size = size, Seed = Next(), Beat = 6 * Next(), School = school, Colour = birds ? new Vector3(0.8f, 0.82f, 0.85f) : Maths.Colour(hue + 0.03f * (Next() - 0.5f), 0.8f, 1)
                };
            }
            // Those furthest away first, so that nearer ones cover them.
            Array.Sort(_all, (a, b) => b.Out.CompareTo(a.Out));
        }

        public Swimmer[] Looks => _looks;
        public int Count { get; private set; }
        /// <summary>Where one of them is on the walls, as S and H in WallMap.</summary>
        public Vector2 this[int i] => _all[i].Place;

        /// <param name="level">How many are there, 0 to 1.</param>
        /// <param name="tide">Fish keep under the water, and gulls above it.</param>
        public void Update(WallHands hands, in MusicState music, float level, Tide tide, float dt)
        {
            if (dt <= 0) return;
            _time += dt;
            Count = 0;
            for (int i = 0; i < _all.Length; i++)
                _all[i].Show = Math.Clamp(_all[i].Show + (_all[i].Seed < level ? dt : -dt) / (0.8f + 1.4f * _all[i].Seed), 0, 1);
            Together(dt);
            for (int i = 0; i < _all.Length; i++)
            {
                ref var f = ref _all[i];
                if (f.Show <= 0) continue;
                var home = Home(f.School, _time);
                var to = new Vector2(_map.Across(f.Place.X, home.X), home.Y - f.Place.Y);
                var wanted = f.Speed + _push[i] + to * (0.9f * dt);
                bool called = Meet(hands.Left, f, ref wanted, i) | Meet(hands.Right, f, ref wanted, i);
                wanted.Y += 0.8f * (Math.Max(0, _lowest - f.Place.Y) - Math.Max(0, f.Place.Y - _highest));
                float water = tide.At(f.Place.X), wet = Maths.Smooth((water - f.Place.Y) / 0.12f);
                if (!_birds) wanted.Y -= 2.5f * Math.Max(0, f.Place.Y - Math.Max(water - 0.2f, 0.1f));
                // They swim along more than up and down.
                if (!called) wanted.Y *= 1 - 0.8f * Maths.Follow(dt, 0.6f);
                float fast = wanted.Length(), usual = called ? 1.6f * _cruise : _cruise * (0.8f + 0.5f * f.Seed);
                if (fast < 1e-3f) { wanted = new Vector2(usual, 0); fast = usual; }
                float keep = Math.Min(fast, _fastest);
                keep += (Math.Max(usual, 0.2f) - keep) * Maths.Follow(dt, keep > usual ? 0.7f : 0.25f);
                f.Speed += (wanted * (keep / fast) - f.Speed) * Maths.Follow(dt, 0.12f);
                f.Place += f.Speed * dt;
                f.Place.X = _map.Across(0, f.Place.X);
                f.Beat = (f.Beat + dt * (_birds ? 5 + 4 * f.Seed : 6 + 9 * f.Speed.Length())) % (2 * MathF.PI);
                Vector3 here = OnWall(f.Place, f.Out), next = OnWall(f.Place + f.Speed * 0.05f, f.Out);
                var ahead = next - here;
                _looks[Count++] = new Swimmer
                {
                    Place = here, Size = f.Size * f.Out * (1 + 0.05f * music.Pulse), Ahead = ahead.LengthSquared() > 1e-10f ? Vector3.Normalize(ahead) : Vector3.UnitX, Beat = f.Beat,
                    Colour = f.Colour, Show = Maths.Smooth(f.Show) * (_birds ? 1 - wet : wet), Seed = f.Seed, Bird = _birds ? 1 : 0
                };
            }
        }

        /// <summary>Each one steers by those near it: not too close, the same way, and not left behind.</summary>
        private void Together(float dt)
        {
            for (int i = 0; i < _all.Length; i++)
            {
                _push[i] = Vector2.Zero;
                if (_all[i].Show <= 0) continue;
                float px = _all[i].Place.X, py = _all[i].Place.Y, awayX = 0, awayY = 0, alongX = 0, alongY = 0, midX = 0, midY = 0;
                int near = 0;
                for (int j = 0; j < _all.Length; j++)
                {
                    if (j == i || _all[j].School != _all[i].School) continue;
                    float dy = _all[j].Place.Y - py;
                    if (dy > Neighbours || dy < -Neighbours) continue;
                    float dx = _map.Across(px, _all[j].Place.X), d2 = dx * dx + dy * dy;
                    if (d2 > Neighbours * Neighbours) continue;
                    near++;
                    midX += dx; midY += dy;
                    alongX += _all[j].Speed.X; alongY += _all[j].Speed.Y;
                    if (d2 < TooClose * TooClose) { float push = 1 / Math.Max(d2, 1e-3f); awayX -= dx * push; awayY -= dy * push; }
                }
                if (near == 0) continue;
                _push[i] = new Vector2(
                    0.10f * awayX + 1.3f * (alongX / near - _all[i].Speed.X) + 1.1f * midX / near,
                    0.10f * awayY + 1.3f * (alongY / near - _all[i].Speed.Y) + 0.8f * midY / near) * dt * 2.2f;
            }
        }

        private bool Meet(in WallHand hand, in One f, ref Vector2 wanted, int i)
        {
            if (!hand.Known || hand.Reach < SureReach) return false;
            var to = new Vector2(_map.Across(f.Place.X, hand.Place.X), hand.Place.Y - f.Place.Y);
            float away = Math.Max(to.Length(), 0.01f), quick = Maths.Smooth((hand.Speed.Length() - CalmSpeed) / (QuickSpeed - CalmSpeed));
            to /= away;
            bool called = away < CallReach && quick < 0.5f;
            if (away < CallReach)
            {
                float ring = 0.2f + 0.45f * f.Seed;
                var round = new Vector2(-to.Y, to.X) * (f.School % 2 == 0 ? 1 : -1);
                // Towards a speed, and not only pushed, or they would shoot past the hand and swing to and fro.
                var speed = to * Math.Clamp(1.2f * (away - ring), -0.6f, 1.4f) + round * (0.8f * (1 - away / CallReach));
                wanted += (1 - quick) * (speed - f.Speed) * 0.30f;
            }
            if (away < ScareReach) wanted -= quick * to * 1.6f * (1 - away / ScareReach);
            return called;
        }

        /// <summary>Where a school is heading for. Never far from the front for long.</summary>
        private Vector2 Home(int school, float time)
        {
            float t = 0.13f * time + 1.7f * school, middle = (_lowest + _highest) / 2, half = (_highest - _lowest) / 2;
            return new Vector2(_map.Around * (0.27f * MathF.Sin(t) + 0.12f * MathF.Sin(2.3f * t + school)), middle + 0.6f * half * MathF.Sin(1.7f * t + 2 * school));
        }

        private Vector3 OnWall(Vector2 place, float beyond)
        {
            var eye = _map.Room.Eye;
            return eye + (_map.Place(place.X, Math.Max(place.Y, 0.05f)) - eye) * beyond;
        }
    }
}
