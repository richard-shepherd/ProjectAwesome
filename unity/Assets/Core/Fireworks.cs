using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectAwesome.Core
{
    public enum BurstKind { Ball, Ring, Willow, Flower }

    /// <summary>One firework, as the graphics card needs it. It works out every spark by itself.</summary>
    public struct Burst
    {
        public Vector3 Place;
        /// <summary>Seconds since it burst. Less than 0 while it is still climbing.</summary>
        public float Age;
        public Vector3 Colour;
        /// <summary>How far its sparks fly, in metres.</summary>
        public float Size;
        public Vector3 From;
        /// <summary>How long it climbs. 0 if it bursts where it is.</summary>
        public float Flight;
        public float Seed, Kind, Bright, Life;
    }

    /// <summary>
    /// Fireworks, thrown by a quick upward sweep of either hand. They leave at once and burst on the beat, near where
    /// the hand ends up. An easy throw makes a drooping willow, and a hard one a large ball or ring.
    /// </summary>
    public sealed class Fireworks
    {
        // To be tuned by trying it. Metres and seconds, as it would be at the wall.
        public const int Most = 200;
        private const float ThrowSpeed = 2.4f, HardThrow = 6, ReadyAgain = 1.2f, ShortestFlight = 0.4f, SteerSeconds = 0.35f, SureReach = 0.4f;
        private const float Beyond = 1.7f; // times further away than the wall

        private sealed class Thrown { public int Slot; public bool Right; public float Highest; }

        private readonly WallMap _map;
        private readonly Random _random = new Random(5);
        private readonly Burst[] _all = new Burst[Most];
        private readonly List<Thrown> _climbing = new List<Thrown>();
        private bool _leftReady = true, _rightReady = true;

        public Fireworks(WallMap map) { _map = map; }

        public Burst[] All => _all;
        public bool Visible { get; private set; }
        public int Launched { get; private set; }

        /// <param name="throwing">Whether the hands throw them now, 0 to 1. Those already in the air carry on.</param>
        public void Update(WallHands hands, in MusicState music, float throwing, float dt)
        {
            if (dt <= 0) return;
            Visible = false;
            for (int i = 0; i < Most; i++)
            {
                ref var b = ref _all[i];
                if (b.Life <= 0) continue;
                b.Age += dt;
                if (b.Age > b.Life) b = default; else Visible = true;
            }
            for (int i = _climbing.Count - 1; i >= 0; i--)
                if (!Steer(_climbing[i], _climbing[i].Right ? hands.Right : hands.Left)) _climbing.RemoveAt(i);
            Throw(hands.Left, false, ref _leftReady, music, throwing);
            Throw(hands.Right, true, ref _rightReady, music, throwing);
        }

        private void Throw(in WallHand hand, bool right, ref bool ready, in MusicState music, float throwing)
        {
            if (!hand.Known) { ready = false; return; }
            if (hand.Speed.Y < ReadyAgain) ready = true;
            if (!ready || throwing < 0.5f || hand.Reach < SureReach || hand.Speed.Y < ThrowSpeed) return;
            ready = false;
            float hard = Maths.Smooth((hand.Speed.Y - ThrowSpeed) / (HardThrow - ThrowSpeed));
            var foot = _map.Place(hand.Place.X, 0);
            int slot = Add(new Burst
            {
                Place = Out(hand.Pointing), From = Room.Eye + (foot - Room.Eye) * Beyond, Flight = FlightTo(music), Colour = Colour(music),
                Seed = Next(), Kind = (int)(hard < 0.25f ? BurstKind.Willow : Next() < 0.35f ? BurstKind.Ring : BurstKind.Ball),
                Size = Maths.Lerp(0.95f, 1.9f, hard) * (0.85f + 0.3f * Next()), Bright = 1, Life = hard < 0.25f ? 3.4f : 2.4f
            });
            _climbing.Add(new Thrown { Slot = slot, Right = right, Highest = hand.Place.Y });
            Launched++;
        }

        /// <summary>For a moment after the throw, it goes on following the hand upwards.</summary>
        private bool Steer(Thrown t, in WallHand hand)
        {
            ref var b = ref _all[t.Slot];
            if (b.Age >= 0 || b.Age + b.Flight > SteerSeconds || !hand.Known) return false;
            if (hand.Place.Y > t.Highest) { t.Highest = hand.Place.Y; b.Place = Out(hand.Pointing); }
            return true;
        }

        /// <summary>A burst without a throw, such as from a flower.</summary>
        /// <param name="bright">Less than 1 when many go off together, so that their colours do not add up to white.</param>
        public void Pop(in Popped flower, float bright = 1)
        {
            Add(new Burst
            {
                Place = Room.Eye + (flower.Place - Room.Eye) * 1.2f, Colour = flower.Colour, Seed = Next(), Kind = (int)BurstKind.Flower,
                Size = 0.55f * flower.Size + 0.25f * Next(), Bright = 0.6f * bright, Life = 2.2f + 0.6f * Next()
            });
        }

        /// <summary>Until the first half beat that leaves it time to climb.</summary>
        public static float FlightTo(in MusicState music)
        {
            if (!(music.BeatSeconds > 0)) return ShortestFlight;
            float half = music.BeatSeconds / 2, wait = (float)(Math.Ceiling(music.Beat * 2) - music.Beat * 2) * half;
            while (wait < ShortestFlight) wait += half;
            return wait;
        }

        private Room Room => _map.Room;
        private Vector3 Out(Vector3 direction)
        {
            var place = _map.Find(direction);
            return Room.Eye + (_map.Place(place.X, place.Y) - Room.Eye) * Beyond;
        }

        private Vector3 Colour(in MusicState music)
        {
            float pick = Next();
            float hue = pick < 0.3f ? music.PetalHue : pick < 0.5f ? music.PetalAccentHue : pick < 0.7f ? 0.12f : pick < 0.85f ? 0.55f : 0.8f;
            return Maths.Colour(Maths.Wrap(hue + 0.04f * (Next() - 0.5f)), 0.8f, 1);
        }

        private int Add(Burst b)
        {
            int slot = 0;
            for (int i = 0; i < Most; i++)
            {
                if (_all[i].Life <= 0) { slot = i; break; }
                if (_all[i].Age > _all[slot].Age) slot = i;
            }
            _climbing.RemoveAll(t => t.Slot == slot);
            b.Age = -b.Flight;
            _all[slot] = b;
            Visible = true;
            return slot;
        }

        private float Next() => (float)_random.NextDouble();
    }
}
