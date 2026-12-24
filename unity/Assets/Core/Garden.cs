using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>One plant, as the graphics card needs it. It works out the stem, leaves and flowers by itself.</summary>
    public struct PlantLook
    {
        /// <summary>Where it stands on the walls, how high its foot is, how long its stem is, and the size of its flowers.</summary>
        public float S, Foot, Length, Size;
        /// <summary>Open runs from 0 for buds to 1. Lean is how far its tip bends to the right, in metres.</summary>
        public float Seed, Open, Show, Lean;
        public Vector3 Colour;
        /// <summary>How brightly the growing end shines, 0 to 1.</summary>
        public float Vigour;
    }

    /// <summary>A flower that has just burst.</summary>
    public struct Popped { public Vector3 Place, Colour; public float Size; }

    /// <summary>
    /// Flowers that the hands paint. A low sweep plants them along the foot of the walls: a slow one gives large blooms
    /// close together, and a fast one a long scatter of small ones. Sweeping upwards makes those near the hand climb after
    /// it, up the wall and over the ceiling, as fast as it goes. They sway, and lean towards a hand that is near.
    /// </summary>
    public sealed class Garden
    {
        // To be tuned by trying it. Metres and seconds.
        public const int Most = 360;
        public const float PlantBelow = 0.75f;
        private const float SlowSweep = 0.5f, FastSweep = 4, StillHand = 0.15f, SureReach = 0.5f;
        private const float CloseTogether = 0.10f, FarApart = 0.17f, Crowded = 0.09f, Nourish = 0.16f;
        private const float ClimbReach = 0.5f, ClimbSpeed = 0.35f, Longest = 3.9f, RestGrowth = 0.3f;
        private const float LeanReach = 0.8f, FurthestLean = 0.22f, WiltSeconds = 2.5f, FuseSpeed = 5;

        private sealed class Plant
        {
            public PlantLook Look;
            public float Goal, Speed, Wait, Fuse, Even, Lean, LeanSpeed;
            public bool Leaving;
        }

        private readonly WallMap _map;
        private readonly Random _random = new Random(11);
        private readonly List<Plant> _plants = new List<Plant>();
        private readonly PlantLook[] _looks = new PlantLook[Most];
        private readonly List<Popped> _popped = new List<Popped>();
        private float _leftBudget, _rightBudget;

        public Garden(WallMap map) { _map = map; }

        public int Count => _plants.Count;
        /// <summary>Those furthest up the wall at their foot come first, so that nearer ones cover them.</summary>
        public PlantLook[] Looks => _looks;
        /// <summary>Flowers that burst in the last update.</summary>
        public IReadOnlyList<Popped> Popped => _popped;
        /// <summary>How bright each burst should be, from 1 for a few flowers down to much less for a full garden.</summary>
        public float Glare { get; private set; } = 1;
        /// <summary>From 0 for bare walls to 1 for a full garden.</summary>
        public float Fullness => Math.Min(1, _plants.Count / 120f);

        /// <param name="paint">How much the hands plant and grow, 0 to 1.</param>
        /// <param name="air">The wind, which bends the stems.</param>
        public void Update(WallHands hands, in MusicState music, float paint, AirField air, float dt)
        {
            _popped.Clear();
            if (dt <= 0) return;
            if (paint > 0.5f)
            {
                Paint(hands.Left, ref _leftBudget, music);
                Paint(hands.Right, ref _rightBudget, music);
            }
            int shown = 0;
            for (int i = _plants.Count - 1; i >= 0; i--)
            {
                var p = _plants[i];
                if (!Grow(p, dt)) { _plants.RemoveAt(i); continue; }
                Bend(p, hands, paint, air, dt);
            }
            foreach (var p in _plants) _looks[shown++] = p.Look;
        }

        private void Paint(in WallHand hand, ref float budget, in MusicState music)
        {
            if (!hand.Known || hand.Reach < SureReach) { budget = 0; return; }
            float along = Math.Abs(hand.Speed.X), fast = Maths.Smooth((along - SlowSweep) / (FastSweep - SlowSweep));
            if (hand.Place.Y < PlantBelow && along > StillHand)
            {
                budget += Math.Abs(hand.Step.X);
                float apart = Maths.Lerp(CloseTogether, FarApart, fast);
                // Spread over the whole step, so that a fast sweep leaves no gaps.
                for (float back = budget - apart; budget >= apart; back -= apart, budget -= apart)
                    Sow(hand.Place.X - Math.Sign(hand.Step.X) * Math.Max(0, back) + 0.05f * (Next() - 0.5f), fast, music);
            }
            if (hand.Speed.Y < ClimbSpeed) return;
            foreach (var p in _plants)
            {
                float near = Math.Abs(_map.Across(p.Look.S, hand.Place.X)) / ClimbReach;
                if (near >= 1 || p.Leaving) continue;
                // It follows the hand, and a fast sweep carries it further by its own momentum.
                float top = hand.Place.Y + 0.08f + 0.16f * hand.Speed.Y - p.Look.Foot;
                Stretch(p, top * p.Even * (1 - 0.35f * near * near), 0.4f + 1.3f * hand.Speed.Y);
            }
        }

        private static void Stretch(Plant p, float length, float speed)
        {
            length = Math.Min(length, Longest);
            if (length <= p.Goal) return;
            p.Goal = length;
            p.Speed = Math.Max(p.Speed, speed);
        }

        private void Sow(float s, float fast, in MusicState music)
        {
            int near = 0;
            Plant smallest = null;
            foreach (var p in _plants)
                if (!p.Leaving && Math.Abs(_map.Across(p.Look.S, s)) < Crowded)
                {
                    near++;
                    if (smallest == null || p.Goal < smallest.Goal) smallest = p;
                }
            // Where there is no more room, going over them again makes them grow instead.
            if (near >= 3) { if (smallest.Goal < 1.1f) Stretch(smallest, smallest.Goal + Nourish, 0.6f); return; }
            Add(s, Maths.Lerp(1.35f, 0.7f, fast) * (0.8f + 0.4f * Next()), Maths.Lerp(0.42f, 0.24f, fast) * (0.7f + 0.8f * Next()), 0, music);
        }

        /// <summary>Flowers that come up by themselves, over the next few seconds.</summary>
        public void Seed(int count, in MusicState music, float overSeconds)
        {
            for (int i = 0; i < count; i++)
                Add((i + Next() - count / 2f) / count * _map.Around, 0.8f + 0.5f * Next(), 0.22f + 0.3f * Next(), overSeconds * Next(), music);
        }

        private void Add(float s, float size, float length, float wait, in MusicState music)
        {
            if (_plants.Count >= Most)
            {
                int oldest = 0;
                for (int i = 1; i < _plants.Count; i++) if (_plants[i].Look.Length < _plants[oldest].Look.Length) oldest = i;
                _plants.RemoveAt(oldest);
            }
            var plant = new Plant
            {
                Goal = length, Speed = 0.8f, Wait = wait, Even = 0.72f + 0.28f * Next(), Fuse = -1,
                Look = new PlantLook { S = _map.Across(0, s), Foot = 0.26f * Next() * Next() - 0.03f, Size = size, Seed = Next(), Show = 1, Colour = Blossom(music) }
            };
            int at = 0;
            while (at < _plants.Count && _plants[at].Look.Foot > plant.Look.Foot) at++;
            _plants.Insert(at, plant);
        }

        /// <summary>Colours that petals have, round those of the music.</summary>
        private Vector3 Blossom(in MusicState music)
        {
            float pick = Next(), hue = Maths.Wrap((pick < 0.45f ? music.PetalHue : music.PetalAccentHue) + 0.05f * (Next() - 0.5f)), full = 0.72f + 0.2f * Next();
            if (pick > 0.94f) { hue = 0.76f; full = 0.6f; }        // a few violets
            else if (pick > 0.78f) { hue = 0.12f; full = 0.12f; }  // and white ones
            return Maths.Colour(hue, full, 1);
        }

        /// <summary>Everything shoots upwards at once. The more has been planted, the higher.</summary>
        public void Surge()
        {
            foreach (var p in _plants)
                if (!p.Leaving) Stretch(p, p.Goal + (0.5f + 1.7f * Fullness) * (0.35f + 0.65f * p.Even * Next()), 2.4f + 1.5f * Next());
        }

        /// <summary>Every flower bursts, starting in front of the person and racing outwards round the room.</summary>
        public void Erupt()
        {
            Glare = 1 / Math.Max(1, MathF.Sqrt(_plants.Count / 14f));
            foreach (var p in _plants) if (p.Fuse < 0) p.Fuse = Math.Abs(p.Look.S) / FuseSpeed + 0.12f * Next();
        }

        /// <summary>All of it fades away.</summary>
        public void Wilt()
        {
            foreach (var p in _plants) p.Leaving = true;
        }

        private bool Grow(Plant p, float dt)
        {
            if (p.Fuse >= 0 && (p.Fuse -= dt) < 0)
            {
                if (p.Look.Length > 0.05f) Pop(p);
                return false;
            }
            if (p.Leaving && (p.Look.Show -= dt / WiltSeconds) <= 0) return false;
            if (p.Wait > 0) { p.Wait -= dt; return true; }
            float step = Math.Min(p.Goal - p.Look.Length, p.Speed * dt);
            // Slows down as it arrives, instead of stopping dead.
            step = Math.Max(0, Math.Min(step, (p.Goal - p.Look.Length) * Maths.Follow(dt, 0.12f) + 0.02f * dt));
            p.Look.Length += step;
            p.Speed += (RestGrowth - p.Speed) * Maths.Follow(dt, 1.5f);
            float vigour = Math.Clamp(step / dt / 1.5f, 0, 1);
            p.Look.Vigour += (vigour - p.Look.Vigour) * Maths.Follow(dt, vigour > p.Look.Vigour ? 0.05f : 0.6f);
            p.Look.Open += (1 - p.Look.Open) * Maths.Follow(dt, 0.9f);
            return true;
        }

        private void Bend(Plant p, WallHands hands, float paint, AirField air, float dt)
        {
            float wanted = 0;
            Lean(hands.Left);
            Lean(hands.Right);
            if (air.Moving) wanted += 0.3f * air.At(2 * MathF.PI * p.Look.S / _map.Around, p.Look.Foot + 0.6f * p.Look.Length).X;
            wanted = Math.Clamp(wanted, -0.6f, 0.6f) * Math.Min(1, p.Look.Length / 0.6f);
            // A springy stem, which swings a little before it settles.
            p.LeanSpeed += ((wanted - p.Lean) * 45 - p.LeanSpeed * 6) * Math.Min(dt, 0.04f);
            p.Lean = Math.Clamp(p.Lean + p.LeanSpeed * Math.Min(dt, 0.04f), -0.8f, 0.8f);
            p.Look.Lean = p.Lean;

            void Lean(in WallHand hand)
            {
                if (!hand.Known || hand.Reach < SureReach) return;
                float across = _map.Across(p.Look.S, hand.Place.X), up = hand.Place.Y - p.Look.Foot - p.Look.Length;
                float near = 1 - (across * across + up * up) / (LeanReach * LeanReach);
                if (near > 0) wanted += Math.Clamp(across, -FurthestLean, FurthestLean) * near * paint;
            }
        }

        private void Pop(Plant p)
        {
            // Tall plants burst in several places, up the whole of the stem.
            int bursts = 1 + (int)(p.Look.Length / 0.9f);
            for (int i = 0; i < bursts; i++)
                _popped.Add(new Popped { Place = _map.Place(p.Look.S, p.Look.Foot + p.Look.Length * (1 - i / (float)bursts)), Colour = p.Look.Colour, Size = p.Look.Size });
        }

        private float Next() => (float)_random.NextDouble();
    }
}
