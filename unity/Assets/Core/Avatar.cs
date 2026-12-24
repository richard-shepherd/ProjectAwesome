using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>The parts of the body the avatar is drawn from. Left and right are the person's own.</summary>
    public enum Joint
    {
        Head, LeftShoulder, RightShoulder, LeftElbow, RightElbow, LeftWrist, RightWrist, LeftHand, RightHand,
        LeftHip, RightHip, LeftKnee, RightKnee, LeftAnkle, RightAnkle, LeftFoot, RightFoot
    }

    /// <summary>The avatar at one moment.</summary>
    public sealed class AvatarShape
    {
        public static readonly int JointCount = Enum.GetValues(typeof(Joint)).Length;

        /// <summary>In metres: x to the right of the room's middle, y up from the floor.</summary>
        public readonly Vector2[] Places = new Vector2[JointCount];
        /// <summary>How strongly each part shows, 0 to 1. Parts the camera cannot see fade away.</summary>
        public readonly float[] Strengths = new float[JointCount];

        public bool Visible
        {
            get
            {
                foreach (float s in Strengths) if (s > 0.004f) return true;
                return false;
            }
        }

        /// <summary>Drifts after another shape, which makes a trail when several follow each other.</summary>
        public void Follow(AvatarShape other, float dt, float seconds)
        {
            float f = Maths.Follow(dt, seconds);
            for (int i = 0; i < JointCount; i++)
            {
                Places[i] += (other.Places[i] - Places[i]) * f;
                Strengths[i] += (other.Strengths[i] - Strengths[i]) * f;
            }
        }
    }

    /// <summary>
    /// Turns the tracked body into a life-sized figure that faces the person like a mirror image, with a trail of
    /// earlier ones behind it. It only shows what they do: effects come from the person and never from the avatar.
    /// </summary>
    public sealed class AvatarBody
    {
        // To be tuned by eye. Lengths are in shoulder widths unless they say otherwise.
        private const float MetresPerWidth = 0.37f, ShoulderHeight = 1.42f; // shoulder height in metres
        private const float FollowSeconds = 0.05f, RestSeconds = 0.3f, TrailSeconds = 0.09f;
        private const float PartFadeSeconds = 0.35f, AppearSeconds = 0.9f;
        private const float FurthestAside = 1.2f, FurthestDown = 0.7f, FurthestUp = 0.4f; // metres
        // The camera's height and tilt are unknown, so rising and sinking are measured from the recent usual height.
        private const float UsualHeightSeconds = 10;

        private readonly struct Part
        {
            public readonly BodyPart Source;
            /// <summary>The joint it hangs from, and where it hangs while it is out of sight.</summary>
            public readonly int Parent;
            public readonly Vector2 Rest;
            public Part(BodyPart source, int parent, float x, float y) { Source = source; Parent = parent; Rest = new Vector2(x, y); }
        }

        // In the order of Joint, with every parent before its children. A parent of -1 is the middle of the shoulders.
        private static readonly Part[] Parts =
        {
            new Part(BodyPart.Nose, -1, 0, 0.65f),
            new Part(BodyPart.LeftShoulder, -1, -0.5f, 0), new Part(BodyPart.RightShoulder, -1, 0.5f, 0),
            new Part(BodyPart.LeftElbow, 1, -0.15f, -0.8f), new Part(BodyPart.RightElbow, 2, 0.15f, -0.8f),
            new Part(BodyPart.LeftWrist, 3, 0, -0.7f), new Part(BodyPart.RightWrist, 4, 0, -0.7f),
            new Part(BodyPart.LeftIndex, 5, 0, -0.25f), new Part(BodyPart.RightIndex, 6, 0, -0.25f),
            new Part(BodyPart.LeftHip, 1, 0.18f, -1.4f), new Part(BodyPart.RightHip, 2, -0.18f, -1.4f),
            new Part(BodyPart.LeftKnee, 9, 0, -1.1f), new Part(BodyPart.RightKnee, 10, 0, -1.1f),
            new Part(BodyPart.LeftAnkle, 11, 0, -1.1f), new Part(BodyPart.RightAnkle, 12, 0, -1.1f),
            new Part(BodyPart.LeftFoot, 13, -0.12f, -0.12f), new Part(BodyPart.RightFoot, 14, 0.12f, -0.12f)
        };

        private readonly BodyPose _pose;
        private readonly Shoulders _shoulders;
        private readonly AvatarShape[] _trail;
        private readonly Vector2[] _places = new Vector2[AvatarShape.JointCount];
        private readonly float[] _weights = new float[AvatarShape.JointCount];
        private readonly bool[] _seen = new bool[AvatarShape.JointCount];
        private Vector2 _middle;
        private float _usualHeight, _presence;

        /// <param name="pose">Read afresh every time, so its owner can go on updating it.</param>
        /// <param name="trail">How many shapes to keep, counting the avatar itself.</param>
        public AvatarBody(BodyPose pose, int trail)
        {
            _pose = pose;
            _shoulders = new Shoulders(pose);
            _trail = new AvatarShape[trail];
            for (int i = 0; i < trail; i++) _trail[i] = new AvatarShape();
        }

        /// <summary>Whether the avatar is wanted. It fades in and out when this changes.</summary>
        public bool Wanted { get; set; } = true;
        /// <summary>The avatar, or one of the shapes trailing after it.</summary>
        public AvatarShape this[int i] => _trail[i];
        public int Count => _trail.Length;

        public void Update(float dt)
        {
            if (dt <= 0) return;
            _shoulders.Read(dt);
            bool fresh = _shoulders.Seen && _presence <= 0;
            _presence = Math.Clamp(_presence + (Wanted && _shoulders.Seen ? dt : -dt) / AppearSeconds, 0, 1);
            // While the shoulders are lost, the avatar holds its last shape as it fades.
            if (_shoulders.Seen) FollowPerson(dt, fresh);

            var shape = _trail[0];
            for (int i = 0; i < Parts.Length; i++)
            {
                shape.Places[i] = _middle + _places[i] * MetresPerWidth;
                shape.Strengths[i] = Maths.Smooth(_weights[i]) * Maths.Smooth(_presence);
            }
            for (int i = 1; i < _trail.Length; i++)
            {
                if (fresh) shape.Places.CopyTo(_trail[i].Places, 0);
                _trail[i].Follow(_trail[i - 1], dt, TrailSeconds);
            }
        }

        private void FollowPerson(float dt, bool fresh)
        {
            var centre = _shoulders.Centre;
            float metres = MetresPerWidth / _shoulders.Width;
            _usualHeight = fresh ? centre.Y : _usualHeight + (centre.Y - _usualHeight) * Maths.Follow(dt, UsualHeightSeconds);
            var middle = new Vector2(
                Math.Clamp((centre.X - _pose.Aspect / 2) * metres, -FurthestAside, FurthestAside),
                ShoulderHeight + Math.Clamp((centre.Y - _usualHeight) * metres, -FurthestDown, FurthestUp));
            _middle = fresh ? middle : _middle + (middle - _middle) * Maths.Follow(dt, FollowSeconds);

            for (int i = 0; i < Parts.Length; i++)
            {
                var part = Parts[i];
                var point = _pose[part.Source];
                _seen[i] = InPicture(point.Picture) && point.Confidence >= (_seen[i] ? Shoulders.SureToKeep : Shoulders.SureToStart);
                // The shoulders have already been judged good enough.
                if (part.Parent < 0 && i != (int)Joint.Head) _seen[i] = true;
                var place = _seen[i] ? i == (int)Joint.Head ? Head() : _shoulders.From(part.Source)
                    : part.Rest + (part.Parent < 0 ? Vector2.Zero : _places[part.Parent]);
                _places[i] = fresh ? place : _places[i] + (place - _places[i]) * Maths.Follow(dt, _seen[i] ? FollowSeconds : RestSeconds);
                _weights[i] = fresh ? (_seen[i] ? 1 : 0) : Math.Clamp(_weights[i] + (_seen[i] ? dt : -dt) / PartFadeSeconds, 0, 1);
            }
        }

        // The ears hold steadier than the nose, but the nose shows a nod or a turn.
        private Vector2 Head() =>
            Vector2.Lerp((_shoulders.From(BodyPart.LeftEar) + _shoulders.From(BodyPart.RightEar)) / 2, _shoulders.From(BodyPart.Nose), 0.3f);

        // The tracker goes on guessing at parts that have left the picture.
        private static bool InPicture(Vector2 p) => p.X >= 0 && p.X <= 1 && p.Y >= 0 && p.Y <= 1;
    }

    /// <summary>The laser lines that draw an avatar: hand to hand, down each side to the foot, and a loop for the head.</summary>
    public sealed class AvatarLines
    {
        private const int Steps = 20; // points between one control point and the next
        private const int ArmControls = 9, SideControls = 6, HeadControls = 11;
        public const int PointCount = (ArmControls + 2 * SideControls + HeadControls - 4) * Steps + 4;
        private const float HeadHalfWidth = 0.10f, HeadHalfHeight = 0.135f; // metres

        /// <summary>In metres, as in AvatarShape. The lines follow one another.</summary>
        public readonly Vector3[] Points = new Vector3[PointCount];
        /// <summary>The strength of the line at each point. At the last point of a line it is -1 minus the strength.</summary>
        public readonly float[] Strengths = new float[PointCount];

        private readonly Vector2[] _places = new Vector2[HeadControls];
        private readonly float[] _strengths = new float[HeadControls];
        private int _controls, _count;

        public void Fill(AvatarShape s)
        {
            _count = 0;
            Vector2 left = s.Places[(int)Joint.LeftShoulder], right = s.Places[(int)Joint.RightShoulder];
            var middle = (left + right) / 2;
            float shoulders = s.Strengths[(int)Joint.LeftShoulder];

            Add(s, Joint.LeftHand); Add(s, Joint.LeftWrist); Add(s, Joint.LeftElbow); Add(s, Joint.LeftShoulder);
            Add(middle + new Vector2(0, 0.03f), shoulders);
            Add(s, Joint.RightShoulder); Add(s, Joint.RightElbow); Add(s, Joint.RightWrist); Add(s, Joint.RightHand);
            Finish();

            Side(s, middle, left, Joint.LeftHip, Joint.LeftKnee, Joint.LeftAnkle, Joint.LeftFoot);
            Side(s, middle, right, Joint.RightHip, Joint.RightKnee, Joint.RightAnkle, Joint.RightFoot);
            HeadLoop(s, middle);
        }

        private void Side(AvatarShape s, Vector2 middle, Vector2 shoulder, Joint hip, Joint knee, Joint ankle, Joint foot)
        {
            float strength = s.Strengths[(int)Joint.LeftShoulder];
            var hipPlace = s.Places[(int)hip];
            var down = hipPlace - shoulder;
            // It comes out of the arm's line just inside the shoulder, and draws in at the waist.
            Add(Vector2.Lerp(shoulder, middle, 0.12f), 0.3f * strength);
            var hips = (s.Places[(int)Joint.LeftHip] + s.Places[(int)Joint.RightHip]) / 2;
            Add(Vector2.Lerp(shoulder + down * 0.62f, Vector2.Lerp(middle, hips, 0.62f), 0.25f), Maths.Lerp(strength, s.Strengths[(int)hip], 0.4f));
            Add(s, hip); Add(s, knee); Add(s, ankle); Add(s, foot);
            Finish();
        }

        private void HeadLoop(AvatarShape s, Vector2 middle)
        {
            var head = s.Places[(int)Joint.Head];
            float strength = s.Strengths[(int)Joint.Head];
            var up = head - middle;
            up = up.LengthSquared() > 1e-4f ? Vector2.Normalize(up) : Vector2.UnitY;
            var across = new Vector2(up.Y, -up.X);
            var neck = Vector2.Lerp(middle, head - up * HeadHalfHeight, 0.55f);
            // Like a ribbon: up from one side of the chest, round the head, and down to the other side.
            for (int i = -5; i <= 5; i++)
            {
                int side = Math.Sign(i), step = Math.Abs(i);
                if (step == 5) Add(middle + across * (0.07f * side) - up * 0.16f, 0);
                else if (step == 4) Add(neck + across * (0.012f * side), 0.8f * strength);
                else
                {
                    // Round the head from the top, 47 degrees at a time, on the far side from the chest end.
                    var round = Spirograph.Circle(step * 47 * Math.PI / 180);
                    Add(head - across * (HeadHalfWidth * side * round.Y) + up * (HeadHalfHeight * round.X), strength);
                }
            }
            Finish();
        }

        private void Add(AvatarShape s, Joint joint) => Add(s.Places[(int)joint], s.Strengths[(int)joint]);

        private void Add(Vector2 place, float strength)
        {
            _places[_controls] = place;
            _strengths[_controls++] = strength;
        }

        /// <summary>Draws a smooth curve through the control points gathered so far.</summary>
        private void Finish()
        {
            int last = _controls - 1;
            for (int i = 0; i < last; i++)
            {
                Vector2 b = _places[i], c = _places[i + 1];
                Vector2 a = i > 0 ? _places[i - 1] : 2 * b - c, d = i + 1 < last ? _places[i + 2] : 2 * c - b;
                for (int k = 0; k < Steps; k++)
                {
                    float t = k / (float)Steps;
                    Put(Curve(a, b, c, d, t), Maths.Lerp(_strengths[i], _strengths[i + 1], Maths.Smooth(t)));
                }
            }
            Put(_places[last], -1 - _strengths[last]);
            _controls = 0;
        }

        private void Put(Vector2 place, float strength)
        {
            Points[_count] = new Vector3(place, 0);
            Strengths[_count++] = strength;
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
