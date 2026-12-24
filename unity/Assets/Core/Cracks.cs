using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>A short piece of a crack, as the graphics card needs it. Places are measured from the eye.</summary>
    public struct CrackPiece
    {
        public Vector3 From;
        /// <summary>How brightly it glows, 0 to 1.</summary>
        public float Heat;
        public Vector3 To;
        public float Width;
    }

    /// <summary>One corner of the triangles that the pieces of wall are made of. It never changes.</summary>
    public struct ShardCorner
    {
        /// <summary>Measured from the eye.</summary>
        public Vector3 Place;
        /// <summary>Which piece it belongs to.</summary>
        public float Shard;
    }

    /// <summary>One piece of wall as it flies.</summary>
    public struct Shard
    {
        /// <summary>Its middle, measured from the eye.</summary>
        public Vector3 Middle;
        /// <summary>Seconds since it broke loose. Less than 0 before that.</summary>
        public float Age;
        public Vector3 Speed;
        /// <summary>Radians a second.</summary>
        public float Spin;
        public Vector3 Axis;
        /// <summary>How long it lasts. 0 when it is not flying.</summary>
        public float Life;
    }

    /// <summary>
    /// The walls and ceiling as something that can crack and break. Glowing cracks grow and branch wherever the hands
    /// sweep, and slowly by themselves. When it shatters, the pieces between the cracks fly apart, from the front
    /// outwards. The pieces cover every direction from the eye, so no crack stops at the corner of the room.
    /// </summary>
    public sealed class Cracks
    {
        // To be tuned by trying it. Distances are in radians as seen from the eye, and times in seconds.
        private const int Seeds = 340, PiecesEach = 5;
        private const float LowestSeed = -0.72f, Away = 2.6f, Jagged = 0.13f;
        private const float HandReach = 0.34f, AloneGrowth = 0.5f, HandGrowth = 5, StruckGrowth = 14, HandStart = 1.2f; // edges a second
        private const float AloneStartSeconds = 0.55f, CoolSeconds = 1.6f, WarmHeat = 0.42f, FadeSeconds = 1.5f, FastSweep = 4; // metres a second
        public const float ShardLife = 3.4f;
        private const float ShatterSpeed = 9; // radians a second, from the front to the back

        private sealed class Edge
        {
            public int A, B;
            public Vector3[] Points;
            public Vector3 Middle;
            public float Open, Heat, Boost, Width, Pace;
            public bool FromB, Started;
        }

        private readonly Random _random = new Random(11);
        private readonly List<Edge> _edges = new List<Edge>();
        private readonly List<int>[] _at;
        private readonly bool[] _reached;
        private readonly CrackPiece[] _pieces;
        private float _untilStart, _show;

        public ShardCorner[] Corners { get; }
        public Shard[] Shards { get; }
        public CrackPiece[] Pieces => _pieces;
        /// <summary>How many of Pieces there are to draw.</summary>
        public int Count { get; private set; }
        /// <summary>Whether pieces of wall are in the air.</summary>
        public bool Flying { get; private set; }
        /// <summary>How much of the walls has cracked, 0 to 1.</summary>
        public float Share { get; private set; }

        public Cracks()
        {
            var seeds = Scatter();
            var vertices = new List<Vector3>();
            var shared = new Dictionary<(int, int), Edge>();
            var corners = new List<ShardCorner>();
            var shards = new List<Shard>();
            for (int i = 0; i < seeds.Length; i++)
            {
                if (seeds[i].Y < LowestSeed) continue;
                var outline = Cell(seeds, i);
                int shard = shards.Count;
                foreach (var (from, to, other) in outline)
                {
                    var key = (Math.Min(i, other), Math.Max(i, other));
                    if (!shared.TryGetValue(key, out var edge))
                    {
                        edge = Join(from, to, vertices);
                        shared.Add(key, edge);
                        _edges.Add(edge);
                    }
                    for (int k = 0; k < PiecesEach; k++)
                    {
                        corners.Add(new ShardCorner { Place = seeds[i] * Away, Shard = shard });
                        corners.Add(new ShardCorner { Place = edge.Points[k] * Away, Shard = shard });
                        corners.Add(new ShardCorner { Place = edge.Points[k + 1] * Away, Shard = shard });
                    }
                }
                shards.Add(new Shard { Middle = seeds[i] * Away });
            }
            Corners = corners.ToArray();
            Shards = shards.ToArray();
            _at = new List<int>[vertices.Count];
            for (int i = 0; i < _at.Length; i++) _at[i] = new List<int>();
            for (int i = 0; i < _edges.Count; i++) { _at[_edges[i].A].Add(i); _at[_edges[i].B].Add(i); }
            _reached = new bool[vertices.Count];
            _pieces = new CrackPiece[_edges.Count * PiecesEach];
        }

        /// <summary>Spread evenly over every direction, and then disturbed.</summary>
        private Vector3[] Scatter()
        {
            var seeds = new Vector3[Seeds];
            for (int i = 0; i < Seeds; i++)
            {
                float y = 1 - (2 * i + 1f) / Seeds, r = MathF.Sqrt(1 - y * y), turn = i * 2.3999632f;
                seeds[i] = Vector3.Normalize(new Vector3(r * MathF.Cos(turn), y, r * MathF.Sin(turn)) + 0.13f * new Vector3(Either(), Either(), Either()));
            }
            return seeds;
        }

        /// <summary>
        /// The outline of everything nearer to one seed than to any other. Seen from the eye, the borders are straight
        /// lines on the plane that touches the seed, so it starts as a large square there and is cut down.
        /// </summary>
        private static List<(Vector3 from, Vector3 to, int other)> Cell(Vector3[] seeds, int i)
        {
            var middle = seeds[i];
            var right = Vector3.Normalize(Vector3.Cross(Math.Abs(middle.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX, middle));
            var up = Vector3.Cross(middle, right);
            var points = new List<Vector2> { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
            var beyond = new List<int> { -1, -1, -1, -1 }; // which seed is on the far side of the line from each point to the next
            for (int j = 0; j < seeds.Length; j++)
            {
                if (j == i || Vector3.Dot(middle, seeds[j]) < 0.2f) continue;
                var cut = middle - seeds[j]; // the near side is where this is positive
                float Side(Vector2 p) => Vector3.Dot(cut, middle + right * p.X + up * p.Y);
                var kept = new List<Vector2>();
                var keptBeyond = new List<int>();
                for (int k = 0; k < points.Count; k++)
                {
                    Vector2 a = points[k], b = points[(k + 1) % points.Count];
                    float sa = Side(a), sb = Side(b);
                    if (sa >= 0)
                    {
                        kept.Add(a);
                        keptBeyond.Add(beyond[k]);
                        if (sb < 0) { kept.Add(Vector2.Lerp(a, b, sa / (sa - sb))); keptBeyond.Add(j); }
                    }
                    else if (sb >= 0) { kept.Add(Vector2.Lerp(a, b, sa / (sa - sb))); keptBeyond.Add(beyond[k]); }
                }
                points = kept;
                beyond = keptBeyond;
            }
            var outline = new List<(Vector3, Vector3, int)>();
            Vector3 Direction(Vector2 p) => Vector3.Normalize(middle + right * p.X + up * p.Y);
            for (int k = 0; k < points.Count; k++)
                if (beyond[k] >= 0) outline.Add((Direction(points[k]), Direction(points[(k + 1) % points.Count]), beyond[k]));
            return outline;
        }

        private Edge Join(Vector3 from, Vector3 to, List<Vector3> vertices)
        {
            int Vertex(Vector3 at)
            {
                for (int i = 0; i < vertices.Count; i++) if (Vector3.DistanceSquared(vertices[i], at) < 1e-6f) return i;
                vertices.Add(at);
                return vertices.Count - 1;
            }
            var edge = new Edge { A = Vertex(from), B = Vertex(to), Points = new Vector3[PiecesEach + 1], Width = 0.6f + 0.9f * Next(), Pace = 0.6f + 0.9f * Next() };
            // Exactly the same ends as the other edges that meet there, so that no gaps show.
            from = vertices[edge.A];
            to = vertices[edge.B];
            float length = Vector3.Distance(from, to);
            var across = length > 1e-5f ? Vector3.Normalize(Vector3.Cross(from, to - from)) : Vector3.UnitY;
            for (int k = 0; k <= PiecesEach; k++)
            {
                float t = k / (float)PiecesEach, loose = k == 0 || k == PiecesEach ? 0 : Jagged * length * Either();
                edge.Points[k] = Vector3.Normalize(Vector3.Lerp(from, to, t) + across * loose);
            }
            edge.Middle = Vector3.Normalize(from + to);
            return edge;
        }

        /// <param name="level">How much the walls may crack now, 0 to 1. When it is 0 the cracks close and fade.</param>
        public void Update(WallHands hands, in MusicState music, float level, float dt)
        {
            if (dt <= 0) return;
            Fly(dt);
            // There is no wall to crack until the pieces have gone.
            if (Flying) level = 0;
            _show = Math.Clamp(_show + (level > 0.01f ? dt / 0.1f : -dt / FadeSeconds), 0, 1);
            if (_show <= 0) { if (Share > 0) Heal(); Count = 0; return; }

            // They begin by themselves too, so that something happens round someone who is standing still.
            _untilStart -= dt * level;
            if (_untilStart <= 0) { _untilStart = AloneStartSeconds * (0.5f + Next()); Begin(_random.Next(_edges.Count)); }
            Sweep(hands.Left, level, dt);
            Sweep(hands.Right, level, dt);

            Count = 0;
            float total = 0;
            for (int i = 0; i < _edges.Count; i++)
            {
                var e = _edges[i];
                if (!e.Started) continue;
                e.Heat = WarmHeat + (e.Heat - WarmHeat) * MathF.Exp(-dt / CoolSeconds);
                if (e.Open < 1)
                {
                    e.Open += dt * e.Pace * (AloneGrowth * level + e.Boost) * 2;
                    e.Heat = 1;
                    if (e.Open >= 1) { e.Open = 1; Reach(e.FromB ? e.A : e.B, e.Boost, level); }
                }
                e.Boost *= MathF.Exp(-dt / 0.35f);
                total += e.Open;
                Draw(e, music);
            }
            Share = total / _edges.Count;
        }

        /// <summary>A crack has arrived where several meet, and most of the others go on from there.</summary>
        private void Reach(int vertex, float boost, float level)
        {
            if (_reached[vertex]) return;
            _reached[vertex] = true;
            foreach (int i in _at[vertex])
            {
                var next = _edges[i];
                // Left alone, a crack mostly runs on as one line, and hurried, it branches.
                if (next.Started || Next() > (boost > 0.4f ? 0.85f : 0.55f) * level) continue;
                next.Started = true;
                next.FromB = next.B == vertex;
                next.Boost = 0.75f * boost;
            }
        }

        private void Begin(int i)
        {
            var e = _edges[i];
            if (e.Started) return;
            e.Started = true;
            e.FromB = Next() < 0.5f;
            _reached[e.FromB ? e.B : e.A] = true;
        }

        private void Sweep(in WallHand hand, float level, float dt)
        {
            if (!hand.Known || hand.Reach < 0.3f || level <= 0.01f) return;
            float fast = Math.Min(1, hand.Speed.Length() / FastSweep);
            Open(Vector3.Normalize(hand.Pointing), HandReach * (0.7f + 0.5f * fast), HandGrowth * (0.12f + fast) * level, HandStart * dt * (0.15f + 4 * fast));
        }

        /// <summary>Something has struck the wall there, and cracks shoot out from it.</summary>
        /// <param name="strength">From 0 to 1.</param>
        public void Strike(Vector3 direction, float strength)
        {
            if (Flying) return;
            _show = 1;
            Open(Vector3.Normalize(direction), 0.22f + 0.3f * strength, StruckGrowth, 1);
        }

        private void Open(Vector3 where, float reach, float growth, float chance)
        {
            float near = MathF.Cos(reach);
            for (int i = 0; i < _edges.Count; i++)
            {
                var e = _edges[i];
                float along = Vector3.Dot(e.Middle, where);
                if (along < near) continue;
                float share = 1 - (1 - along) / (1 - near);
                if (!e.Started)
                {
                    bool joined = _reached[e.A] || _reached[e.B];
                    if (Next() > chance * share * (joined ? 4 : 1)) continue;
                    e.Started = true;
                    e.FromB = joined ? !_reached[e.A] : Next() < 0.5f;
                    _reached[e.FromB ? e.B : e.A] = true;
                }
                e.Boost = Math.Max(e.Boost, growth * share);
                e.Heat = Math.Max(e.Heat, share);
            }
        }

        private void Draw(Edge e, in MusicState music)
        {
            float far = e.Open * PiecesEach, beat = 1 + 0.45f * music.Pulse;
            for (int k = 0; k < PiecesEach; k++)
            {
                float part = Math.Clamp(far - k, 0, 1);
                if (part <= 0) break;
                Vector3 from = e.Points[e.FromB ? PiecesEach - k : k], to = e.Points[e.FromB ? PiecesEach - k - 1 : k + 1];
                _pieces[Count++] = new CrackPiece
                {
                    From = from * Away, To = Vector3.Lerp(from, to, part) * Away, Heat = Math.Min(1.4f, e.Heat * beat) * _show,
                    Width = 0.016f * e.Width * (0.45f + 0.55f * Math.Min(1, far - k))
                };
            }
        }

        /// <summary>Everything breaks, whether it had cracked or not, first where the person faces and then round to the back.</summary>
        /// <param name="lively">How lively the person is, 0 to 1. It decides how far the pieces are thrown.</param>
        public void Shatter(float lively)
        {
            for (int i = 0; i < Shards.Length; i++)
            {
                ref var s = ref Shards[i];
                var out1 = Vector3.Normalize(s.Middle);
                float angle = MathF.Acos(Math.Clamp(Vector3.Dot(out1, Vector3.UnitZ), -1, 1));
                // Most fly away from the person, and a few past them.
                bool past = Next() < 0.12f && out1.Y > -0.3f;
                var aside = new Vector3(Either(), Either(), Either());
                float hard = 2.2f + 3.5f * Next() + 2.5f * Math.Clamp(lively, 0, 1);
                s.Speed = past ? Vector3.Normalize(Vector3.Cross(out1, aside) - 0.45f * out1) * (0.8f * hard) : out1 * hard + aside * (0.35f * hard) + new Vector3(0, 0.8f, 0);
                s.Axis = Vector3.Normalize(aside + new Vector3(0.01f, 0, 0));
                s.Spin = (1.5f + 6 * Next()) * (Next() < 0.5f ? -1 : 1);
                s.Life = ShardLife * (0.7f + 0.3f * Next());
                s.Age = -angle / ShatterSpeed;
            }
            Flying = true;
            Heal();
        }

        private void Fly(float dt)
        {
            if (!Flying) return;
            Flying = false;
            for (int i = 0; i < Shards.Length; i++)
            {
                ref var s = ref Shards[i];
                if (s.Life <= 0) continue;
                s.Age += dt;
                if (s.Age > s.Life) s.Life = 0; else Flying = true;
            }
        }

        /// <summary>Back to whole walls at once, though pieces in the air carry on.</summary>
        public void Heal()
        {
            foreach (var e in _edges) { e.Started = false; e.Open = e.Heat = e.Boost = 0; }
            Array.Clear(_reached, 0, _reached.Length);
            Share = 0;
            Count = 0;
        }

        private float Next() => (float)_random.NextDouble();
        private float Either() => 2 * Next() - 1;
    }
}
