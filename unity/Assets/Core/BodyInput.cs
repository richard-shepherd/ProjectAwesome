using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// What the person is doing, whichever device it came from. The mouse and the webcam fill this in now, and
    /// a depth camera and recordings will do the same later, so effects never know which is in use.
    /// </summary>
    public struct BodyInput
    {
        /// <summary>Unit direction from the person to where they point.</summary>
        public Vector3 Pointing;
        /// <summary>How far apart the hands are: 0 together, 1 wide.</summary>
        public float Spread;
        /// <summary>True while the person is holding the effect to reshape it, instead of moving it.</summary>
        public bool Holding;
        /// <summary>How far the hands have turned about each other since the last reading, in radians. Anticlockwise is positive.</summary>
        public float Turned;
        /// <summary>How fast the hands are moving, in any direction: 0 still, 1 fast. A source may leave it at 0.</summary>
        public float Speed;
        /// <summary>Each hand by itself. The mouse is a right hand.</summary>
        public HandPoint Left, Right;
    }

    /// <summary>Where one hand points.</summary>
    public struct HandPoint
    {
        /// <summary>Unit direction from the person.</summary>
        public Vector3 Pointing;
        /// <summary>From 0 when it cannot be seen to 1.</summary>
        public float Sure;
        /// <summary>The same as Pointing, but with a more generous aim, so that an easy reach covers the walls from the floor to the ceiling.</summary>
        public Vector3 Brush;
        /// <summary>How far it is held out from the body: 0 hanging at the person's side, 1 reaching.</summary>
        public float Reach;
    }

    public interface IBodySource
    {
        BodyInput Read(float dt);
    }
}
