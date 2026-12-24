using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>The few numbers that describe one figure.</summary>
    public struct SpirographState
    {
        /// <summary>Unit direction from the eye.</summary>
        public Vector3 Direction;
        /// <summary>The figure's own "right", carried along as it moves so that it never whips round overhead.</summary>
        public Vector3 Right;
        /// <summary>Radius in metres, as it would appear at the wall.</summary>
        public float Size;
        /// <summary>Rotation in radians, and its speed per second.</summary>
        public float Angle, Spin;
        /// <summary>Number of loops. Values between whole numbers blend the neighbouring shapes.</summary>
        public float Loops;
        /// <summary>0 is a plain ring, 1 is deep loops that pass through the centre.</summary>
        public float Openness;
        /// <summary>Recent movement, 0 to 1.</summary>
        public float Energy;
        public float Hue, Brightness;
        /// <summary>Slow internal time, so the figure keeps changing when left alone.</summary>
        public float Drift;
    }

    public static class Spirograph
    {
        public const float MinLoops = 2, MaxLoops = 14;

        /// <summary>The nearest direction to the previous "right" that is square to the direction faced.</summary>
        public static Vector3 RightFor(Vector3 direction, Vector3 previous)
        {
            foreach (var candidate in new[] { previous, Vector3.Cross(Vector3.UnitY, direction), Vector3.UnitX })
            {
                var right = candidate - direction * Vector3.Dot(candidate, direction);
                if (right.LengthSquared() > 1e-4f) return Vector3.Normalize(right);
            }
            return Vector3.UnitZ;
        }

        /// <summary>How many points make up a figure's line. The last joins back to the first.</summary>
        public const int LinePoints = 900;
        private static readonly Vector2[] Circles = MakeCircles();

        /// <summary>
        /// Fills in the points of the closed curve, before it is turned by the figure's angle. X and Y are in the
        /// figure's plane, Z is depth.
        /// </summary>
        public static void FillLine(in SpirographState s, Vector3[] line)
        {
            // Both neighbours are closed curves, so any blend of them is closed as well.
            int whole = (int)Math.Floor(s.Loops);
            float blend = Maths.Smooth(s.Loops - whole);
            float inner = s.Openness * 0.5f, outer = 1 - inner;
            var drift = Circle(s.Drift);
            for (int i = 0; i < LinePoints; i++)
            {
                Vector2 a = Circles[i], lower = Circles[(whole - 1) * i % LinePoints], upper = Circles[whole * i % LinePoints];
                line[i] = new Vector3(
                    outer * a.X + inner * Maths.Lerp(lower.X, upper.X, blend),
                    outer * a.Y - inner * Maths.Lerp(lower.Y, upper.Y, blend),
                    // The sine of twice the angle, plus the drift.
                    0.35f * (2 * a.X * a.Y * drift.X + (a.X * a.X - a.Y * a.Y) * drift.Y));
            }
        }

        private static Vector2[] MakeCircles()
        {
            var circles = new Vector2[LinePoints];
            for (int i = 0; i < LinePoints; i++) circles[i] = Circle(2 * Math.PI * i / LinePoints);
            return circles;
        }

        internal static Vector2 Circle(double angle) => new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
    }

    /// <summary>
    /// Turns movement into changes in the live figure. Movement always acts at once; the music only
    /// adds to it and sets limits.
    /// </summary>
    public sealed class SpirographController
    {
        // To be tuned by eye and hand.
        private const float FollowSeconds = 0.06f, SizeSeconds = 0.12f, LoopsSeconds = 0.1f;
        private const float EnergyRise = 0.08f, EnergyFall = 1.2f, FullEnergySpeed = 3f;
        private const float RestSpin = 0.25f, SpinSettleSeconds = 5f, SpinPerTurn = 5f, MaxSpin = 9f, SwirlPerTurn = 0.35f;
        private const float TurnRise = 0.08f, TurnFall = 0.6f, SlowTurn = 0.5f, SureTurn = 2f, LoopsPerWinding = 3f;
        private const float LoopsPerTurn = 9f, MinSize = 0.25f, MaxSize = 1.5f;

        private SpirographState _s;
        private Vector3 _pointing;
        private float _loopsTarget = 5;
        private bool _started;

        public SpirographState State => _s;

        public SpirographState Update(in BodyInput body, in MusicState music, float dt)
        {
            if (!_started)
            {
                _started = true;
                _pointing = body.Pointing;
                _s = new SpirographState { Direction = body.Pointing, Right = Spirograph.RightFor(body.Pointing, Vector3.Zero), Loops = _loopsTarget, Spin = RestSpin, Size = SizeFor(body.Spread) };
            }
            if (dt <= 0) return _s;

            var (turn, lift) = Movement(_pointing, body.Pointing);
            _pointing = body.Pointing;
            float speed = (float)Math.Sqrt(turn * turn + lift * lift) / dt;

            float energy = Math.Min(1, Math.Max(speed / FullEnergySpeed, body.Speed));
            _s.Energy += (energy - _s.Energy) * Maths.Follow(dt, energy > _s.Energy ? EnergyRise : EnergyFall);

            if (body.Holding)
            {
                _s.Spin -= turn * SpinPerTurn;
                _loopsTarget = Math.Clamp(_loopsTarget + lift * LoopsPerTurn, Spirograph.MinLoops, Spirograph.MaxLoops);
            }
            else
            {
                _s.Direction = Vector3.Normalize(Vector3.Lerp(_s.Direction, body.Pointing, Maths.Follow(dt, FollowSeconds)) + body.Pointing * 1e-4f);
                _s.Right = Spirograph.RightFor(_s.Direction, _s.Right);
                _s.Spin -= turn * SwirlPerTurn;
                float rest = _s.Spin < 0 ? -RestSpin : RestSpin;
                _s.Spin += (rest - _s.Spin) * Maths.Follow(dt, SpinSettleSeconds);
            }
            Wind(body.Turned, dt);
            _s.Spin = Math.Clamp(_s.Spin, -MaxSpin, MaxSpin);
            _s.Loops += (_loopsTarget - _s.Loops) * Maths.Follow(dt, LoopsSeconds);
            _s.Size += (SizeFor(body.Spread) - _s.Size) * Maths.Follow(dt, SizeSeconds);
            Animate(ref _s, music, dt);
            return _s;
        }

        /// <summary>Turning the hands about each other spins the figure, and winds loops on (clockwise) or off.</summary>
        private void Wind(float turned, float dt)
        {
            _loopsTarget = Math.Clamp(_loopsTarget - turned * LoopsPerWinding, Spirograph.MinLoops, Spirograph.MaxLoops);
            float rate = turned / dt;
            float grip = Maths.Smooth((Math.Abs(rate) - SlowTurn) / (SureTurn - SlowTurn));
            // The spin catches up with the hands at once, but lets go of them slowly, so a flick carries on.
            bool slowing = rate * _s.Spin > 0 && Math.Abs(rate) < Math.Abs(_s.Spin);
            _s.Spin += (rate - _s.Spin) * grip * Maths.Follow(dt, slowing ? TurnFall : TurnRise);
        }

        /// <summary>Keeps a figure alive that nobody is controlling.</summary>
        public static void Animate(ref SpirographState s, in MusicState music, float dt)
        {
            s.Angle = (float)Math.IEEERemainder(s.Angle + s.Spin * dt, 2 * Math.PI);
            s.Drift = (float)Math.IEEERemainder(s.Drift + 0.4f * dt, 2 * Math.PI);
            s.Openness = Math.Clamp(0.55f + 0.15f * (float)Math.Sin(s.Drift) + 0.3f * s.Energy, 0, 1);
            s.Brightness = 0.35f + 0.45f * music.Intensity + 0.4f * s.Energy;
            s.Hue = Maths.LerpHue(0, music.Hue + 0.08f * (float)Math.Sin(s.Drift), 1);
        }

        private static float SizeFor(float spread) => Maths.Lerp(MinSize, MaxSize, Math.Clamp(spread, 0, 1));

        /// <summary>Angular movement between two directions, in radians: to the right, and upwards.</summary>
        private static (float turn, float lift) Movement(Vector3 from, Vector3 to)
        {
            // Measured along the view, not as compass bearings, which would run wild when pointing straight up.
            var right = Vector3.Cross(Vector3.UnitY, from);
            right = right.LengthSquared() > 1e-4f ? Vector3.Normalize(right) : Vector3.UnitX;
            var up = Vector3.Cross(from, right);
            var d = to - from;
            return (Vector3.Dot(d, right), Vector3.Dot(d, up));
        }
    }

    /// <summary>A figure as it is drawn: the points of its line, and fainter copies of it receding behind the wall.</summary>
    public sealed class FigureLine
    {
        public const int Copies = 5;
        private const float CopySpacing = 0.45f, CopyDelay = 0.09f;

        public readonly Vector3[] Points = new Vector3[Spirograph.LinePoints];
        private readonly FigurePlacement[] _copies = new FigurePlacement[Copies];

        public SpirographState State { get; private set; }
        /// <summary>The beat, stronger in fuller music.</summary>
        public float Pulse { get; private set; }
        /// <summary>How far back the copies go, and how strong they are.</summary>
        public float Reach { get; private set; }

        public void Set(in SpirographState s, Room room, in MusicState music)
        {
            State = s;
            Spirograph.FillLine(s, Points);
            Pulse = music.Pulse * (0.4f + 0.6f * music.Intensity);
            // Livelier movement and fuller music both send the copies further back.
            Reach = 0.35f + 0.65f * Math.Max(music.Intensity, s.Energy);
            for (int i = 0; i < Copies; i++)
                _copies[i] = new FigurePlacement(s, room, Beyond(i), 1 + 0.10f * Pulse, s.Angle - s.Spin * CopyDelay * i);
        }

        /// <summary>How far away a copy is. 1 is at the wall.</summary>
        public float Beyond(int copy) => 1.05f + CopySpacing * copy * Reach;
        public FigurePlacement Copy(int copy) => _copies[copy];

        /// <summary>A place in the room on one copy's line.</summary>
        /// <param name="along">From 0 to 1, all the way round.</param>
        public Vector3 At(int copy, float along)
        {
            float x = along * Points.Length;
            int i = (int)x % Points.Length;
            return _copies[copy].Place(Vector3.Lerp(Points[i], Points[(i + 1) % Points.Length], x - (int)x));
        }
    }

    /// <summary>Where a figure sits in the room. Its points are measured from Centre, along its own three axes.</summary>
    public readonly struct FigurePlacement
    {
        public readonly Vector3 Right, Up, Forward;
        /// <summary>From the eye to the figure's centre, along Forward.</summary>
        public readonly float Distance;
        /// <summary>Metres for each unit of the curve, across the figure and in depth.</summary>
        public readonly float Radius, Depth;
        private readonly Vector3 _eye;

        /// <param name="beyond">1 puts the figure at the wall. Larger values put it further away, behind the wall.</param>
        /// <param name="angle">The figure's rotation, in radians.</param>
        public FigurePlacement(in SpirographState s, Room room, float beyond, float scale, float angle)
        {
            _eye = room.Eye;
            Forward = s.Direction;
            var right = Spirograph.RightFor(Forward, s.Right);
            var up = Vector3.Cross(Forward, right);
            var turned = Spirograph.Circle(angle);
            Right = right * turned.X + up * turned.Y;
            Up = up * turned.X - right * turned.Y;
            // A sphere rather than the walls themselves, so the figure does not lurch in distance at corners.
            Distance = 0.5f * Math.Max(room.Width, room.Depth) * beyond;
            Radius = s.Size * scale;
            Depth = 0.6f * Radius;
        }

        public Vector3 Centre => _eye + Forward * Distance;
        public Vector3 Place(Vector3 p) => Centre + (Right * p.X + Up * p.Y) * Radius + Forward * (p.Z * Depth);
    }
}
