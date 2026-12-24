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
        /// <summary>How lively each part is, from 0 when still to 1 when moving fast.</summary>
        public readonly float[] Energies = new float[JointCount];

        public bool Visible
        {
            get
            {
                foreach (float s in Strengths) if (s > 0.004f) return true;
                return false;
            }
        }

        /// <summary>Copies another shape, with each part shown only as strongly as its share says.</summary>
        public void CopyFrom(AvatarShape other, float[] shares)
        {
            other.Places.CopyTo(Places, 0);
            other.Energies.CopyTo(Energies, 0);
            for (int i = 0; i < JointCount; i++) Strengths[i] = other.Strengths[i] * shares[i];
        }

        /// <summary>Drifts after another shape, which makes a trail when several follow each other. Lively parts lag further behind.</summary>
        public void Follow(AvatarShape other, float dt, float calmSeconds, float livelySeconds)
        {
            for (int i = 0; i < JointCount; i++)
            {
                Energies[i] += (other.Energies[i] - Energies[i]) * Maths.Follow(dt, calmSeconds);
                float f = Maths.Follow(dt, Maths.Lerp(calmSeconds, livelySeconds, Energies[i]));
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
        private const float FollowSeconds = 0.05f, RestSeconds = 0.3f, CalmTrailSeconds = 0.05f, LivelyTrailSeconds = 0.12f;
        private const float PartFadeSeconds = 0.35f, AppearSeconds = 0.9f;
        private const float FurthestAside = 1.2f, FurthestDown = 0.7f, FurthestUp = 0.4f; // metres
        // The camera's height and tilt are unknown, so rising and sinking are measured from the recent usual height.
        private const float UsualHeightSeconds = 10;
        // Speeds in metres a second. Slower than StillSpeed is taken for wobble in the tracking.
        private const float StillSpeed = 0.25f, LivelySpeed = 2.4f, EnergyRise = 0.07f, EnergyFall = 0.7f;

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
        /// <summary>How lively the whole body is, 0 to 1.</summary>
        public float Energy { get; private set; }

        public void Update(float dt)
        {
            if (dt <= 0) return;
            _shoulders.Read(dt);
            bool fresh = _shoulders.Seen && _presence <= 0;
            _presence = Math.Clamp(_presence + (Wanted && _shoulders.Seen ? dt : -dt) / AppearSeconds, 0, 1);
            // While the shoulders are lost, the avatar holds its last shape as it fades.
            if (_shoulders.Seen) FollowPerson(dt, fresh);

            var shape = _trail[0];
            float total = 0;
            for (int i = 0; i < Parts.Length; i++)
            {
                var place = _middle + _places[i] * MetresPerWidth;
                // A part that is only just coming into sight moves to its place, which is not the person moving.
                float speed = fresh ? 0 : Vector2.Distance(place, shape.Places[i]) / dt * Maths.Smooth(_weights[i]);
                float energy = Math.Clamp((speed - StillSpeed) / (LivelySpeed - StillSpeed), 0, 1);
                shape.Energies[i] += (energy - shape.Energies[i]) * Maths.Follow(dt, energy > shape.Energies[i] ? EnergyRise : EnergyFall);
                total += shape.Energies[i];
                shape.Places[i] = place;
                shape.Strengths[i] = Maths.Smooth(_weights[i]) * Maths.Smooth(_presence);
            }
            // Two or three lively limbs are enough to count as fully lively.
            Energy = Math.Min(1, 2.5f * total / Parts.Length);
            for (int i = 1; i < _trail.Length; i++)
            {
                if (fresh) shape.Places.CopyTo(_trail[i].Places, 0);
                _trail[i].Follow(_trail[i - 1], dt, CalmTrailSeconds, LivelyTrailSeconds);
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
}
