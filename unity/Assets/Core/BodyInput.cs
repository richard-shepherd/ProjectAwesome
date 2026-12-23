using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// What the person is doing, whichever device it came from. The mouse fills this in now, and webcam,
    /// depth camera and recordings will do the same later, so effects never know which is in use.
    /// </summary>
    public struct BodyInput
    {
        /// <summary>Unit direction from the person to where they point.</summary>
        public Vector3 Pointing;
        /// <summary>How far apart the hands are: 0 together, 1 wide.</summary>
        public float Spread;
        /// <summary>True while the person is holding the effect to reshape it, instead of moving it.</summary>
        public bool Holding;
    }

    public interface IBodySource
    {
        BodyInput Read(float dt);
    }
}
