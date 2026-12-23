using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    public enum Surface { Left, Front, Right, Back, Ceiling }

    /// <summary>One projected surface, as seen from inside the room.</summary>
    public readonly struct SurfaceFrame
    {
        public readonly Vector3 BottomLeft, Right, Up, Outward;
        public readonly float Width, Height;

        public SurfaceFrame(Vector3 bottomLeft, Vector3 right, Vector3 up, Vector3 outward, float width, float height)
        {
            BottomLeft = bottomLeft; Right = right; Up = up; Outward = outward; Width = width; Height = height;
        }

        public Vector3 Point(float u, float v) => BottomLeft + Right * (u * Width) + Up * (v * Height);
    }

    public readonly struct SurfaceHit
    {
        public readonly Surface Surface;
        public readonly float U, V, Distance;
        public SurfaceHit(Surface surface, float u, float v, float distance)
        {
            Surface = surface; U = u; V = v; Distance = distance;
        }
    }

    /// <summary>
    /// The room in metres. The floor is y = 0, its centre is the origin, the front wall is towards +z and
    /// +x is to the right (Unity's convention). The surfaces are windows into one 3D world, with
    /// perspective that is correct from Eye.
    /// </summary>
    public sealed class Room
    {
        public static readonly Surface[] Surfaces = (Surface[])Enum.GetValues(typeof(Surface));

        public readonly float Width, Depth, Height;
        public readonly Vector3 Eye;

        public Room(float width, float depth, float height, float eyeHeight)
        {
            if (!(width > 0 && depth > 0 && height > 0)) throw new ArgumentException("Room dimensions must be positive.");
            if (!(eyeHeight > 0 && eyeHeight < height)) throw new ArgumentException("The eye must be between the floor and the ceiling.");
            Width = width; Depth = depth; Height = height;
            Eye = new Vector3(0, eyeHeight, 0);
        }

        public SurfaceFrame Frame(Surface surface)
        {
            float x = Width / 2, z = Depth / 2;
            switch (surface)
            {
                case Surface.Front: return new SurfaceFrame(new Vector3(-x, 0, z), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, Width, Height);
                case Surface.Right: return new SurfaceFrame(new Vector3(x, 0, z), -Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX, Depth, Height);
                case Surface.Back: return new SurfaceFrame(new Vector3(x, 0, -z), -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitZ, Width, Height);
                case Surface.Left: return new SurfaceFrame(new Vector3(-x, 0, -z), Vector3.UnitZ, Vector3.UnitY, -Vector3.UnitX, Depth, Height);
                // The ceiling's bottom edge meets the top of the front wall.
                case Surface.Ceiling: return new SurfaceFrame(new Vector3(-x, Height, z), Vector3.UnitX, -Vector3.UnitZ, Vector3.UnitY, Width, Depth);
                default: throw new ArgumentOutOfRangeException(nameof(surface));
            }
        }

        /// <summary>The surface seen in a direction from the eye. False for the floor, which is not projected.</summary>
        public bool TryHit(Vector3 direction, out SurfaceHit hit)
        {
            foreach (var surface in Surfaces)
            {
                var f = Frame(surface);
                float towards = Vector3.Dot(direction, f.Outward);
                if (towards <= 1e-6f) continue;
                float t = Vector3.Dot(f.BottomLeft - Eye, f.Outward) / towards;
                var local = Eye + direction * t - f.BottomLeft;
                float u = Vector3.Dot(local, f.Right) / f.Width, v = Vector3.Dot(local, f.Up) / f.Height;
                const float e = 1e-4f;
                if (u < -e || u > 1 + e || v < -e || v > 1 + e) continue;
                hit = new SurfaceHit(surface, Math.Clamp(u, 0, 1), Math.Clamp(v, 0, 1), t * direction.Length());
                return true;
            }
            hit = default;
            return false;
        }

        /// <summary>Off-centre view extents (left, right, bottom, top) at distance 1 from the eye.</summary>
        public (float left, float right, float bottom, float top) ViewExtents(Surface surface)
        {
            var f = Frame(surface);
            var corner = f.BottomLeft - Eye;
            float d = Vector3.Dot(corner, f.Outward);
            float l = Vector3.Dot(corner, f.Right), b = Vector3.Dot(corner, f.Up);
            return (l / d, (l + f.Width) / d, b / d, (b + f.Height) / d);
        }
    }

    /// <summary>The surfaces unfolded flat: four walls in a row, with the ceiling above the front wall.</summary>
    public sealed class FlatLayout
    {
        private readonly Room _room;
        public readonly float Gap;
        public FlatLayout(Room room, float gap) { _room = room; Gap = gap; }

        public float Width => 2 * (_room.Width + _room.Depth) + 3 * Gap;
        public float Height => _room.Height + Gap + _room.Depth;

        public (float x, float y, float width, float height) Rect(Surface surface)
        {
            float w = _room.Width, d = _room.Depth, h = _room.Height;
            switch (surface)
            {
                case Surface.Left: return (0, 0, d, h);
                case Surface.Front: return (d + Gap, 0, w, h);
                case Surface.Right: return (d + w + 2 * Gap, 0, d, h);
                case Surface.Back: return (2 * d + w + 3 * Gap, 0, w, h);
                case Surface.Ceiling: return (d + Gap, h + Gap, w, d);
                default: throw new ArgumentOutOfRangeException(nameof(surface));
            }
        }

        /// <summary>The direction from the eye to a point on the layout. False if the point is on no surface.</summary>
        public bool TryDirection(float x, float y, out Vector3 direction)
        {
            foreach (var surface in Room.Surfaces)
            {
                var r = Rect(surface);
                float u = (x - r.x) / r.width, v = (y - r.y) / r.height;
                if (u < 0 || u > 1 || v < 0 || v > 1) continue;
                direction = Vector3.Normalize(_room.Frame(surface).Point(u, v) - _room.Eye);
                return true;
            }
            direction = default;
            return false;
        }
    }
}
