using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// Turns a tracked body into control by the hands. Everything is measured from the shoulders, in shoulder widths, so
    /// it works at any distance, for any build, and sitting down with the legs out of sight.
    /// </summary>
    public sealed class HandBody : IBodySource
    {
        // To be tuned by trying it. Lengths are in shoulder widths.
        private const float YawPerWidth = 40, FurthestYaw = 55, PitchPerWidth = 16, LevelHeight = -0.5f; // degrees; chest height is level
        private const float TogetherGap = 0.4f, WideGap = 3.4f, TurningGap = 0.6f;
        private const float FastHands = 6; // widths a second
        private const float FollowSeconds = 0.04f, FadeSeconds = 0.25f, SpeedSeconds = 0.1f;
        private const float WidthRise = 0.3f, WidthFall = 3f, ForgetSeconds = 1f;
        // A hand must be seen clearly to take control, but keeps it through moments of doubt.
        private const float SureToStart = 0.6f, SureToKeep = 0.35f;

        private struct Hand
        {
            public bool Seen;
            /// <summary>Fades in and out, so that nothing jumps when a hand is lost or found.</summary>
            public float Weight;
            public Vector2 Place;
        }

        private readonly BodyPose _pose;
        private Hand _left, _right;
        private float _width, _angle, _unseen;
        private bool _hasAngle;
        private BodyInput _input = new BodyInput { Pointing = Vector3.UnitZ, Spread = 0.35f };

        /// <param name="pose">Read afresh every time, so its owner can go on updating it.</param>
        public HandBody(BodyPose pose) { _pose = pose; }

        /// <summary>How many hands are in control: 0, 1 or 2.</summary>
        public int Hands => (_left.Weight > 0 ? 1 : 0) + (_right.Weight > 0 ? 1 : 0);

        public BodyInput Read(float dt)
        {
            _input.Turned = 0;
            if (dt <= 0) return _input;

            Vector2 left = Place(BodyPart.LeftShoulder), right = Place(BodyPart.RightShoulder);
            bool shoulders = _pose.Found && Math.Min(_pose[BodyPart.LeftShoulder].Confidence, _pose[BodyPart.RightShoulder].Confidence) >= SureToKeep;
            _unseen = shoulders ? 0 : _unseen + dt;
            // Whoever appears next may be someone else, or have moved.
            if (_unseen > ForgetSeconds) _width = 0;
            if (shoulders)
            {
                // Turning sideways makes the shoulders look narrower, so a smaller width is only believed slowly.
                float width = Vector2.Distance(left, right);
                _width = _width <= 0 ? width : _width + (width - _width) * Maths.Follow(dt, width > _width ? WidthRise : WidthFall);
            }
            shoulders &= _width > 0.01f;
            var centre = (left + right) / 2;
            float speed = Math.Max(Track(ref _left, BodyPart.LeftWrist, shoulders, centre, dt), Track(ref _right, BodyPart.RightWrist, shoulders, centre, dt));
            _input.Speed += (Math.Min(1, speed / FastHands) - _input.Speed) * Maths.Follow(dt, SpeedSeconds);

            float total = _left.Weight + _right.Weight;
            if (total <= 0) { _hasAngle = false; return _input; }
            _input.Pointing = Direction((_left.Place * _left.Weight + _right.Place * _right.Weight) / total);
            if (_left.Seen && _right.Seen) ReadBoth(_right.Place - _left.Place, dt);
            else _hasAngle = false;
            return _input;
        }

        private void ReadBoth(Vector2 apart, float dt)
        {
            float gap = apart.Length();
            float spread = Math.Clamp((gap - TogetherGap) / (WideGap - TogetherGap), 0, 1);
            _input.Spread += (spread - _input.Spread) * Maths.Follow(dt, FollowSeconds);

            // With the hands close together, the smallest movement would count as a large turn.
            if (gap < TurningGap) { _hasAngle = false; return; }
            float angle = (float)Math.Atan2(apart.Y, apart.X);
            if (_hasAngle) _input.Turned = (float)Math.IEEERemainder(angle - _angle, 2 * Math.PI);
            _angle = angle;
            _hasAngle = true;
        }

        /// <summary>Follows one hand and returns its speed, in shoulder widths a second.</summary>
        private float Track(ref Hand hand, BodyPart wrist, bool shoulders, Vector2 centre, float dt)
        {
            hand.Seen = shoulders && _pose[wrist].Confidence >= (hand.Seen ? SureToKeep : SureToStart);
            float speed = 0;
            if (hand.Seen)
            {
                var place = (Place(wrist) - centre) / _width;
                if (hand.Weight <= 0) hand.Place = place;
                var step = (place - hand.Place) * Maths.Follow(dt, FollowSeconds);
                hand.Place += step;
                speed = step.Length() / dt;
            }
            hand.Weight = Math.Clamp(hand.Weight + (hand.Seen ? dt : -dt) / FadeSeconds, 0, 1);
            return speed;
        }

        // In picture heights both ways, so that shapes keep their proportions.
        private Vector2 Place(BodyPart part)
        {
            var p = _pose[part].Picture;
            return new Vector2(p.X * _pose.Aspect, p.Y);
        }

        private static Vector3 Direction(Vector2 place)
        {
            const double degrees = Math.PI / 180;
            // Eases off towards the sides, so that a figure stays on the one monitor we have.
            double yaw = FurthestYaw * Math.Tanh(place.X * YawPerWidth / FurthestYaw) * degrees;
            double pitch = Math.Clamp((place.Y - LevelHeight) * PitchPerWidth, -80, 80) * degrees;
            return new Vector3((float)(Math.Sin(yaw) * Math.Cos(pitch)), (float)Math.Sin(pitch), (float)(Math.Cos(yaw) * Math.Cos(pitch)));
        }
    }
}
