using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// The petals that the laser figure breaks up into. They blossom along its lines, exactly where the light is about
    /// to give way, and burst out into the room, where the air carries them. When the light returns, they blow away.
    /// They are measured as AvatarPetals are, so that both can be drawn together.
    /// </summary>
    public sealed class LoosePetals
    {
        // To be tuned by eye. Metres and seconds.
        public const int Count = 1500;
        private const float ShortestHeld = 0.03f, LongestHeld = 0.16f, BlossomSeconds = 0.07f, GentleBurst = 1, SuddenBurst = 4;
        private const float RingInner = 2.0f, RingOuter = 3.2f, RingBottom = 0.3f, RingTop = 3.1f;
        private const float FrontShare = 0.75f, FrontHalfAngle = 1.05f; // most stay where the person faces
        private const float HomePull = 0.45f, FastestHome = 0.5f, DepthPull = 0.9f, EdgePush = 9, Flutter = 0.16f;
        private const float QuickToFollow = 0.12f, SlowToFollow = 0.45f, FastestStart = 2.5f;
        private const float GentleWind = 0.9f, SuddenWind = 2.6f, WindSeconds = 0.7f, ShortestAway = 1.8f, LongestAway = 4.2f, FadeSeconds = 1.4f;
        private const float LongestStep = 1 / 30f, EyeDistance = AvatarPetals.EyeDistance;
        private const float BreakWidth = 0.05f;
        private const int Pieces = 60;

        private enum Stage { Unseen, OnLine, Loose, Leaving }

        private struct One
        {
            public Stage Stage;
            /// <summary>Which of the figure's fading copies it grows on, and how far along the line, 0 to 1.</summary>
            public int Copy;
            public float Along, ComesAt, GoesAt;
            /// <summary>Where it likes to be: how far round, how high and how far out.</summary>
            public float HomeAngle, HomeHeight, HomeOut;
            public float Seed, Size, Tint, Follow;
            /// <summary>Measured from the person's feet.</summary>
            public Vector3 Place, Speed;
            public float Left, Wind, Show, Spin;
            public Vector3 Normal;
        }

        private static readonly float[] BreaksAt = PlanBreaks();
        private readonly One[] _all = new One[Count];
        private readonly Petal[] _petals = new Petal[Count];
        private readonly Random _random = new Random(7);
        private float _share, _time;
        private bool _breaking;
        private Task _work;

        public LoosePetals()
        {
            for (int i = 0; i < Count; i++)
            {
                float copy = Next(), along = Next();
                bool front = Next() < FrontShare;
                _all[i] = new One
                {
                    Copy = copy < 0.6f ? 0 : copy < 0.85f ? 1 : 2, Along = along,
                    ComesAt = BreaksAt[(int)(along * Spirograph.LinePoints) % Spirograph.LinePoints] - BreakWidth * Next(),
                    GoesAt = 0.85f * Next(),
                    HomeAngle = (2 * Next() - 1) * (front ? FrontHalfAngle : (float)Math.PI),
                    HomeHeight = Maths.Lerp(RingBottom + 0.1f, RingTop - 0.1f, Next()), HomeOut = Maths.Lerp(RingInner + 0.1f, RingOuter - 0.1f, Next()),
                    Seed = Next(), Size = 0.042f * (0.75f + 0.55f * Next()), Tint = Next(), Follow = Maths.Lerp(QuickToFollow, SlowToFollow, Next())
                };
            }
        }

        public Petal[] Petals => _petals;
        /// <summary>Whether there is anything to draw.</summary>
        public bool Visible { get; private set; }

        /// <summary>How strongly each point of a figure's line shows once this share of it has broken up.</summary>
        public static void FillLight(float share, float[] light)
        {
            for (int i = 0; i < light.Length; i++) light[i] = Math.Clamp((BreaksAt[i] - share) / BreakWidth, 0, 1);
        }

        /// <summary>The line gives way in short pieces, in no order.</summary>
        private static float[] PlanBreaks()
        {
            var random = new Random(3);
            var order = new float[Pieces];
            for (int i = 0; i < Pieces; i++) order[i] = 0.08f + 0.88f * i / (Pieces - 1);
            for (int i = Pieces - 1; i > 0; i--) { int j = random.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            var at = new float[Spirograph.LinePoints];
            for (int i = 0; i < at.Length; i++)
            {
                float x = i * Pieces / (float)at.Length;
                int k = (int)x;
                at[i] = Maths.Lerp(order[k], order[(k + 1) % Pieces], Maths.Smooth(x - k));
            }
            return at;
        }

        /// <param name="figures">The figure in the person's hands first, and then any left hanging.</param>
        /// <param name="share">How much of the figures has broken up, 0 to 1.</param>
        /// <param name="lively">How lively the person is, 0 to 1.</param>
        public void Update(IReadOnlyList<FigureLine> figures, float share, AirField air, float lively, float dt)
        {
            if (dt <= 0) return;
            if (share != _share) _breaking = share > _share;
            _share = share;
            _time += dt;
            Visible = false;
            if (share <= 0 && !AnyLeft()) return;

            int steps = Math.Max(1, (int)Math.Ceiling(dt / LongestStep));
            for (int i = 0; i < Count; i++)
            {
                ref var p = ref _all[i];
                Plan(ref p, lively);
                if (p.Stage == Stage.Unseen) { _petals[i] = default; continue; }
                if (p.Stage == Stage.OnLine) Ride(ref p, FigureFor(i, figures), dt);
                else for (int k = 0; k < steps; k++) Fly(ref p, air, dt / steps);

                Visible = true;
                _petals[i] = new Petal
                {
                    Place = p.Place - new Vector3(0, 0, EyeDistance), Size = p.Size, Normal = p.Normal, Along = -Vector3.UnitY,
                    Loose = 1, Show = p.Show, Tint = p.Tint, Spin = p.Spin, Seed = p.Seed, Lit = 1, Width = 0.42f, Ruffle = 1
                };
            }
        }

        /// <summary>
        /// Does the same as Update beside the rest of the frame's work. Until Finish is called, nothing else may be read
        /// from here, and the figures and the air must be left alone.
        /// </summary>
        public void Begin(IReadOnlyList<FigureLine> figures, float share, AirField air, float lively, float dt)
        {
            Finish();
            if (share <= 0 && !Visible) Update(figures, share, air, lively, dt);
            else _work = Task.Run(() => Update(figures, share, air, lively, dt));
        }

        public void Finish()
        {
            var work = _work;
            _work = null;
            work?.GetAwaiter().GetResult();
        }

        private bool AnyLeft()
        {
            foreach (var p in _all) if (p.Stage != Stage.Unseen) return true;
            return false;
        }

        private static FigureLine FigureFor(int i, IReadOnlyList<FigureLine> figures) =>
            figures.Count > 1 && i % 5 > 2 ? figures[1 + i / 5 % (figures.Count - 1)] : figures[0];

        private void Plan(ref One p, float lively)
        {
            if (_breaking && _share >= p.ComesAt)
            {
                if (p.Stage == Stage.Leaving) p.Stage = Stage.Loose; // called back while still in sight
                else if (p.Stage == Stage.Unseen)
                {
                    p.Stage = Stage.OnLine;
                    p.Left = Maths.Lerp(ShortestHeld, LongestHeld, Next()) * (1 - 0.5f * lively);
                    p.Show = 0;
                    p.Spin = 0;
                    p.Speed = Vector3.Zero;
                }
            }
            else if (!_breaking && _share <= p.GoesAt && (p.Stage == Stage.OnLine || p.Stage == Stage.Loose))
            {
                p.Stage = Stage.Leaving;
                p.Left = Maths.Lerp(ShortestAway, LongestAway, Next());
                p.Wind = Maths.Lerp(GentleWind, SuddenWind, lively) * (0.7f + 0.6f * Next());
            }
        }

        /// <summary>Blossoms on the line and moves with it, and then bursts away from the middle, with the speed it had as well.</summary>
        private void Ride(ref One p, FigureLine figure, float dt)
        {
            var place = figure.At(p.Copy, p.Along);
            if (p.Show > 0)
            {
                var speed = (place - p.Place) / dt;
                float fast = speed.Length();
                if (fast > FastestStart) speed *= FastestStart / fast;
                p.Speed += (speed - p.Speed) * Maths.Follow(dt, 0.08f);
            }
            p.Place = place;
            p.Normal = ToPerson(p.Place);
            p.Show = Math.Min(1, p.Show + dt / BlossomSeconds);
            p.Left -= dt;
            if (p.Left > 0) return;
            p.Stage = Stage.Loose;
            var outwards = place - figure.Copy(p.Copy).Centre;
            p.Speed += outwards / Math.Max(outwards.Length(), 0.05f) * Maths.Lerp(GentleBurst, SuddenBurst, Next())
                + new Vector3(Next() - 0.5f, Next() - 0.4f, Next() - 0.5f) * 1.2f;
        }

        private void Fly(ref One p, AirField air, float dt)
        {
            float r = MathF.Sqrt(p.Place.X * p.Place.X + p.Place.Z * p.Place.Z), angle = MathF.Atan2(p.Place.X, p.Place.Z);
            var outwards = r > 1e-3f ? new Vector3(p.Place.X / r, 0, p.Place.Z / r) : Vector3.UnitZ;
            var round = new Vector3(outwards.Z, 0, -outwards.X);
            float phase = 2 * MathF.PI * p.Seed;
            var gust = air.At(angle, p.Place.Y);
            var wanted = round * gust.X + new Vector3(
                Flutter * MathF.Sin(1.3f * _time + phase + 2 * p.Place.Y),
                gust.Y + 0.7f * Flutter * MathF.Sin(1.9f * _time + 2.3f * phase),
                0.5f * Flutter * MathF.Cos(1.1f * _time + 1.7f * phase));
            wanted += outwards * (DepthPull * (p.HomeOut - r) + EdgePush * (Math.Max(0, RingInner - r) - Math.Max(0, r - RingOuter)));
            wanted.Y += EdgePush * (Math.Max(0, RingBottom - p.Place.Y) - Math.Max(0, p.Place.Y - RingTop));

            if (p.Stage == Stage.Leaving)
            {
                p.Left -= dt;
                wanted += (round + new Vector3(0, 0.22f, 0)) * p.Wind;
                p.Speed += (wanted - p.Speed) * Maths.Follow(dt, WindSeconds);
                if (p.Left <= 0) p.Show -= dt / FadeSeconds;
                if (p.Show <= 0) { p.Stage = Stage.Unseen; p.Show = 0; }
            }
            else
            {
                float turn = Turn(p.HomeAngle - angle) * r;
                wanted += round * Math.Clamp(HomePull * turn, -FastestHome, FastestHome);
                wanted.Y += Math.Clamp(HomePull * (p.HomeHeight - p.Place.Y), -FastestHome, FastestHome);
                p.Speed += (wanted - p.Speed) * Maths.Follow(dt, p.Follow);
                p.Show = Math.Min(1, p.Show + dt / BlossomSeconds);
            }
            p.Place += p.Speed * dt;
            var normal = Vector3.Lerp(p.Normal, ToPerson(p.Place), Maths.Follow(dt, 0.4f));
            p.Normal = normal.LengthSquared() > 0.01f ? Vector3.Normalize(normal) : ToPerson(p.Place);
            p.Spin = Turn(p.Spin + (0.6f + 1.8f * p.Speed.Length()) * dt);
        }

        /// <summary>Level, so that it is never the same as the way the petal points.</summary>
        private static Vector3 ToPerson(Vector3 place)
        {
            var d = new Vector3(-place.X, 0, -place.Z);
            float l = d.Length();
            return l > 1e-3f ? d / l : -Vector3.UnitZ;
        }

        /// <summary>The same angle, within half a turn either way.</summary>
        private static float Turn(float angle) => angle > MathF.PI ? angle - 2 * MathF.PI : angle < -MathF.PI ? angle + 2 * MathF.PI : angle;

        private float Next() => (float)_random.NextDouble();
    }
}
