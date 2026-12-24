using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>One bolt, as the graphics card needs it. It works out the jagged line by itself.</summary>
    public struct Bolt
    {
        /// <summary>Measured from the eye.</summary>
        public Vector3 From;
        public float Age;
        public Vector3 To;
        /// <summary>How long it lasts. 0 for one that is held, and stays as long as the hands hold it.</summary>
        public float Life;
        public Vector3 Colour;
        public float Bright;
        /// <summary>Seed, half the width of the core in metres, how far it strays as a share of its length, and how many branches it has, 0 to 1.</summary>
        public float Seed, Width, Stray, Branches;
    }

    /// <summary>
    /// Lightning. A crackling arc joins the places the hands point at: wide apart it is long, thin and wild, and close
    /// together short and fierce. With one hand it leaps to the ceiling. A quick downward sweep strikes, at once, where
    /// the hand goes. That is the opposite of throwing a firework.
    /// </summary>
    public sealed class Lightning
    {
        // To be tuned by trying it. Metres and seconds, as it would be at the wall.
        public const int Most = 40;
        private const int Strands = 3;
        private const float Beyond = 1.35f, StrikeSpeed = 3, HardStrike = 7.5f, ReadyAgain = 1.2f, SureReach = 0.35f, SteerSeconds = 0.12f;
        private const float HoldFade = 0.18f, StrikeLife = 0.65f, ArcFollow = 0.05f;

        private readonly WallMap _map;
        private readonly Random _random = new Random(17);
        private readonly Bolt[] _all = new Bolt[Most];
        private bool _leftReady = true, _rightReady = true;
        private float _held, _wild, _time;
        private Vector3 _from = Vector3.UnitZ, _to = Vector3.UnitZ;

        public Lightning(WallMap map) { _map = map; }

        public Bolt[] All => _all;
        public bool Visible { get; private set; }
        public int Struck { get; private set; }

        /// <param name="level">How much of it there is, 0 to 1. Bolts that have already struck fade by themselves.</param>
        /// <param name="hit">Called with the direction from the eye and the strength, 0 to 1, when a bolt strikes.</param>
        public void Update(WallHands hands, in MusicState music, float level, float dt, Action<Vector3, float> hit)
        {
            if (dt <= 0) return;
            _time += dt;
            Visible = false;
            for (int i = Strands; i < Most; i++)
            {
                ref var b = ref _all[i];
                if (b.Life <= 0) continue;
                b.Age += dt;
                if (b.Age > b.Life) b = default; else Visible = true;
            }
            Throw(hands.Left, ref _leftReady, music, level, hit);
            Throw(hands.Right, ref _rightReady, music, level, hit);
            Hold(hands, music, level, dt);
        }

        private void Hold(WallHands hands, in MusicState music, float level, float dt)
        {
            bool left = hands.Left.Known && hands.Left.Reach > SureReach, right = hands.Right.Known && hands.Right.Reach > SureReach;
            _held = Math.Clamp(_held + (left || right ? dt : -dt) / HoldFade, 0, 1);
            if (left || right)
            {
                var one = left ? hands.Left : hands.Right;
                Vector3 from = Out(one.Place.X, one.Place.Y), to = left && right ? Out(hands.Right.Place.X, hands.Right.Place.Y)
                    // One hand alone draws it from the ceiling, straight above.
                    : Out(one.Place.X, Math.Max(_map.Room.Height + 0.7f, one.Place.Y + 1.1f));
                float follow = _held < 0.2f ? 1 : Maths.Follow(dt, ArcFollow);
                _from += (from - _from) * follow;
                _to += (to - _to) * follow;
                float fast = Math.Min(1, (hands.Left.Speed.Length() * (left ? 1 : 0) + hands.Right.Speed.Length() * (right ? 1 : 0)) / 6);
                _wild += (fast - _wild) * Maths.Follow(dt, fast > _wild ? 0.06f : 0.6f);
            }
            float light = _held * level * (0.55f + 0.45f * _wild + 0.35f * music.Pulse);
            float length = Vector3.Distance(_from, _to), close = Math.Clamp(1 - length / 3, 0, 1);
            for (int i = 0; i < Strands; i++)
            {
                if (light <= 0.004f || length < 0.02f) { _all[i] = default; continue; }
                Visible = true;
                _all[i] = new Bolt
                {
                    From = _from, To = _to, Age = _time, Life = 0, Colour = Colour(music, i), Bright = light * (i == 0 ? 1 : 0.5f), Seed = 0.17f + 0.29f * i,
                    Width = (i == 0 ? 0.012f : 0.007f) * (1 + 1.2f * close + 0.5f * _wild), Stray = (0.05f + 0.06f * _wild) * (1 + 0.45f * i) + 0.05f * close,
                    Branches = i == 0 ? 0.25f + 0.75f * _wild : 0.4f * _wild
                };
            }
        }

        private void Throw(in WallHand hand, ref bool ready, in MusicState music, float level, Action<Vector3, float> hit)
        {
            if (!hand.Known) { ready = false; return; }
            float down = -hand.Speed.Y;
            if (down < ReadyAgain) ready = true;
            if (!ready || level < 0.5f || hand.Reach < SureReach || down < StrikeSpeed) return;
            ready = false;
            // A little ahead of the hand, where it is going.
            var place = new Vector2(hand.Place.X + hand.Speed.X * SteerSeconds, Math.Max(0.05f, hand.Place.Y - down * SteerSeconds));
            Strike(place, Maths.Smooth((down - StrikeSpeed) / (HardStrike - StrikeSpeed)), music, hit);
        }

        /// <summary>A bolt from the ceiling to a place on the walls.</summary>
        /// <param name="strength">From 0 to 1.</param>
        public void Strike(Vector2 place, float strength, in MusicState music, Action<Vector3, float> hit)
        {
            var to = Out(place.X, place.Y);
            Add(new Bolt
            {
                From = Out(place.X + 0.9f * (Next() - 0.5f), _map.Room.Height + 0.9f + 0.7f * Next()), To = to, Life = StrikeLife * (0.8f + 0.5f * strength), Colour = Colour(music, 0),
                Bright = 1 + 0.6f * strength, Seed = Next(), Width = 0.017f + 0.016f * strength, Stray = 0.11f, Branches = 0.6f + 0.4f * strength
            });
            Struck++;
            hit?.Invoke(to, strength);
        }

        private Vector3 Out(float s, float h) => (_map.Place(s, h) - _map.Room.Eye) * Beyond;

        private static Vector3 Colour(in MusicState music, int strand) =>
            Maths.Colour(Maths.Wrap(music.Hue + 0.04f * strand), 0.62f, 1);

        private void Add(Bolt b)
        {
            int slot = Strands;
            for (int i = Strands; i < Most; i++)
            {
                if (_all[i].Life <= 0) { slot = i; break; }
                if (_all[i].Age > _all[slot].Age) slot = i;
            }
            _all[slot] = b;
            Visible = true;
        }

        private float Next() => (float)_random.NextDouble();
    }
}
