using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>What the whole avatar shares at one moment, from the music and from how lively the person is.</summary>
    public struct AvatarMood
    {
        /// <summary>Radians. Turns the strands, and runs faster when the person is lively.</summary>
        public float Flow;
        /// <summary>Slowly in and out over eight beats, -1 to 1.</summary>
        public float Breath;
        public float Pulse, Energy;

        public void Update(in MusicState music, float energy, float dt)
        {
            Energy = energy;
            Flow = (float)Math.IEEERemainder(Flow + (0.7f + 2.6f * energy) * dt, 2 * Math.PI);
            Breath = (float)Math.Sin(music.Beat * Math.PI / 4);
            Pulse = music.Pulse * (0.4f + 0.6f * music.Intensity);
        }
    }

    /// <summary>
    /// Ribbons that stream back from the hands and feet along the paths they took. They show only where the part was
    /// moving quickly, so someone standing still has none.
    /// </summary>
    public sealed class AvatarStreamers
    {
        private const int Samples = 72;
        /// <summary>How many points a ribbon has: where the part is now, and then the samples.</summary>
        public const int Length = Samples + 1;
        private const float Step = 1 / 60f, Life = Samples * Step;
        internal static readonly Joint[] Joints = { Joint.LeftHand, Joint.RightHand, Joint.LeftFoot, Joint.RightFoot };

        private readonly Vector2[,] _places = new Vector2[Joints.Length, Samples];
        private readonly float[,] _strengths = new float[Joints.Length, Samples];
        private readonly (Vector2 place, float strength)[] _now = new (Vector2, float)[Joints.Length];
        private readonly Vector2[] _before = new Vector2[Joints.Length];
        private int _newest;
        private float _sinceNewest;

        public void Update(AvatarShape s, float dt)
        {
            if (dt <= 0) return;
            for (int j = 0; j < Joints.Length; j++)
            {
                _before[j] = _now[j].place;
                _now[j] = (s.Places[(int)Joints[j]], s.Strengths[(int)Joints[j]] * s.Energies[(int)Joints[j]]);
            }
            _sinceNewest += dt;
            while (_sinceNewest >= Step)
            {
                _sinceNewest -= Step;
                _newest = (_newest + 1) % Samples;
                // Samples fall between frames, so each is taken from the way between the two.
                float along = Math.Clamp(1 - _sinceNewest / dt, 0, 1);
                for (int j = 0; j < Joints.Length; j++)
                {
                    _places[j, _newest] = Vector2.Lerp(_before[j], _now[j].place, along);
                    _strengths[j, _newest] = _now[j].strength;
                }
            }
        }

        /// <param name="i">0 for where the part is now.</param>
        internal (Vector2 place, float strength, float age) At(int ribbon, int i)
        {
            if (i == 0) return (_now[ribbon].place, _now[ribbon].strength, 0);
            int k = (_newest - (i - 1) + Samples) % Samples;
            float age = Math.Min(1, (_sinceNewest + (i - 1) * Step) / Life);
            return (_places[ribbon, k], _strengths[ribbon, k] * (1 - age) * (1 - age), age);
        }
    }

    /// <summary>
    /// The laser lines that draw an avatar. Limbs and body are braids of light: tight and softly shimmering where
    /// the person is still, and wide, rippling and bright where they move.
    /// </summary>
    public sealed class AvatarLines
    {
        private const int Steps = 14; // points between one control point and the next
        private const int MaxControls = 9, MaxChain = (MaxControls - 1) * Steps + 1;
        private const int ArmStrands = 5, SashStrands = 4, SideStrands = 2, SpineStrands = 3, HandRibbons = 4, FootRibbons = 2;
        private const int HeadPoints = 48, HeadOrbits = 3, HeadHoops = 3, HeartPoints = 140, CrownWisps = 13, WispPoints = 24;
        public const int MaxPoints = ArmStrands * (8 * Steps + 1) + 2 * SashStrands * (7 * Steps + 1) + 2 * SideStrands * (4 * Steps + 1)
            + SpineStrands * (3 * Steps + 1) + (HeadOrbits + HeadHoops) * HeadPoints + CrownWisps * WispPoints + HeartPoints
            + 2 * (HandRibbons + FootRibbons) * AvatarStreamers.Length;
        private const float HeadHalfWidth = 0.098f, HeadHalfHeight = 0.135f, Fullness = 1.35f; // metres, and how full the braids are

        /// <summary>In metres, as in AvatarShape, with depth away from the person. The lines follow one another.</summary>
        public readonly Vector3[] Points = new Vector3[MaxPoints];
        /// <summary>
        /// X is the strength of the line at each point. At the last point of a line it is -1 minus the strength.
        /// Y is the colour, from 0 for the avatar's main colour to 1 for its second.
        /// </summary>
        public readonly Vector2[] Light = new Vector2[MaxPoints];
        /// <summary>How many points are in use.</summary>
        public int Count { get; private set; }

        private enum Style { Full, Echo, Glow }

        private struct Control
        {
            public Vector2 Place;
            /// <summary>Half the width of the braid in metres, when neither still nor lively.</summary>
            public float Width;
            public float Strength, Energy, Tint;
        }

        private readonly Control[] _controls = new Control[MaxControls];
        private readonly Control[] _chain = new Control[MaxChain];
        private readonly Vector2[] _across = new Vector2[MaxChain];
        private int _controlCount;
        private Vector2 _headDrift;
        private AvatarMood _mood;

        /// <summary>The avatar itself, in full.</summary>
        /// <param name="earlier">One of the shapes trailing after it.</param>
        public void FillBody(AvatarShape s, AvatarShape earlier, AvatarStreamers streamers, in AvatarMood mood)
        {
            _headDrift = earlier.Places[(int)Joint.Head] - s.Places[(int)Joint.Head];
            Count = 0;
            _mood = mood;
            Arms(s);
            Braid(ArmStrands, 2.2f, 0);
            for (int side = 0; side < 2; side++)
            {
                Sash(s, side);
                Braid(SashStrands, side == 0 ? 1.6f : -1.6f, 1 + side);
                Side(s, side);
                Braid(SideStrands, side == 0 ? 1.1f : -1.1f, 3 + side);
            }
            Spine(s);
            Braid(SpineStrands, 1.5f, 5);
            Head(s);
            Crown(s);
            Heart(s);
            Streamers(streamers);
        }

        /// <summary>A lighter version, for the trail. It shows only where the person is moving.</summary>
        public void FillEcho(AvatarShape s, in AvatarMood mood)
        {
            Count = 0;
            _mood = mood;
            Arms(s);
            // The sharp turns into the hands and feet would leave rows of hooks.
            _controls[0].Strength = _controls[_controlCount - 1].Strength = 0;
            Braid(2, 2.2f, 0, Style.Echo);
            for (int side = 0; side < 2; side++)
            {
                Sash(s, side);
                _controls[0].Strength = 0;
                Braid(2, side == 0 ? 1.6f : -1.6f, 1 + side, Style.Echo);
            }
            var (head, up, across) = HeadAxes(s);
            float energy = s.Energies[(int)Joint.Head];
            Orbit(head, across * HeadHalfWidth, up * HeadHalfHeight, 0, 0, s.Strengths[(int)Joint.Head] * EchoStrength(energy), energy);
        }

        /// <summary>A single line down the middle of everything, to be drawn wide and soft as a light within.</summary>
        public void FillGlow(AvatarShape s, in AvatarMood mood)
        {
            Count = 0;
            _mood = mood;
            Arms(s);
            Braid(1, 0, 0, Style.Glow);
            for (int side = 0; side < 2; side++)
            {
                Sash(s, side);
                Braid(1, 0, 1 + side, Style.Glow);
            }
            Spine(s);
            Braid(1, 0, 5, Style.Glow);
        }

        private static float EchoStrength(float energy) => 0.05f + 0.95f * energy;

        // ---- The chains of control points that the braids follow ----

        private static Vector2 Middle(AvatarShape s) => (s.Places[(int)Joint.LeftShoulder] + s.Places[(int)Joint.RightShoulder]) / 2;
        private static Vector2 Hips(AvatarShape s) => (s.Places[(int)Joint.LeftHip] + s.Places[(int)Joint.RightHip]) / 2;

        /// <summary>From fingertips to fingertips, across the shoulders.</summary>
        private void Arms(AvatarShape s)
        {
            Add(s, Joint.LeftHand, 0.004f, 1); Add(s, Joint.LeftWrist, 0.019f, 0.75f);
            Add(s, Joint.LeftElbow, 0.033f, 0.4f); Add(s, Joint.LeftShoulder, 0.046f, 0.1f);
            Add(Middle(s) + new Vector2(0, 0.02f), 0.03f, 0, s.Strengths[(int)Joint.LeftShoulder], BodyEnergy(s));
            Add(s, Joint.RightShoulder, 0.046f, 0.1f); Add(s, Joint.RightElbow, 0.033f, 0.4f);
            Add(s, Joint.RightWrist, 0.019f, 0.75f); Add(s, Joint.RightHand, 0.004f, 1);
        }

        /// <summary>Up one leg, across the body, and over the opposite shoulder. The two cross at the waist.</summary>
        private void Sash(AvatarShape s, int side)
        {
            float shoulders = s.Strengths[(int)Joint.LeftShoulder], hip = s.Strengths[(int)Joint.LeftHip + side], energy = BodyEnergy(s);
            Vector2 middle = Middle(s), hips = Hips(s), over = s.Places[(int)Joint.RightShoulder - side];
            Add(s, Joint.LeftFoot + side, 0.004f, 1); Add(s, Joint.LeftAnkle + side, 0.019f, 0.8f);
            Add(s, Joint.LeftKnee + side, 0.036f, 0.45f);
            Add(Vector2.Lerp(s.Places[(int)Joint.LeftHip + side], s.Places[(int)Joint.LeftKnee + side], 0.3f), 0.056f, 0.25f,
                hip, s.Energies[(int)Joint.LeftHip + side]);
            Add(s, Joint.LeftHip + side, 0.05f, 0.15f);
            Add(Vector2.Lerp(middle, hips, 0.62f), 0.034f, 0, Maths.Lerp(shoulders, hip, 0.4f), energy);
            Add(Vector2.Lerp(Vector2.Lerp(middle, hips, 0.2f), over, 0.55f), 0.055f, 0.1f, shoulders, energy);
            Add(over, 0.012f, 0.2f, 0.4f * shoulders, energy);
        }

        /// <summary>The outline of the body: out at the shoulder, in at the waist and out again at the hip.</summary>
        private void Side(AvatarShape s, int side)
        {
            float shoulders = s.Strengths[(int)Joint.LeftShoulder], hipStrength = s.Strengths[(int)Joint.LeftHip + side], energy = BodyEnergy(s);
            Vector2 middle = Middle(s), hips = Hips(s), shoulder = s.Places[(int)Joint.LeftShoulder + side], hip = s.Places[(int)Joint.LeftHip + side];
            Vector2 outer = hip + (hip - hips) * 0.35f;
            Add(Vector2.Lerp(shoulder, middle, 0.1f), 0.006f, 0.1f, 0.3f * shoulders, energy);
            Add(Vector2.Lerp(shoulder, Vector2.Lerp(middle, hips, 0.3f), 0.2f) + (hips - middle) * 0.2f, 0.016f, 0.1f, shoulders, energy);
            Add(Vector2.Lerp(Vector2.Lerp(shoulder, outer, 0.62f), Vector2.Lerp(middle, hips, 0.62f), 0.22f), 0.01f, 0, Maths.Lerp(shoulders, hipStrength, 0.4f), energy);
            Add(outer, 0.014f, 0.2f, hipStrength, energy);
            Add(Vector2.Lerp(outer, s.Places[(int)Joint.LeftKnee + side], 0.55f), 0.004f, 0.4f, 0, energy);
        }

        private void Spine(AvatarShape s)
        {
            float shoulders = s.Strengths[(int)Joint.LeftShoulder], head = s.Strengths[(int)Joint.Head], energy = BodyEnergy(s);
            Vector2 middle = Middle(s), hips = Hips(s);
            var (place, up, _) = HeadAxes(s);
            var chin = place - up * HeadHalfHeight;
            Add(Vector2.Lerp(middle, hips, 0.45f), 0.004f, 0, 0, energy);
            Add(Vector2.Lerp(middle, hips, 0.08f), 0.045f, 0, 0.7f * shoulders, energy);
            Add(Vector2.Lerp(middle, chin, 0.55f), 0.026f, 0.1f, 0.8f * head, energy);
            Add(chin, 0.036f, 0.2f, 0.4f * head, s.Energies[(int)Joint.Head]);
        }

        private static float BodyEnergy(AvatarShape s) =>
            (s.Energies[(int)Joint.LeftShoulder] + s.Energies[(int)Joint.RightShoulder] + s.Energies[(int)Joint.LeftHip] + s.Energies[(int)Joint.RightHip]) / 4;

        private void Add(AvatarShape s, Joint joint, float width, float tint) =>
            Add(s.Places[(int)joint], width, tint, s.Strengths[(int)joint], s.Energies[(int)joint]);

        private void Add(Vector2 place, float width, float tint, float strength, float energy) =>
            _controls[_controlCount++] = new Control { Place = place, Width = width, Tint = tint, Strength = strength, Energy = energy };

        // ---- Turning them into lines ----

        /// <summary>Winds strands round a smooth curve through the control points gathered so far.</summary>
        /// <param name="twist">Radians from one control point to the next.</param>
        /// <param name="seed">Keeps the braids from all shimmering together.</param>
        private void Braid(int strands, float twist, int seed, Style style = Style.Full)
        {
            int count = Chain();
            for (int k = 0; k < strands; k++)
            {
                float start = 2 * (float)Math.PI * k / strands + seed * 1.7f;
                for (int i = 0; i < count; i++)
                {
                    var c = _chain[i];
                    float along = i / (float)Steps, energy = c.Energy;
                    var turn = Spirograph.Circle(start + twist * along + (twist < 0 ? -_mood.Flow : _mood.Flow));
                    float width = style == Style.Glow ? 0 : Fullness * c.Width * (0.72f + 0.95f * energy + 0.08f * _mood.Breath + 0.18f * _mood.Pulse);
                    // Waves that run outwards along a moving limb, a little different for each strand.
                    float ripple = style == Style.Glow ? 0 : energy * Math.Min(c.Width, 0.03f) * 0.8f * (float)Math.Sin(along * 5.3f - 3 * _mood.Flow + 2.1f * k);
                    float shimmer = 1 + 0.28f * (1 - 0.6f * energy) * (float)Math.Sin(along * 3.1f + 2 * _mood.Flow + 1.9f * k + seed);
                    // Strands passing behind are fainter, which makes the limb look round.
                    float strength = c.Strength * (0.62f - 0.38f * turn.Y) * shimmer * (0.6f + 1.1f * energy);
                    if (style == Style.Echo) strength = c.Strength * EchoStrength(energy);
                    if (style == Style.Glow) strength = c.Strength * (0.5f + 0.1f * _mood.Breath + 0.8f * energy + 0.2f * _mood.Pulse);
                    float tint = 0.75f * c.Tint + 0.35f * energy + 0.12f * turn.X;
                    Put(new Vector3(c.Place + _across[i] * (width * turn.X + ripple), width * turn.Y), strength, tint, i == count - 1);
                }
            }
        }

        /// <summary>Fills in the curve, and the direction across it at each point. Returns how many points it has.</summary>
        private int Chain()
        {
            int last = _controlCount - 1, count = last * Steps + 1;
            for (int i = 0; i < last; i++)
            {
                Control p = _controls[i], q = _controls[i + 1];
                Vector2 b = p.Place, c = q.Place;
                Vector2 a = i > 0 ? _controls[i - 1].Place : 2 * b - c, d = i + 1 < last ? _controls[i + 2].Place : 2 * c - b;
                for (int k = 0; k < Steps; k++)
                {
                    float t = k / (float)Steps, eased = Maths.Smooth(t);
                    _chain[i * Steps + k] = new Control
                    {
                        Place = Curve(a, b, c, d, t), Width = Maths.Lerp(p.Width, q.Width, eased), Tint = Maths.Lerp(p.Tint, q.Tint, eased),
                        Strength = Maths.Lerp(p.Strength, q.Strength, eased), Energy = Maths.Lerp(p.Energy, q.Energy, eased)
                    };
                }
            }
            _chain[count - 1] = _controls[last];
            _controlCount = 0;

            // Measured over a stretch of the curve, so a sharply bent elbow fans the strands round instead of snapping them.
            const int reach = 3;
            var across = Vector2.UnitX;
            for (int i = 0; i < count; i++)
            {
                var along = _chain[Math.Min(count - 1, i + reach)].Place - _chain[Math.Max(0, i - reach)].Place;
                float length = along.Length();
                if (length > 1e-4f) across = new Vector2(-along.Y, along.X) / length;
                _across[i] = across;
            }
            return count;
        }

        private static (Vector2 head, Vector2 up, Vector2 across) HeadAxes(AvatarShape s)
        {
            var head = s.Places[(int)Joint.Head];
            var up = head - Middle(s);
            up = up.LengthSquared() > 1e-4f ? Vector2.Normalize(up) : Vector2.UnitY;
            return (head, up, new Vector2(up.Y, -up.X));
        }

        /// <summary>Lights chasing each other round the outline of the head, and hoops turning inside it.</summary>
        private void Head(AvatarShape s)
        {
            var (head, up, across) = HeadAxes(s);
            float strength = s.Strengths[(int)Joint.Head], energy = s.Energies[(int)Joint.Head];
            float size = 1 + 0.03f * _mood.Pulse + 0.02f * _mood.Breath;
            for (int k = 0; k < HeadOrbits; k++)
            {
                float turn = 2 * (float)Math.PI * k / HeadOrbits;
                float wide = size * (1 + (0.02f + 0.06f * energy) * k);
                Orbit(head, across * (HeadHalfWidth * wide), up * (HeadHalfHeight * wide), 0, turn + 2 * _mood.Flow, strength * (0.9f + 0.6f * energy), energy);
            }
            for (int k = 0; k < HeadHoops; k++)
            {
                // A hoop seen from the side is narrow, and opens as it turns.
                var open = Spirograph.Circle(_mood.Flow + Math.PI * k / HeadHoops);
                Orbit(head, across * (HeadHalfWidth * 0.92f * open.X), up * (HeadHalfHeight * 0.92f), HeadHalfWidth * open.Y, 2 * k, 0.38f * strength, 0.6f);
            }
        }

        private void Orbit(Vector2 centre, Vector2 across, Vector2 up, float depth, float start, float strength, float tint)
        {
            for (int i = 0; i < HeadPoints; i++)
            {
                float t = i / (HeadPoints - 1f);
                var round = Spirograph.Circle(start + 2 * Math.PI * t);
                // Fading at both ends hides where the loop closes.
                float fade = (float)Math.Sin(Math.PI * t);
                // Narrower towards the chin.
                float jaw = 1 + 0.2f * Math.Min(0, round.Y);
                Put(new Vector3(centre + across * (round.X * jaw) + up * round.Y, depth * round.X), strength * fade, tint + 0.4f * t, i == HeadPoints - 1);
            }
        }

        /// <summary>Wisps of light that rise from the head like a flame or a mane. They grow and stream out as the person moves.</summary>
        private void Crown(AvatarShape s)
        {
            var (head, up, across) = HeadAxes(s);
            float strength = s.Strengths[(int)Joint.Head], energy = Math.Max(s.Energies[(int)Joint.Head], 0.7f * _mood.Energy);
            for (int k = 0; k < CrownWisps; k++)
            {
                float side = 2 * k / (CrownWisps - 1f) - 1; // -1 to 1 across the head
                var root = Spirograph.Circle(Math.PI * (0.5 - 0.36 * side));
                Vector2 from = head + across * (HeadHalfWidth * root.X) + up * (HeadHalfHeight * root.Y);
                // The middle ones are longest, and each breathes in its own time.
                float length = (0.10f + 0.17f * energy) * (1.15f - 0.35f * side * side) * (1 + 0.18f * (float)Math.Sin(_mood.Flow + 2.4f * k) + 0.25f * _mood.Pulse);
                for (int i = 0; i < WispPoints; i++)
                {
                    float t = i / (WispPoints - 1f);
                    float sway = (0.012f + 0.03f * energy) * t * (float)Math.Sin(4 * t - 2 * _mood.Flow + 1.3f * k);
                    // Further along, a wisp is where the head was a little earlier.
                    // They leave the head sideways, then all sweep up and lean together, like a flame.
                    var place = from + across * (0.045f * side * (float)Math.Sin(2.6f * t) + sway) + up * (length * t) + _headDrift * (t * t);
                    Put(new Vector3(place, 0.05f * t), strength * (0.75f + 0.6f * energy) * (1 - t) * Math.Min(1, 5 * t + 0.3f), 0.2f + 0.8f * t, i == WispPoints - 1);
                }
            }
        }

        /// <summary>A small figure of its own in the chest, which beats with the music.</summary>
        private void Heart(AvatarShape s)
        {
            Vector2 middle = Middle(s), centre = Vector2.Lerp(middle, Hips(s), 0.24f);
            float size = 0.046f * (1 + 0.45f * _mood.Pulse + 0.5f * _mood.Energy);
            for (int i = 0; i < HeartPoints; i++)
            {
                float t = i / (HeartPoints - 1f), angle = 2 * (float)Math.PI * t;
                Vector2 a = Spirograph.Circle(3 * angle + _mood.Flow), b = Spirograph.Circle(-5 * angle + _mood.Flow);
                float strength = s.Strengths[(int)Joint.LeftShoulder] * (0.55f + 0.5f * _mood.Pulse) * Math.Min(1, 8 * Math.Min(t, 1 - t));
                Put(new Vector3(centre + (a * 0.62f + b * 0.38f) * size, 0), strength, 0.9f, i == HeartPoints - 1);
            }
        }

        private void Streamers(AvatarStreamers streamers)
        {
            for (int j = 0; j < AvatarStreamers.Joints.Length; j++)
            {
                int ribbons = j < 2 ? HandRibbons : FootRibbons;
                for (int k = 0; k < ribbons; k++)
                {
                    for (int i = 0; i < AvatarStreamers.Length; i++)
                    {
                        var (place, strength, age) = streamers.At(j, i);
                        // The strands start together, then drift apart and away beyond the wall. They are not turned to follow
                        // the path, because they would swap sides wherever a hand doubles back.
                        float open = 0.004f + 0.085f * age;
                        var turn = Spirograph.Circle(2 * Math.PI * k / ribbons + 5 * age + _mood.Flow);
                        Put(new Vector3(place + turn * open, 1.1f * age), 1.2f * strength, 1 - 0.8f * age, i == AvatarStreamers.Length - 1);
                    }
                }
            }
        }

        private void Put(Vector3 place, float strength, float tint, bool last)
        {
            Points[Count] = place;
            Light[Count++] = new Vector2(last ? -1 - strength : strength, Math.Clamp(tint, 0, 1));
        }

        /// <summary>A centripetal Catmull-Rom curve from b to c. Unlike the plain kind, it makes no stray loops where points are close.</summary>
        private static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float ta = -Knot(a, b), tc = Knot(b, c), td = tc + Knot(c, d);
            t *= tc;
            Vector2 ab = Between(a, b, ta, 0, t), bc = Between(b, c, 0, tc, t), cd = Between(c, d, tc, td, t);
            return Between(Between(ab, bc, ta, tc, t), Between(bc, cd, 0, td, t), 0, tc, t);
        }

        private static float Knot(Vector2 a, Vector2 b) => Math.Max(1e-3f, (float)Math.Sqrt(Vector2.Distance(a, b)));
        private static Vector2 Between(Vector2 p, Vector2 q, float from, float to, float t) => p + (q - p) * ((t - from) / (to - from));
    }
}
