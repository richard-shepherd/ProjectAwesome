using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// A person's shoulders in the camera's picture. Measuring everything else from them, in shoulder widths, makes it
    /// the same at any distance and for any build, and with the hips and legs out of sight.
    /// </summary>
    public sealed class Shoulders
    {
        // A point must be seen clearly to be taken up, but is kept through moments of doubt.
        public const float SureToStart = 0.6f, SureToKeep = 0.35f;
        private const float WidthRise = 0.3f, WidthFall = 3f, ForgetSeconds = 1f;

        private readonly BodyPose _pose;
        private float _unseen;

        public Shoulders(BodyPose pose) { _pose = pose; }

        public bool Seen { get; private set; }
        /// <summary>Between the shoulders, in picture heights from the bottom left.</summary>
        public Vector2 Centre { get; private set; }
        /// <summary>In picture heights.</summary>
        public float Width { get; private set; }

        public void Read(float dt)
        {
            Vector2 left = Place(BodyPart.LeftShoulder), right = Place(BodyPart.RightShoulder);
            Seen = _pose.Found && Math.Min(_pose[BodyPart.LeftShoulder].Confidence, _pose[BodyPart.RightShoulder].Confidence) >= SureToKeep;
            _unseen = Seen ? 0 : _unseen + dt;
            // Whoever appears next may be someone else, or have moved.
            if (_unseen > ForgetSeconds) Width = 0;
            if (Seen)
            {
                // Turning sideways makes the shoulders look narrower, so a smaller width is only believed slowly.
                float width = Vector2.Distance(left, right);
                Width = Width <= 0 ? width : Width + (width - Width) * Maths.Follow(dt, width > Width ? WidthRise : WidthFall);
            }
            Seen &= Width > 0.01f;
            Centre = (left + right) / 2;
        }

        /// <summary>Where a part is from the middle of the shoulders, in shoulder widths. Only valid while they are seen.</summary>
        public Vector2 From(BodyPart part) => (Place(part) - Centre) / Width;

        // In picture heights both ways, so that shapes keep their proportions.
        private Vector2 Place(BodyPart part)
        {
            var p = _pose[part].Picture;
            return new Vector2(p.X * _pose.Aspect, p.Y);
        }
    }
}
