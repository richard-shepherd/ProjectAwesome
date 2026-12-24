using System;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// Flames all round the foot of the walls. The hands raise them: fire climbs to wherever a hand is held, and a quick
    /// sideways sweep sends a wave of it running on round the room. It leaps a little with every beat.
    /// </summary>
    public sealed class WallFire
    {
        // To be tuned by trying it. Metres and seconds.
        public const int Columns = 128;
        private const int MostWaves = 10;
        private const float Low = 0.32f, BeatLeap = 0.14f, HandWidth = 0.55f, RiseSeconds = 0.09f, FallSeconds = 0.75f, Tallest = 4.1f;
        private const float WaveSweep = 3, WaveAgain = 1.4f, WaveSpeed = 5.5f, WaveSeconds = 2.4f, WaveWidth = 0.5f, FlareSeconds = 0.9f;

        private struct Wave { public float Place, Speed, Height, Left; }

        private readonly WallMap _map;
        private readonly float[] _heights = new float[Columns];
        private readonly Wave[] _waves = new Wave[MostWaves];
        private int _nextWave;
        private bool _leftReady = true, _rightReady = true;
        private float _flare;

        public WallFire(WallMap map) { _map = map; }

        /// <summary>How high the flames reach in each column, going round the room as S does in WallMap, from S = 0.</summary>
        public float[] Heights => _heights;
        public bool Visible { get; private set; }
        public int Waves { get; private set; }

        /// <summary>It all leaps up at once, as when the walls break.</summary>
        public void Flare() => _flare = 1;

        /// <param name="level">How much fire there is, 0 to 1.</param>
        public void Update(WallHands hands, in MusicState music, float level, float dt)
        {
            if (dt <= 0) return;
            Sweep(hands.Left, ref _leftReady, level);
            Sweep(hands.Right, ref _rightReady, level);
            for (int i = 0; i < MostWaves; i++)
            {
                if (_waves[i].Left <= 0) continue;
                _waves[i].Left -= dt;
                _waves[i].Place += _waves[i].Speed * dt;
            }
            _flare = Math.Max(0, _flare - dt / FlareSeconds);

            Visible = false;
            float rest = level * (Low * (0.5f + 0.7f * music.Intensity) + BeatLeap * music.Pulse + 1.9f * _flare * _flare), step = _map.Around / Columns;
            for (int i = 0; i < Columns; i++)
            {
                float s = i * step;
                float goal = Math.Max(rest, level * Math.Max(Raised(hands.Left, s), Raised(hands.Right, s)));
                foreach (var w in _waves)
                    if (w.Left > 0) goal = Math.Max(goal, level * w.Height * Math.Min(1, 1.6f * w.Left / WaveSeconds) * Hill(_map.Across(w.Place, s) / WaveWidth));
                _heights[i] += (goal - _heights[i]) * Maths.Follow(dt, goal > _heights[i] ? RiseSeconds : FallSeconds);
                if (_heights[i] > 0.02f) Visible = true;
            }
        }

        private float Raised(in WallHand hand, float s) =>
            !hand.Known || hand.Reach < 0.3f ? 0 : Math.Min(Tallest, hand.Place.Y + 0.35f) * Hill(_map.Across(hand.Place.X, s) / HandWidth);

        private void Sweep(in WallHand hand, ref bool ready, float level)
        {
            float speed = Math.Abs(hand.Speed.X);
            if (!hand.Known) { ready = false; return; }
            if (speed < WaveAgain) ready = true;
            if (!ready || level < 0.5f || hand.Reach < 0.3f || speed < WaveSweep || speed < Math.Abs(hand.Speed.Y)) return;
            ready = false;
            _waves[_nextWave] = new Wave { Place = hand.Place.X, Speed = Math.Sign(hand.Speed.X) * WaveSpeed, Height = Math.Clamp(hand.Place.Y + 0.3f, 0.9f, 2.6f), Left = WaveSeconds };
            _nextWave = (_nextWave + 1) % MostWaves;
            Waves++;
        }

        private static float Hill(float x) => MathF.Exp(-x * x);
    }
}
