using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// The walls and ceiling as one sheet, for things that grow. S runs round the foot of the walls in metres, from the
    /// middle of the front wall and to the right. H runs up the wall, and then in across the ceiling.
    /// </summary>
    public sealed class WallMap
    {
        private readonly float _x, _z;
        public readonly Room Room;

        public WallMap(Room room) { Room = room; _x = room.Width / 2; _z = room.Depth / 2; }

        /// <summary>All the way round.</summary>
        public float Around => 4 * (_x + _z);

        /// <summary>The short way from one S to another.</summary>
        public float Across(float from, float to)
        {
            float d = to - from;
            return d - Around * MathF.Round(d / Around);
        }

        /// <summary>What a direction from the eye points at. Pointing at the floor gives the foot of the wall.</summary>
        public Vector2 Find(Vector3 direction)
        {
            // Straight up or down has no wall, so it leans a little towards the front one.
            if (Math.Abs(direction.X) + Math.Abs(direction.Z) < 1e-3f) direction.Z = 1e-3f;
            float ax = Math.Abs(direction.X) / _x, az = Math.Abs(direction.Z) / _z, most = Math.Max(ax, az);
            // Straight out to the wall, even when the ceiling is in the way.
            float t = 1 / most, x = direction.X * t, z = direction.Z * t;
            float y = Room.Eye.Y + direction.Y * t, h = Math.Max(0, y);
            if (y > Room.Height)
            {
                float share = (Room.Height - Room.Eye.Y) / (y - Room.Eye.Y);
                h = Room.Height + (1 - share) * (az >= ax ? _z : _x);
            }
            float s = az >= ax ? direction.Z > 0 ? x : 2 * _x + 2 * _z - x : direction.X > 0 ? _x + _z - z : -_x - _z + z;
            return new Vector2(Across(0, s), h);
        }

        /// <summary>The place on the wall or ceiling.</summary>
        public Vector3 Place(float s, float h)
        {
            s = Across(0, s);
            float side = Math.Abs(s), y = Math.Min(h, Room.Height), x, z;
            if (side <= _x) { x = s; z = _z; }
            else if (side <= _x + 2 * _z) { x = Math.Sign(s) * _x; z = _x + _z - side; }
            else { x = Math.Sign(s) * (2 * _x + 2 * _z - side); z = -_z; }
            // On the ceiling everything runs towards the middle, so that nothing tears at the corners.
            float share = Math.Max(0, 1 - Math.Max(0, h - Room.Height) / (side > _x && side <= _x + 2 * _z ? _x : _z));
            return new Vector3(x * share, y, z * share);
        }
    }

    /// <summary>One hand as a brush on the walls: where it is on them, and how fast it is going, in metres.</summary>
    public struct WallHand
    {
        public bool Known;
        /// <summary>S and H, as in WallMap.</summary>
        public Vector2 Place, Speed;
        /// <summary>How far it is held out from the body, 0 to 1. A hand hanging at the person's side is 0.</summary>
        public float Reach;
        /// <summary>How far it moved in this frame.</summary>
        public Vector2 Step;
        public Vector3 Pointing;
    }

    /// <summary>Follows both hands over the walls, for anything painted, grown or thrown there.</summary>
    public sealed class WallHands
    {
        private const float SpeedSeconds = 0.07f, FurthestStep = 1.6f; // further in one frame is a jump and not a movement
        private readonly WallMap _map;
        public WallHand Left, Right;

        /// <summary>
        /// Whether a hand is held out over the foot of the walls, as for planting. Not while the other one is held up,
        /// because then they are turning something between them.
        /// </summary>
        public bool Low => (Reaches(Left) && Left.Place.Y < Garden.PlantBelow || Reaches(Right) && Right.Place.Y < Garden.PlantBelow)
            && !(Reaches(Left) && Left.Place.Y > HeldUp) && !(Reaches(Right) && Right.Place.Y > HeldUp);
        private const float HeldUp = 1.3f;
        private static bool Reaches(in WallHand hand) => hand.Known && hand.Reach > 0.5f;

        public WallHands(WallMap map) { _map = map; }

        public void Update(in BodyInput body, float dt)
        {
            if (dt <= 0) return;
            Follow(ref Left, body.Left, dt);
            Follow(ref Right, body.Right, dt);
        }

        private void Follow(ref WallHand hand, in HandPoint now, float dt)
        {
            if (now.Sure <= 0 || now.Brush == Vector3.Zero) { hand = default; return; }
            var place = _map.Find(now.Brush);
            var step = new Vector2(_map.Across(hand.Place.X, place.X), place.Y - hand.Place.Y);
            bool jumped = !hand.Known || step.Length() > FurthestStep;
            hand.Step = jumped ? Vector2.Zero : step;
            hand.Speed = jumped ? Vector2.Zero : hand.Speed + (step / dt - hand.Speed) * Maths.Follow(dt, SpeedSeconds);
            hand.Place = place;
            hand.Pointing = now.Brush;
            hand.Reach = now.Reach * now.Sure;
            hand.Known = true;
        }
    }
}
