using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// Long hair with weight and momentum. It lifts away from the scalp, then falls round the head and shoulders.
    /// Nothing about how it swings is scripted: it is thrown about by the head, so circling the head windmills it.
    /// </summary>
    public sealed class AvatarHair
    {
        public const int Strands = 26, Nodes = 13;

        // To be tuned by eye. Metres and seconds.
        private const float ShortestLength = 0.40f, LongestLength = 0.54f;
        // Lighter than real hair, so that it floats a little and flies out without violent movement.
        private const float Gravity = 5.5f, Drag = 0.9f, Breeze = 0.35f;
        // Springs, as acceleration for each metre out of place. Hair is held to the direction it grows in firmly at the
        // root, and more and more loosely over the first few nodes. Bend keeps the rest from kinking.
        private static readonly float[] Lift = { 20000, 5000, 1400, 350 };
        private const float Bend = 130;
        // The mane: lighter and more uneven, growing from further back, and blown to one side.
        private const float ManeShortest = 0.3f, ManeLongest = 0.58f, ManeWind = 1.35f, ManeGust = 0.8f, ManeWeight = 0.8f;
        private const float HeadRoom = 1.1f, HeadHalfDepth = 0.11f, ShoulderRadius = 0.05f;
        private const float LongestStep = 1 / 180f, TooFar = 0.5f; // a head that jumps this far has not been swung
        private const int Passes = 3;
        private const float TugBack = 0.9f;

        private readonly Vector3[,] _places = new Vector3[Strands, Nodes], _speeds = new Vector3[Strands, Nodes];
        private readonly float[,] _liveliness = new float[Strands, Nodes];
        private readonly Vector3[] _old = new Vector3[Nodes], _tugs = new Vector3[Nodes];
        private readonly Vector3[] _roots = new Vector3[Strands]; // on a ball round the head: across, up, and back
        private readonly Vector3[] _maneRoots = new Vector3[Strands], _hairRoots = new Vector3[Strands];
        private readonly float[] _segments = new float[Strands];
        private float _mane;
        private Pose _pose;
        private bool _started;

        /// <summary>What the hair hangs from and falls against.</summary>
        private struct Pose
        {
            public Vector2 Head, Up, Left, Right;
            public Vector2 Across => new Vector2(Up.Y, -Up.X);

            public static Pose Between(in Pose a, in Pose b, float t) => new Pose
            {
                Head = Vector2.Lerp(a.Head, b.Head, t), Up = Vector2.Normalize(Vector2.Lerp(a.Up, b.Up, t)),
                Left = Vector2.Lerp(a.Left, b.Left, t), Right = Vector2.Lerp(a.Right, b.Right, t)
            };
        }

        public AvatarHair()
        {
            for (int k = 0; k < Strands; k++)
            {
                // From one side to the other, with a parting in the middle, and in two rows: over the top and behind.
                float side = 2 * k / (Strands - 1f) - 1;
                double tilt = Math.Sign(side) * (0.14 + 1.15 * Math.Abs(side)), back = IsBehind(k) ? 0.85 : 0.12;
                _hairRoots[k] = OnHead(tilt, back);
                // All over the top and back, with no parting.
                _maneRoots[k] = OnHead(1.12 * side, IsBehind(k) ? 1.15 : 0.3);
            }
            Mane = 0;
        }

        private static Vector3 OnHead(double tilt, double back) =>
            new Vector3((float)Math.Sin(tilt), (float)(Math.Cos(tilt) * Math.Cos(back)), (float)(Math.Cos(tilt) * Math.Sin(back)));

        /// <summary>
        /// From 0 for hair that hangs evenly on either side, to 1 for a loose mane blowing to one side. It may
        /// change while the hair is in view, and then one turns smoothly into the other.
        /// </summary>
        public float Mane
        {
            get => _mane;
            set
            {
                _mane = value;
                for (int k = 0; k < Strands; k++)
                {
                    _roots[k] = Vector3.Normalize(Vector3.Lerp(_hairRoots[k], _maneRoots[k], value));
                    // Uneven lengths, in no obvious order.
                    float t = k * 0.618f % 1;
                    _segments[k] = Maths.Lerp(Maths.Lerp(ShortestLength, LongestLength, t), Maths.Lerp(ManeShortest, ManeLongest, t), value) / (Nodes - 1);
                }
            }
        }

        /// <summary>Whether a strand grows from the back of the head.</summary>
        public static bool IsBehind(int strand) => strand % 2 == 1;
        /// <summary>In metres, as in AvatarShape, with depth away from the person.</summary>
        public Vector3 Place(int strand, int node) => _places[strand, node];
        /// <summary>From 0 when still to 1 when flying.</summary>
        public float Liveliness(int strand, int node) => _liveliness[strand, node];

        public void Update(AvatarShape s, float flow, float dt)
        {
            if (dt <= 0) return;
            if (s.Strengths[(int)Joint.Head] <= 0) { _started = false; return; }
            var (head, up, _) = AvatarLines.HeadAxes(s);
            var target = new Pose { Head = head, Up = up, Left = s.Places[(int)Joint.LeftShoulder], Right = s.Places[(int)Joint.RightShoulder] };
            if (!_started || Vector2.Distance(target.Head, _pose.Head) > TooFar) Settle(target, flow);

            int steps = Math.Max(1, (int)Math.Ceiling(dt / LongestStep));
            var from = _pose;
            for (int i = 1; i <= steps; i++) Step(Pose.Between(from, target, i / (float)steps), flow, dt / steps);
            _pose = target;

            float follow = Maths.Follow(dt, 0.12f);
            for (int k = 0; k < Strands; k++)
                for (int i = 0; i < Nodes; i++)
                    _liveliness[k, i] += (Math.Clamp((_speeds[k, i].Length() - 0.3f) / 2.2f, 0, 1) - _liveliness[k, i]) * follow;
        }

        /// <summary>Starts it afresh, already hanging, so that it never drops into place in view.</summary>
        private void Settle(in Pose pose, float flow)
        {
            _started = true;
            _pose = pose;
            for (int k = 0; k < Strands; k++)
                for (int i = 0; i < Nodes; i++)
                {
                    var grows = Direction(pose, _roots[k]);
                    _places[k, i] = Root(pose, k) + new Vector3(grows.X * 0.1f, -_segments[k] * i, grows.Z * 0.1f);
                    _speeds[k, i] = Vector3.Zero;
                }
            for (int i = 0; i < 400; i++) Step(pose, flow, 1 / 100f);
            Array.Clear(_speeds, 0, _speeds.Length);
            Array.Clear(_liveliness, 0, _liveliness.Length);
        }

        private void Step(in Pose pose, float flow, float dt)
        {
            float keep = (float)Math.Exp(-Drag * dt), bend = Spring(Bend, dt);
            for (int k = 0; k < Strands; k++)
            {
                float segment = _segments[k];
                for (int i = 0; i < Nodes; i++) _old[i] = _places[k, i];
                _places[k, 0] = Root(pose, k);

                float wind = _mane * (ManeWind + ManeGust * (float)Math.Sin(flow + 0.15f * k));
                var pull = new Vector3(Breeze * (float)Math.Sin(flow + 0.5f * k) + wind, -Gravity * Maths.Lerp(1, ManeWeight, _mane), Breeze * (float)Math.Cos(2 * flow + 0.9f * k));
                for (int i = 1; i < Nodes; i++) _places[k, i] += _speeds[k, i] * (keep * dt) + pull * (dt * dt);

                // It grows up and away from the parting, which gives it body before it falls in an arc.
                var root = _roots[k];
                // A mane is combed over to one side and back instead, or it would stand out all round like a sunflower.
                var parted = new Vector3(1.3f * root.X + 0.22f * Math.Sign(root.X), root.Y + 0.25f, 1.3f * root.Z);
                var combed = new Vector3(1.1f * root.X + 0.34f, 0.85f * root.Y + 0.15f, root.Z + 0.4f);
                var grows = Vector3.Normalize(Direction(pose, Vector3.Lerp(parted, combed, _mane)));
                for (int i = 1; i <= Lift.Length; i++)
                {
                    var push = (_places[k, i - 1] + grows * segment - _places[k, i]) * (0.5f * Spring(Lift[i - 1], dt));
                    _places[k, i] += push;
                    if (i > 1) _places[k, i - 1] -= push; else _places[k, i] += push;
                }
                for (int i = 2; i < Nodes; i++)
                {
                    // What pushes one node pushes back on its neighbours. Otherwise hair feeds itself energy and never rests.
                    var push = (2 * _places[k, i - 1] - _places[k, i - 2] - _places[k, i]) * (0.5f * bend);
                    _places[k, i] += push * 0.5f;
                    _places[k, i - 1] -= push;
                    if (i > 2) _places[k, i - 2] += push * 0.5f;
                }

                for (int pass = 0; pass < Passes; pass++)
                {
                    var before = _places[k, 0];
                    for (int i = 1; i < Nodes; i++)
                    {
                        var here = Clear(pose, _places[k, i]);
                        var along = here - before;
                        float length = along.Length();
                        // The root cannot give way. In the last pass nothing else does either, so no strand ever stretches.
                        along *= (length - segment) / Math.Max(length, 1e-6f);
                        if (pass == Passes - 1) _tugs[i - 1] = along;
                        if (i == 1 || pass == Passes - 1) here -= along;
                        else
                        {
                            here -= along * 0.5f;
                            _places[k, i - 1] = before + along * 0.5f;
                        }
                        _places[k, i] = before = here;
                    }
                }
                // The last pass moved each node without tugging the one before it, so that is made up for here.
                for (int i = 0; i < Nodes; i++) _speeds[k, i] = (_places[k, i] - _old[i] + _tugs[i] * TugBack) / dt;
            }
        }

        /// <summary>How far a spring closes the gap in one step. It cannot overshoot, however stiff it is.</summary>
        private static float Spring(float stiffness, float dt) => stiffness * dt * dt / (1 + stiffness * dt * dt);

        private static Vector3 Direction(in Pose pose, Vector3 local) => new Vector3(pose.Across * local.X + pose.Up * local.Y, local.Z);

        private Vector3 Root(in Pose pose, int strand)
        {
            var r = _roots[strand];
            return new Vector3(pose.Head, 0) + Direction(pose, new Vector3(r.X * AvatarLines.HeadHalfWidth, r.Y * AvatarLines.HeadHalfHeight, r.Z * HeadHalfDepth));
        }

        /// <summary>Moves a place out of the head or the shoulders, so that hair falls round them.</summary>
        private static Vector3 Clear(in Pose pose, Vector3 p)
        {
            const float wide = AvatarLines.HeadHalfWidth * HeadRoom, high = AvatarLines.HeadHalfHeight * HeadRoom, deep = HeadHalfDepth * HeadRoom;
            // Most places are nowhere near either, and this runs thousands of times a frame.
            float x = p.X - pose.Head.X, y = p.Y - pose.Head.Y;
            if (x * x + y * y < high * high)
            {
                var ball = new Vector3((x * pose.Up.Y - y * pose.Up.X) / wide, (x * pose.Up.X + y * pose.Up.Y) / high, p.Z / deep);
                float r = ball.Length();
                if (r < 1 && r > 1e-4f)
                {
                    ball /= r;
                    p = new Vector3(pose.Head, 0) + Direction(pose, new Vector3(ball.X * wide, ball.Y * high, ball.Z * deep));
                }
            }

            if (Math.Abs(p.Z) > ShoulderRadius || p.Y > Math.Max(pose.Left.Y, pose.Right.Y) + ShoulderRadius
                || p.Y < Math.Min(pose.Left.Y, pose.Right.Y) - ShoulderRadius) return p;
            var line = pose.Right - pose.Left;
            float t = Math.Clamp(Vector2.Dot(new Vector2(p.X, p.Y) - pose.Left, line) / Math.Max(line.LengthSquared(), 1e-6f), 0, 1);
            var nearest = new Vector3(pose.Left + line * t, 0);
            var off = p - nearest;
            float d = off.Length();
            return d < ShoulderRadius && d > 1e-5f ? nearest + off * (ShoulderRadius / d) : p;
        }
    }
}
