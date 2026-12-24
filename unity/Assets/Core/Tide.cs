using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// The water against the walls, as if the room were a glass box standing in the sea. The tide sets how high it is, from
    /// below the floor to right over the ceiling, which puts the person under water. The hands move it: it climbs after a
    /// raised hand, and falls back when that drops. Waves then run on round the room and meet behind the person.
    /// </summary>
    public sealed class Tide
    {
        // To be tuned by trying it. Metres and seconds.
        public const int Columns = 128;
        public const float Out = -0.25f, Middle = 1.5f, Over = 5.6f, MiddleTide = 0.6f;
        private const float WaveSpeed = 2.7f, Settle = 1.5f, Drag = 0.6f, Step = 1 / 120f, HandWidth = 0.5f, Pull = 60, Grip = 7;
        private const float HighestWave = 2.6f, DeepestTrough = 0.9f, Bow = 0.9f, FoamSeconds = 1.1f, SureReach = 0.35f, LiftsAll = 1.1f;
        private const float DriftSpeed = 0.9f, DriftSeconds = 0.9f, RushSpeed = 6.5f, RushSeconds = 1.3f;

        private readonly WallMap _map;
        private readonly float _apart;
        private readonly float[] _wave = new float[Columns], _speed = new float[Columns], _foam = new float[Columns];
        private readonly Vector2[] _looks = new Vector2[Columns];
        private readonly Random _random = new Random(31);
        private float _level = Out, _rush, _left, _time;

        public Tide(WallMap map) { _map = map; _apart = map.Around / Columns; }

        /// <summary>For each column, going round the room as S does in WallMap: how high the water is, and how much foam is on it.</summary>
        public Vector2[] Looks => _looks;
        /// <summary>How high the water is without its waves.</summary>
        public float Level => _level;
        /// <summary>From 0 with the head above the water to 1 when all of it is under.</summary>
        public float Under => Maths.Smooth((_level - Middle) / (_map.Room.Height + 0.9f - Middle));
        public bool Visible { get; private set; }

        /// <summary>How high the water stands for an amount of tide from 0 to 1.</summary>
        public static float Height(float tide) => tide <= MiddleTide ? Maths.Lerp(Out, Middle, tide / MiddleTide) : Maths.Lerp(Middle, Over, (tide - MiddleTide) / (1 - MiddleTide));

        /// <summary>A great wave breaks: the water goes to where the music wants it in a rush, all in foam.</summary>
        public void Break(float strength = 1)
        {
            _rush = RushSeconds * strength;
            for (int i = 0; i < Columns; i++)
            {
                _foam[i] = Math.Max(_foam[i], strength);
                _speed[i] += strength * (1.2f + 2.2f * (float)_random.NextDouble());
            }
        }

        public float At(float s)
        {
            float x = s / _apart;
            int i = (int)MathF.Floor(x);
            return Maths.Lerp(_looks[Wrap(i)].X, _looks[Wrap(i + 1)].X, x - i);
        }

        /// <summary>How fast the water rises there, in metres a second.</summary>
        public float Rising(float s) => _speed[Wrap((int)MathF.Round(s / _apart))];

        /// <param name="tide">Where it should stand, 0 to 1.</param>
        /// <param name="grip">How much the hands move it, 0 to 1.</param>
        public void Update(WallHands hands, in MusicState music, float tide, float grip, float dt)
        {
            if (dt <= 0) return;
            _time += dt;
            _rush = Math.Max(0, _rush - dt);
            bool rushing = _rush > 0;
            float goal = Height(Math.Clamp(tide, 0, 1)), fastest = rushing ? RushSpeed : DriftSpeed;
            _level += Math.Clamp((goal - _level) * Maths.Follow(dt, rushing ? 0.12f : DriftSeconds), -fastest * dt, fastest * dt);

            // In small steps, so that a slow frame cannot make it run away.
            for (_left += Math.Min(dt, 0.1f); _left >= Step; _left -= Step) Move(hands, grip);
            Visible = false;
            for (int i = 0; i < Columns; i++)
            {
                _foam[i] = Math.Min(1, _foam[i] + dt * Math.Max(0, Math.Abs(_speed[i]) - 0.35f) * 1.3f) * (1 - Maths.Follow(dt, FoamSeconds));
                // Waves in time with the music, two round the room each way, so that it never lies dead flat.
                float round = 2 * MathF.PI * i / Columns, beat = (float)(music.Beat * Math.PI / 4 % (2 * Math.PI));
                float swell = (0.02f + 0.05f * music.Intensity) * (MathF.Sin(3 * round + beat) + 0.6f * MathF.Sin(5 * round - 1.3f * _time));
                _looks[i] = new Vector2(_level + _wave[i] + swell, _foam[i]);
                if (_looks[i].X > 0) Visible = true;
            }
        }

        private void Move(WallHands hands, float grip)
        {
            for (int i = 0; i < Columns; i++)
            {
                float curve = (_wave[Wrap(i - 1)] - 2 * _wave[i] + _wave[Wrap(i + 1)]) / (_apart * _apart);
                _speed[i] += (WaveSpeed * WaveSpeed * curve - Settle * _wave[i] - Drag * _speed[i]) * Step;
            }
            if (_level < _map.Room.Height) { Push(hands.Left, grip); Push(hands.Right, grip); }
            float total = 0;
            for (int i = 0; i < Columns; i++)
            {
                _wave[i] = Math.Clamp(_wave[i] + _speed[i] * Step, -DeepestTrough, HighestWave);
                total += _wave[i];
            }
            // Water that rises in one place comes from everywhere else, so all of it together stays level.
            float slip = total / Columns * 0.02f;
            for (int i = 0; i < Columns; i++) _wave[i] -= slip;
        }

        private void Push(in WallHand hand, float grip)
        {
            if (!hand.Known || hand.Reach < SureReach || grip <= 0) return;
            // The further out the tide is, the less there is to lift.
            float there = grip * Math.Clamp((_level - Out) / LiftsAll, 0, 1);
            if (there <= 0) return;
            float lift = Math.Clamp(hand.Place.Y + 0.1f - _level, -0.45f, HighestWave) * there, sweep = Math.Clamp(hand.Speed.X, -6, 6);
            int middle = (int)MathF.Round(hand.Place.X / _apart), reach = (int)(2.4f * HandWidth / _apart);
            for (int k = -reach; k <= reach; k++)
            {
                int i = Wrap(middle + k);
                float x = _map.Across(hand.Place.X, i * _apart) / HandWidth, near = MathF.Exp(-x * x);
                _speed[i] += near * hand.Reach * grip * ((lift - _wave[i]) * Pull - _speed[i] * Grip) * Step;
                // It piles up ahead of a sweep and is drawn down behind it.
                _speed[i] += near * hand.Reach * there * Bow * sweep * x * Math.Abs(sweep) * Step;
            }
        }

        private static int Wrap(int i) => (i % Columns + Columns) % Columns;
    }
}
