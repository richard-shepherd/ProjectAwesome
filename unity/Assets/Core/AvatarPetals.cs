using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace ProjectAwesome.Core
{
    /// <summary>One petal, laid out as the Petal shader reads it.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Petal
    {
        /// <summary>In metres, as in AvatarShape, with depth away from the person.</summary>
        public Vector3 Place;
        /// <summary>Its length in metres.</summary>
        public float Size;
        /// <summary>Out from the body where it belongs. The petal's own tilt is added to this.</summary>
        public Vector3 Normal;
        /// <summary>How freely it moves: 0 lying on the body, 1 in the air.</summary>
        public float Loose;
        /// <summary>The way it points when lying flat.</summary>
        public Vector3 Along;
        /// <summary>How strongly it shows, 0 to 1.</summary>
        public float Show;
        /// <summary>From 0 for the avatar's main colour to 1 for its second.</summary>
        public float Tint;
        /// <summary>How far it has tumbled, in radians.</summary>
        public float Spin;
        /// <summary>From 0 to 1, different for each petal and never changing.</summary>
        public float Seed;
        /// <summary>1 on the surface of the body, less underneath, where little light reaches.</summary>
        public float Lit;
        /// <summary>Half its width, as a share of its length.</summary>
        public float Width;
        /// <summary>How far it stands up and turns aside from lying flat, 0 to 1.</summary>
        public float Ruffle;
    }

    /// <summary>
    /// The avatar made of petals. Each has a home on the body, which it lies on while the person is still. Moving quickly
    /// throws some of them off, only from the part that moves. They fly the way they were thrown, and then curl back.
    /// The rest never let go, so the figure is never lost.
    /// </summary>
    public sealed class AvatarPetals
    {
        // To be tuned by eye. Metres and seconds.
        private const float CanLetGo = 0.55f; // the share of petals that can be thrown off
        private const float LetGoRate = 3.4f, SlowestThrow = 0.6f, FastestThrow = 2.6f; // a second, and metres a second
        private const float ShortestFlight = 0.35f, LongestFlight = 1.3f, ReturnSeconds = 1.3f;
        private const float AirDrag = 0.9f, SpeedDrag = 0.6f, Fall = 0.35f, Flutter = 1.7f, Curl = 5, CurlReach = 0.4f;
        private const float FirmHold = 42, LightHold = 13; // how quickly a petal finds its place, per second
        private const float FloatHeight = 0.1f; // how far the loosest petals float off the body
        private const float FastestHome = 6; // a home that moves faster has jumped, and nobody threw anything
        private const float LongestStep = 1 / 30f;

        private enum Zone { Limb, Torso, Head, Hair, Stray }

        private readonly struct Limb
        {
            public readonly Joint From, To;
            /// <summary>Radius at the start, the middle and the end.</summary>
            public readonly float A, B, C;
            /// <summary>How far in front of the body each end is, so that an arm can cross in front of it.</summary>
            public readonly float FrontA, FrontC;
            /// <summary>How loose the petals are: little on the trunk, and more towards the hands and feet.</summary>
            public readonly float Edge;
            public readonly int Petals;
            public readonly float Tint;

            public Limb(Joint from, Joint to, float a, float b, float c, float frontA, float frontC, float edge, float tint, int petals)
            {
                From = from; To = to; A = a; B = b; C = c; FrontA = frontA; FrontC = frontC; Edge = edge; Tint = tint; Petals = petals;
            }
        }

        // The left limbs. Each right one is the next joint along, and otherwise the same.
        private static readonly Limb[] Limbs =
        {
            new Limb(Joint.LeftShoulder, Joint.LeftElbow, 0.056f, 0.048f, 0.038f, 0, 0.05f, 0.6f, 0.1f, 115),
            new Limb(Joint.LeftElbow, Joint.LeftWrist, 0.038f, 0.036f, 0.024f, 0.05f, 0.11f, 0.8f, 0.35f, 90),
            new Limb(Joint.LeftWrist, Joint.LeftHand, 0.024f, 0.036f, 0.016f, 0.11f, 0.13f, 1, 0.75f, 48),
            new Limb(Joint.LeftHip, Joint.LeftKnee, 0.078f, 0.07f, 0.047f, 0, 0.02f, 0.6f, 0.1f, 175),
            new Limb(Joint.LeftKnee, Joint.LeftAnkle, 0.047f, 0.05f, 0.027f, 0.02f, 0, 0.9f, 0.4f, 120),
            new Limb(Joint.LeftAnkle, Joint.LeftFoot, 0.034f, 0.036f, 0.022f, 0, 0.09f, 1, 0.75f, 45)
        };
        private const int TorsoPetals = 520, HeadPetals = 300, NeckPetals = 50, HairPetals = 46 * AvatarHair.Strands, StrayPetals = 240;

        // The torso from the shoulders down: how far down, half its width, and half its depth.
        private static readonly (float down, float wide, float deep)[] TorsoShape =
        {
            (-0.06f, 0.11f, 0.05f), (0.03f, 0.165f, 0.08f), (0.25f, 0.158f, 0.105f), (0.62f, 0.106f, 0.082f), (0.95f, 0.142f, 0.1f), (1.1f, 0.125f, 0.085f)
        };

        /// <summary>What never changes about a petal.</summary>
        private struct Nature
        {
            public Zone Zone;
            /// <summary>Which limb, with the right ones after the left ones, or which strand of hair.</summary>
            public int Index;
            /// <summary>Along the limb, torso or strand, 0 to 1.</summary>
            public float Along;
            /// <summary>Out from the middle of the body: x to the right (or across a limb), y up, z away from the person.</summary>
            public Vector3 Out;
            public float Size, Edge, Float, Hold, Tint, Seed, Lit, Width, Ruffle, Lean;
            public bool LetsGo;
        }

        private struct Flight
        {
            public Vector3 Place, Speed, Home;
            /// <summary>1 when held by the body, 0 in the air.</summary>
            public float Grip;
            /// <summary>Seconds before it starts to return.</summary>
            public float Away;
            public float Spin;
        }

        /// <summary>Where a petal belongs at this moment.</summary>
        private struct Home
        {
            public Vector3 Place, Normal, Along;
            public float Strength, Energy;
        }

        private struct LimbNow
        {
            public Vector3 From, To, Along, Across;
            public float StrengthFrom, StrengthTo, EnergyFrom, EnergyTo;
        }

        private readonly Nature[] _natures;
        private readonly Flight[] _flights;
        private readonly Petal[] _petals;
        private readonly LimbNow[] _limbs = new LimbNow[2 * Limbs.Length + 1]; // the neck comes last
        private readonly Vector2[] _headings = new Vector2[2 * Limbs.Length + 1];
        private readonly int[] _shelves = new int[Shelves + 1];
        private const int Shelves = 512;
        private const float Nearest = -1.2f, Furthest = 1.2f;
        private uint _random = 2463534242;
        private bool _started;
        private float _settled;
        private AvatarShape _shape;
        private AvatarHair _hair;
        private AvatarMood _mood;
        private Vector2 _middle, _hips, _head, _headUp, _headAcross, _shouldersAcross, _hipsAcross;
        private float _breadth, _trunkEnergy;

        public AvatarPetals()
        {
            int count = TorsoPetals + HeadPetals + FacePetals + NeckPetals + HairPetals + StrayPetals;
            foreach (var limb in Limbs) count += 2 * limb.Petals;
            _natures = new Nature[count];
            _flights = new Flight[count];
            _petals = new Petal[count];

            int n = 0;
            for (int i = 0; i < Limbs.Length; i++)
                for (int side = 0; side < 2; side++)
                    for (int k = 0; k < Limbs[i].Petals; k++)
                        _natures[n++] = NewOnLimb(i + side * Limbs.Length, Limbs[i].Edge, Limbs[i].Tint);
            for (int k = 0; k < NeckPetals; k++) _natures[n++] = NewOnLimb(2 * Limbs.Length, 0.2f, 0.05f);
            for (int k = 0; k < TorsoPetals; k++) _natures[n++] = New(Zone.Torso, 0, 0.5f, Mixed(0), 0.038f, Around());
            for (int k = 0; k < HeadPetals; k++) _natures[n++] = NewOnHead(k);
            Face(ref n);
            for (int k = 0; k < HairPetals; k++)
            {
                var scatter = new Vector3(Random() - 0.5f, Random() - 0.5f, Random() - 0.5f) * 0.05f;
                var petal = New(Zone.Hair, k % AvatarHair.Strands, 0.7f, 0, 0.044f, scatter);
                // Slender petals in streams, thick at the crown and thinning out to nothing, never a blunt end.
                petal.Along *= 0.4f + 0.6f * petal.Along;
                petal.Width = 0.3f;
                petal.Ruffle = 0.3f + 0.4f * petal.Along;
                petal.Size *= 1 - 0.35f * petal.Along;
                petal.Tint = 0.35f + 0.6f * petal.Along;
                petal.Lit = 0.85f;
                _natures[n++] = petal;
            }
            for (int k = 0; k < StrayPetals; k++)
            {
                // Round the body in a ring, thinning out with distance: how wide, how high, and where on it.
                var ring = new Vector3(0.38f + 0.7f * Random() * Random(), 1.9f * Random() - 1.05f, 2 * (float)Math.PI * Random());
                _natures[n++] = New(Zone.Stray, 0, 1, Random(), 0.04f, ring);
            }
        }

        public int Count => _natures.Length;
        /// <summary>The share of the body's petals that are in the air, 0 to 1. Those that always drift round it do not count.</summary>
        public float InTheAir { get; private set; }

        private Nature New(Zone zone, int index, float edge, float tint, float size, Vector3 outwards)
        {
            float loose = Random();
            return new Nature
            {
                Zone = zone, Index = index, Along = Random(), Out = outwards, Edge = edge, Tint = tint, Seed = Random(),
                Size = size * (0.78f + 0.5f * Random()),
                // Most lie close, and a few float well clear.
                Float = edge * loose * loose * loose * loose * FloatHeight,
                Hold = Maths.Lerp(FirmHold, LightHold, (0.25f + 0.75f * edge) * loose * loose),
                LetsGo = zone != Zone.Stray && Random() < CanLetGo,
                Lit = zone == Zone.Stray ? 1 : 0.65f + 0.35f * Random(), Width = 0.42f, Ruffle = 1
            };
        }

        private Nature NewOnLimb(int limb, float edge, float tint)
        {
            var petal = New(Zone.Limb, limb, edge, Mixed(tint), 0.034f, Around());
            petal.Along = -0.06f + 1.12f * petal.Along;
            return petal;
        }

        /// <summary>
        /// Neighbouring petals differ a good deal in colour, as in a bed of blossom. One even tint makes the warm
        /// colours look like bare skin.
        /// </summary>
        private float Mixed(float tint)
        {
            float r = Random();
            return Maths.Lerp(tint, 1, r * r * (0.4f + 0.6f * r));
        }

        /// <summary>A direction round a limb. The far side is hidden, so nearly all are on the side that is seen.</summary>
        private Vector3 Around()
        {
            var turn = Spirograph.Circle((Random() * 1.24 - 0.12) * Math.PI);
            return new Vector3(turn.X, 0, -turn.Y);
        }

        /// <summary>
        /// Small petals lying flat, for a smooth face. They are evenly spaced, because chance leaves holes, and a dark hole
        /// in a face looks like a nose or a mouth.
        /// </summary>
        private Nature NewOnHead(int k)
        {
            float z = 1.2f * (k + 0.5f) / HeadPetals - 1, round = (float)Math.Sqrt(Math.Max(0, 1 - z * z));
            var turn = Spirograph.Circle(k * 2.399963);
            var o = new Vector3(turn.X * round, turn.Y * round, z);
            var petal = New(Zone.Head, 0, 0.1f, 0.3f * Random() * Random(), 0.034f, o);
            petal.Ruffle = 0.4f;
            petal.Lit = 0.88f + 0.17f * Random();
            if (o.Y > 0.55f - 0.25f * o.X * o.X)
            {
                // Above the hairline, in the colours of the hair.
                petal.Tint = 0.3f + 0.15f * Random();
                petal.Lit = 0.85f;
                petal.Ruffle = 0.5f;
                return petal;
            }
            return petal;
        }

        /// <summary>A calm face with its eyes closed, from a few slender petals. The places are in metres from the middle.</summary>
        private void Face(ref int n)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                // Two petals make the curve of the lashes, one from each corner of the eye.
                _natures[n++] = Feature(side * 0.030f, 0, side * 1.15f, 0.03f, 0.21f, 1, 0.16f);
                _natures[n++] = Feature(side * 0.054f, 0, side * -1.15f, 0.03f, 0.21f, 1, 0.16f);
                _natures[n++] = Feature(side * 0.04f, 0.035f, side * 1.65f, 0.046f, 0.14f, 0.8f, 0.4f);
                _natures[n++] = Feature(side * 0.008f, -0.066f, side * 1.45f, 0.028f, 0.24f, 1, 0.75f);
            }
            _natures[n++] = Feature(0, -0.018f, 0, 0.044f, 0.17f, 0, 1.4f);
            _natures[n++] = Feature(0, -0.076f, 0, 0.021f, 0.62f, 1, 0.9f);
        }
        private const int FacePetals = 10;

        /// <param name="lean">The way it points, in radians: 0 for down, and a quarter turn for the right.</param>
        private Nature Feature(float x, float y, float lean, float size, float width, float tint, float lit)
        {
            float across = x / AvatarLines.HeadHalfWidth, up = y / AvatarLines.HeadHalfHeight;
            var petal = New(Zone.Head, 0, 0, tint, size, new Vector3(across, up, -(float)Math.Sqrt(1 - across * across - up * up)));
            petal.Size = size;
            petal.Width = width;
            petal.Lean = lean;
            petal.Lit = lit;
            petal.Ruffle = 0;
            petal.Float = 0.014f; // clear of the petals of the skin
            petal.LetsGo = false;
            return petal;
        }

        /// <summary>To be called when they are not wanted, so that they next appear in place on the body.</summary>
        public void Reset() => _started = false;

        public void Update(AvatarShape s, AvatarHair hair, in AvatarMood mood, float dt)
        {
            if (dt <= 0) return;
            if (!s.Visible) { _started = false; return; }
            _shape = s;
            _hair = hair;
            _mood = mood;
            _settled += ((mood.Energy < 0.1f ? 1 : 0) - _settled) * Maths.Follow(dt, mood.Energy < 0.1f ? 1.2f : 0.25f);
            Measure();

            // A slow frame must not throw petals further than a fast one.
            int steps = Math.Max(1, (int)Math.Ceiling(dt / LongestStep));
            int air = 0;
            for (int i = 0; i < _natures.Length; i++)
            {
                ref readonly var nature = ref _natures[i];
                ref var flight = ref _flights[i];
                var home = Find(nature);
                if (!_started) flight = new Flight { Place = home.Place, Home = home.Place, Grip = 1 };
                var moved = (home.Place - flight.Home) / dt;
                float fast = moved.Length();
                if (fast > FastestHome) { moved = Vector3.Zero; fast = 0; }
                for (int k = 1; k <= steps; k++) Move(nature, ref flight, home, home.Place - moved * (dt * (1 - k / (float)steps)), moved, fast, dt / steps);
                flight.Home = home.Place;
                if (nature.Zone != Zone.Stray && flight.Grip < 0.5f) air++;

                bool stray = nature.Zone == Zone.Stray;
                float loose = stray ? 1 : Math.Max(1 - flight.Grip, 0.35f * home.Energy);
                _petals[i] = new Petal
                {
                    Place = flight.Place, Normal = home.Normal, Along = home.Along, Size = nature.Size, Loose = loose, Show = home.Strength,
                    Tint = Math.Clamp(nature.Tint + 0.35f * loose * (stray ? 0 : 1), 0, 1), Spin = flight.Spin, Seed = nature.Seed,
                    Lit = stray ? 1 : Maths.Lerp(nature.Lit, 1, 1 - flight.Grip),
                    Width = nature.Width, Ruffle = stray ? 1 : Maths.Lerp(nature.Ruffle, 1, 1 - flight.Grip)
                };
            }
            InTheAir = air / (float)(_natures.Length - StrayPetals);
            _started = true;
        }

        private void Move(in Nature nature, ref Flight flight, in Home home, Vector3 place, Vector3 moved, float fast, float dt)
        {
            if (nature.Zone == Zone.Stray)
            {
                Steer(ref flight, place, Vector3.Zero, 1.5f, 0.4f, Wind(nature, flight.Place), dt);
                flight.Spin = Turn(flight.Spin + (0.5f + nature.Seed + flight.Speed.Length()) * dt);
                return;
            }

            if (flight.Away > 0)
            {
                flight.Away -= dt;
                flight.Grip = 0;
            }
            else flight.Grip = Math.Min(1, flight.Grip + dt / ReturnSeconds);

            // Being thrown takes both a lively part and real speed, so that a part coming into sight does not count.
            float thrown = home.Energy * Math.Clamp((fast - SlowestThrow) / (FastestThrow - SlowestThrow), 0, 1);
            if (nature.LetsGo && flight.Grip > 0.7f && Random() < LetGoRate * (0.5f + 0.5f * nature.Edge) * thrown * dt)
            {
                flight.Away = Maths.Lerp(ShortestFlight, LongestFlight, Random());
                flight.Grip = 0;
                flight.Speed = moved * (0.75f + 0.4f * Random()) + home.Normal * 0.3f
                    + new Vector3(Random() - 0.5f, Random() - 0.5f, 1.6f * (Random() - 0.5f)) * (0.3f + 0.2f * fast);
            }

            float grip = flight.Grip, free = 1 - grip;
            if (free <= 0)
            {
                // The common case, and thousands take it every frame.
                Steer(ref flight, place, moved, nature.Hold, 0, Vector3.Zero, dt);
                flight.Spin = 0;
                return;
            }
            var push = Wind(nature, flight.Place) * free;
            if (flight.Away <= 0)
            {
                // Round and back instead of straight back. Without a limit, those far away would spiral outwards.
                var way = place - flight.Place;
                way *= Math.Min(1, CurlReach / Math.Max(way.Length(), 1e-4f));
                float side = nature.Seed < 0.5f ? -Curl : Curl;
                push += new Vector3(-way.Y, way.X, 0) * (side * free);
            }
            float pull = flight.Away > 0 ? 0 : Maths.Lerp(1.2f, nature.Hold, grip * grip * grip * grip);
            // Air holds a petal back more the faster it goes, so even a hard throw stays near the body.
            Steer(ref flight, place, moved * grip, pull, (AirDrag + SpeedDrag * flight.Speed.Length()) * free, push, dt);
            // It tumbles as it flies, and turns the right way up as it lands.
            flight.Spin = Turn(flight.Spin + (2 + 2.5f * flight.Speed.Length()) * free * free * dt);
            flight.Spin -= flight.Spin * grip * grip * Maths.Follow(dt, 0.12f);
        }

        /// <summary>
        /// A spring towards a moving place. It is solved for the end of the step, so it cannot overshoot or blow up,
        /// and does not lag behind a steadily moving hand.
        /// </summary>
        private static void Steer(ref Flight f, Vector3 place, Vector3 moved, float hold, float drag, Vector3 push, float dt)
        {
            float stiffness = hold * hold, damping = 2 * hold;
            f.Speed = (f.Speed + dt * (stiffness * (place - f.Place) + damping * moved + push)) / (1 + dt * (damping + drag) + dt * dt * stiffness);
            f.Place += f.Speed * dt;
        }

        /// <summary>Swaying air, and a petal's own slight weight.</summary>
        private Vector3 Wind(in Nature nature, Vector3 p)
        {
            double phase = 2 * Math.PI * nature.Seed;
            return new Vector3(
                Flutter * (float)Math.Sin(2 * _mood.Flow + phase + 2 * p.Y),
                0.6f * Flutter * (float)Math.Sin(3 * _mood.Flow + 2.3 * phase) - (nature.Zone == Zone.Stray ? 0 : Fall),
                0.5f * Flutter * (float)Math.Cos(2 * _mood.Flow + 1.7 * phase));
        }

        private static float Turn(float angle) => angle > Math.PI ? angle - 2 * (float)Math.PI : angle;

        // ---- Where each petal belongs ----

        /// <summary>Takes everything that several petals share from the shape, once a frame.</summary>
        private void Measure()
        {
            var s = _shape;
            Vector2 left = s.Places[(int)Joint.LeftShoulder], right = s.Places[(int)Joint.RightShoulder];
            _middle = (left + right) / 2;
            _hips = (s.Places[(int)Joint.LeftHip] + s.Places[(int)Joint.RightHip]) / 2;
            (_head, _headUp, _headAcross) = AvatarLines.HeadAxes(s);
            var up = Heading(_middle - _hips, Vector2.UnitY);
            _hipsAcross = new Vector2(up.Y, -up.X);
            // Shoulders seen from the side are too close together to give a direction.
            float width = Vector2.Distance(left, right);
            _shouldersAcross = Heading(Vector2.Lerp(_hipsAcross, Heading(right - left, _hipsAcross), Math.Clamp(width / 0.2f - 0.3f, 0, 1)), _hipsAcross);
            _breadth = Math.Clamp(width / 0.37f, 0.6f, 1.1f);
            _trunkEnergy = (s.Energies[(int)Joint.LeftShoulder] + s.Energies[(int)Joint.RightShoulder] + s.Energies[(int)Joint.LeftHip] + s.Energies[(int)Joint.RightHip]) / 4;

            for (int i = 0; i < Limbs.Length; i++)
                for (int side = 0; side < 2; side++)
                {
                    int from = (int)Limbs[i].From + side, to = (int)Limbs[i].To + side;
                    SetLimb(i + side * Limbs.Length, s.Places[from], s.Places[to], Limbs[i].FrontA, Limbs[i].FrontC,
                        s.Strengths[from], s.Strengths[to], s.Energies[from], s.Energies[to]);
                }
            var chin = _head - _headUp * (AvatarLines.HeadHalfHeight * 0.7f);
            float shoulders = s.Strengths[(int)Joint.LeftShoulder], head = s.Strengths[(int)Joint.Head];
            SetLimb(2 * Limbs.Length, _middle, chin, 0, 0.01f, shoulders, head, _trunkEnergy, s.Energies[(int)Joint.Head]);
        }

        private void SetLimb(int i, Vector2 from, Vector2 to, float frontFrom, float frontTo, float strengthFrom, float strengthTo, float energyFrom, float energyTo)
        {
            // A limb pointing at the camera has no direction to speak of, so it keeps the one it had.
            var line = to - from;
            if (line.Length() > 0.03f || _headings[i] == Vector2.Zero) _headings[i] = Heading(line, -Vector2.UnitY);
            var along = _headings[i];
            _limbs[i] = new LimbNow
            {
                From = new Vector3(from, -frontFrom), To = new Vector3(to, -frontTo),
                Along = new Vector3(along, 0), Across = new Vector3(-along.Y, along.X, 0),
                StrengthFrom = strengthFrom, StrengthTo = strengthTo, EnergyFrom = energyFrom, EnergyTo = energyTo
            };
        }

        private static Vector2 Heading(Vector2 v, Vector2 otherwise)
        {
            float l = v.Length();
            return l > 1e-4f ? v / l : otherwise;
        }

        private Home Find(in Nature nature)
        {
            float off = 1 + 0.02f * _mood.Breath + 0.03f * _mood.Pulse;
            // Petals settle closer when the person is still.
            float floating = nature.Float * (1 - 0.7f * _settled) * (1 + _mood.Pulse);
            switch (nature.Zone)
            {
                case Zone.Limb: return OnLimb(nature, off, floating);
                case Zone.Torso: return OnTorso(nature, off, floating);
                case Zone.Head: return OnHead(nature, floating);
                case Zone.Hair: return OnHair(nature);
                default: return Drifting(nature);
            }
        }

        private Home OnLimb(in Nature nature, float off, float floating)
        {
            ref readonly var limb = ref _limbs[nature.Index];
            float t = nature.Along, inside = Math.Clamp(t, 0, 1), radius;
            if (nature.Index == 2 * Limbs.Length) radius = 0.042f;
            else
            {
                ref readonly var shape = ref Limbs[nature.Index % Limbs.Length];
                radius = inside < 0.5f ? Maths.Lerp(shape.A, shape.B, Maths.Smooth(2 * inside)) : Maths.Lerp(shape.B, shape.C, Maths.Smooth(2 * inside - 1));
            }
            // Rounded off past either end.
            if (t != inside) radius *= 0.75f;
            var normal = limb.Across * nature.Out.X + new Vector3(0, 0, nature.Out.Z);
            return new Home
            {
                Place = Vector3.Lerp(limb.From, limb.To, t) + normal * (radius * off + floating), Normal = normal, Along = limb.Along,
                Strength = Maths.Lerp(limb.StrengthFrom, limb.StrengthTo, inside), Energy = Maths.Lerp(limb.EnergyFrom, limb.EnergyTo, inside)
            };
        }

        private Home OnTorso(in Nature nature, float off, float floating)
        {
            float down = Maths.Lerp(TorsoShape[0].down, TorsoShape[TorsoShape.Length - 1].down, nature.Along);
            int i = 0;
            while (i + 2 < TorsoShape.Length && down > TorsoShape[i + 1].down) i++;
            var (above, wideAbove, deepAbove) = TorsoShape[i];
            var (below, wideBelow, deepBelow) = TorsoShape[i + 1];
            float t = Maths.Smooth((down - above) / (below - above));
            float wide = Maths.Lerp(wideAbove, wideBelow, t) * _breadth, deep = Maths.Lerp(deepAbove, deepBelow, t);
            var across = Vector2.Lerp(_shouldersAcross, _hipsAcross, Math.Clamp(down, 0, 1));
            var middle = _middle + (_hips - _middle) * down;
            var fall = Heading(_hips - _middle, -Vector2.UnitY);
            // An ellipse is steeper across its narrow way.
            var normal = Vector3.Normalize(new Vector3(across * (nature.Out.X * deep), nature.Out.Z * wide));
            var place = new Vector3(middle + across * (nature.Out.X * wide * off), nature.Out.Z * deep * off) + normal * floating;
            float shoulders = _shape.Strengths[(int)Joint.LeftShoulder];
            float hips = (_shape.Strengths[(int)Joint.LeftHip] + _shape.Strengths[(int)Joint.RightHip]) / 2;
            return new Home
            {
                Place = place, Normal = normal, Along = new Vector3(fall, 0),
                Strength = Maths.Lerp(shoulders, hips, Maths.Smooth((down - 0.35f) / 0.55f)), Energy = _trunkEnergy
            };
        }

        private Home OnHead(in Nature nature, float floating)
        {
            var o = nature.Out;
            // Full at the cheeks, and drawn in to the chin.
            float jaw = o.Y < -0.15f ? 1 - 0.3f * Maths.Smooth((-0.15f - o.Y) / 0.85f) : 1;
            var normal = new Vector3(_headAcross * o.X + _headUp * o.Y, o.Z);
            var lean = Spirograph.Circle(nature.Lean);
            var place = new Vector3(_head + _headAcross * (o.X * jaw * AvatarLines.HeadHalfWidth) + _headUp * (o.Y * AvatarLines.HeadHalfHeight), o.Z * 0.105f - 0.01f);
            return new Home
            {
                Place = place + normal * floating, Normal = normal, Along = new Vector3(_headAcross * lean.Y - _headUp * lean.X, 0),
                Strength = _shape.Strengths[(int)Joint.Head], Energy = _shape.Energies[(int)Joint.Head]
            };
        }

        private Home OnHair(in Nature nature)
        {
            float at = nature.Along * (AvatarHair.Nodes - 1);
            int node = Math.Min((int)at, AvatarHair.Nodes - 2);
            Vector3 a = _hair.Place(nature.Index, node), b = _hair.Place(nature.Index, node + 1);
            // Fuller towards the ends.
            var place = Vector3.Lerp(a, b, at - node) + nature.Out * (0.35f + 0.9f * nature.Along);
            var along = b - a;
            float length = along.Length();
            along = length > 1e-5f ? along / length : -Vector3.UnitY;
            // Mostly towards the person. Seen from the edge, petals look like splinters.
            var normal = new Vector3(place.X - _head.X, place.Y - _head.Y, -0.35f);
            normal -= along * Vector3.Dot(normal, along);
            length = normal.Length();
            return new Home
            {
                Place = place, Normal = length > 1e-4f ? normal / length : -Vector3.UnitZ, Along = along,
                Strength = _shape.Strengths[(int)Joint.Head] * Math.Min(1, 5 * (1.05f - nature.Along)),
                Energy = Maths.Lerp(_hair.Liveliness(nature.Index, node), _hair.Liveliness(nature.Index, node + 1), at - node)
            };
        }

        /// <summary>Slowly round the body, one way for some and the other way for the rest.</summary>
        private Home Drifting(in Nature nature)
        {
            var turn = Spirograph.Circle(nature.Out.Z + (nature.Seed < 0.5f ? _mood.Flow : -_mood.Flow));
            float wide = nature.Out.X * (1 - 0.12f * _settled);
            var middle = (_middle + _hips) / 2;
            return new Home
            {
                Place = new Vector3(middle.X + turn.X * wide, middle.Y + nature.Out.Y, 0.65f * turn.Y * wide),
                Normal = -Vector3.UnitZ, Along = -Vector3.UnitY, Strength = 0.85f * _shape.Strengths[(int)Joint.LeftShoulder]
            };
        }

        // ---- Handing them over to be drawn ----

        /// <summary>
        /// Copies the petals in drawing order, furthest first, so that nearer ones cover them. Sorting into shelves by
        /// depth is close enough, and those on one shelf keep the same order every frame, so they do not flicker.
        /// </summary>
        public void CopyTo(Petal[] ordered)
        {
            Array.Clear(_shelves, 0, _shelves.Length);
            for (int i = 0; i < _petals.Length; i++) _shelves[Shelf(_petals[i].Place.Z) + 1]++;
            for (int i = 0; i < Shelves; i++) _shelves[i + 1] += _shelves[i];
            for (int i = 0; i < _petals.Length; i++) ordered[_shelves[Shelf(_petals[i].Place.Z)]++] = _petals[i];
        }

        private static int Shelf(float z) => Math.Clamp((int)((Furthest - z) / (Furthest - Nearest) * Shelves), 0, Shelves - 1);

        /// <summary>From 0 to 1. System.Random is too slow for this many, and this repeats exactly in tests.</summary>
        private float Random()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return (_random >> 8) / 16777216f;
        }
    }
}
