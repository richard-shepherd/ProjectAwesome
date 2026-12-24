using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// The air in the room, as a thin layer wrapped round the person. Hands push it, and it carries on by itself: a
    /// sweep becomes a gust that travels round the walls, and circling becomes a whirlpool. It cannot be squeezed,
    /// which is what makes it curl instead of only spreading out.
    /// </summary>
    public sealed class AirField
    {
        // To be tuned by trying it. Metres and seconds.
        private const float HandReach = 0.38f, HandGain = 0.6f, FastestAir = 4.5f, HandSeconds = 0.05f, SpeedSeconds = 0.07f;
        private const float StillHand = 0.25f, MovingHand = 1.2f; // as it would be at the wall
        private const float FadeSeconds = 1.8f, FurthestTurn = 0.6f; // radians in one frame; further is a jump and not a movement
        private const float LongestStep = 1 / 30f, Calm = 0.02f;

        /// <summary>How far from the person the layer is, for turning angles into metres.</summary>
        public const float Radius = 2.6f;
        private const int Around = 96, High = 20, Rounds = 8;
        private const float Cell = 2 * (float)Math.PI * Radius / Around;
        private const float EyeHeight = 1.6f;

        private struct Hand
        {
            public bool Known;
            public Vector2 Place, Speed;
        }

        // Plain numbers, because this is worked through many times a frame and vectors are slow in Unity.
        private float[] _x = new float[Around * High], _y = new float[Around * High], _nextX = new float[Around * High], _nextY = new float[Around * High];
        private readonly float[] _pressure = new float[Around * High], _squeeze = new float[Around * High];
        private Hand _left, _right;

        /// <summary>Whether any of it is moving enough to matter.</summary>
        public bool Moving { get; private set; }

        /// <param name="strength">How much the hands move the air, 0 to 1.</param>
        public void Update(in BodyInput body, float strength, float dt)
        {
            if (dt <= 0) return;
            var leftFrom = _left.Place; var rightFrom = _right.Place;
            bool left = Follow(ref _left, body.Left, dt), right = Follow(ref _right, body.Right, dt);
            bool pushed = strength > 0 && (left || right);
            if (!pushed && !Moving) return;

            int steps = Math.Max(1, (int)Math.Ceiling(dt / LongestStep));
            for (int k = 0; k < steps; k++)
            {
                if (left) Push(leftFrom, _left, strength, dt / steps);
                if (right) Push(rightFrom, _right, strength, dt / steps);
                Carry(dt / steps);
                Balance();
            }
        }

        /// <summary>How the air moves at a place: x to the right round the person, and y up, in metres a second.</summary>
        /// <param name="angle">Radians to the right of straight ahead.</param>
        public Vector2 At(float angle, float height)
        {
            if (!Moving) return Vector2.Zero;
            Read(angle * Radius / Cell, height / Cell - 0.5f, out float x, out float y);
            return new Vector2(x, y);
        }

        /// <summary>The same, as a movement in the room, for a place measured from the person's feet.</summary>
        public Vector3 At(Vector3 fromPerson)
        {
            if (!Moving) return Vector3.Zero;
            float r = (float)Math.Sqrt(fromPerson.X * fromPerson.X + fromPerson.Z * fromPerson.Z);
            if (r < 1e-3f) return Vector3.Zero;
            var air = At((float)Math.Atan2(fromPerson.X, fromPerson.Z), fromPerson.Y);
            return new Vector3(fromPerson.Z / r * air.X, air.Y, -fromPerson.X / r * air.X);
        }

        /// <summary>Works out how fast a hand sweeps over the layer. False if it is still, unseen or has only just been found.</summary>
        private static bool Follow(ref Hand hand, in HandPoint now, float dt)
        {
            if (now.Sure <= 0) { hand = default; return false; }
            var d = now.Pointing;
            float level = Math.Max(0.3f, (float)Math.Sqrt(d.X * d.X + d.Z * d.Z));
            var place = new Vector2((float)Math.Atan2(d.X, d.Z) * Radius, EyeHeight + d.Y / level * Radius);
            var step = new Vector2(Across(place.X - hand.Place.X), place.Y - hand.Place.Y);
            bool jumped = !hand.Known || step.Length() > FurthestTurn * Radius;
            // Tracking arrives in steps, slower than the pictures are drawn.
            hand.Speed = jumped ? Vector2.Zero : hand.Speed + (step / dt * now.Sure - hand.Speed) * Maths.Follow(dt, SpeedSeconds);
            hand.Place = place;
            hand.Known = true;
            return !jumped && hand.Speed.Length() > StillHand;
        }

        /// <summary>The short way round, in metres.</summary>
        private static float Across(float x)
        {
            const float all = Around * Cell;
            while (x > all / 2) x -= all;
            while (x < -all / 2) x += all;
            return x;
        }

        private void Push(Vector2 from, in Hand hand, float strength, float dt)
        {
            float speed = hand.Speed.Length();
            var wanted = hand.Speed * Math.Min(HandGain, FastestAir / speed);
            float grip = strength * Maths.Smooth((speed - StillHand) / (MovingHand - StillHand)) * Maths.Follow(dt, HandSeconds);
            if (grip <= 0) return;
            // Along the whole way it went, so that a quick sweep does not leave gaps.
            float wayX = Across(hand.Place.X - from.X), wayY = hand.Place.Y - from.Y;
            float length = Math.Max(wayX * wayX + wayY * wayY, 1e-8f);
            for (int y = 0; y < High; y++)
                for (int x = 0; x < Around; x++)
                {
                    float px = Across(x * Cell - from.X), py = (y + 0.5f) * Cell - from.Y;
                    float t = Math.Clamp((px * wayX + py * wayY) / length, 0, 1);
                    px -= wayX * t;
                    py -= wayY * t;
                    float near = (px * px + py * py) / (HandReach * HandReach);
                    if (near > 6) continue;
                    float share = grip * MathF.Exp(-near);
                    int i = y * Around + x;
                    _x[i] += (wanted.X - _x[i]) * share;
                    _y[i] += (wanted.Y - _y[i]) * share;
                }
            Moving = true;
        }

        /// <summary>Air is carried along by its own movement, and slowly comes to rest.</summary>
        private void Carry(float dt)
        {
            float keep = 1 - Maths.Follow(dt, FadeSeconds), cells = dt / Cell, fastest = 0;
            for (int y = 0, i = 0; y < High; y++)
                for (int x = 0; x < Around; x++, i++)
                {
                    Read(x - _x[i] * cells, y - _y[i] * cells, out float ax, out float ay);
                    ax *= keep;
                    ay *= keep;
                    _nextX[i] = ax;
                    _nextY[i] = ay;
                    float fast = ax * ax + ay * ay;
                    if (fast > fastest) fastest = fast;
                }
            (_x, _nextX) = (_nextX, _x);
            (_y, _nextY) = (_nextY, _y);
            Moving = fastest > Calm * Calm;
        }

        /// <summary>Lets it flow round to wherever it would be stretched or squeezed.</summary>
        private void Balance()
        {
            float[] ax = _x, ay = _y, p = _pressure, squeeze = _squeeze;
            // Nothing passes through the floor or the top, so beyond them it moves the opposite way.
            for (int y = 0, i = 0; y < High; y++)
                for (int x = 0; x < Around; x++, i++)
                {
                    float above = y + 1 < High ? ay[i + Around] : -ay[i], below = y > 0 ? ay[i - Around] : -ay[i];
                    squeeze[i] = 0.5f * (ax[x + 1 < Around ? i + 1 : i + 1 - Around] - ax[x > 0 ? i - 1 : i - 1 + Around] + above - below);
                }
            // It starts from the last answer, which is nearly right, so a few rounds are enough.
            for (int k = 0; k < Rounds; k++)
                for (int y = 0, i = 0; y < High; y++)
                {
                    int up = y + 1 < High ? Around : 0, down = y > 0 ? -Around : 0;
                    for (int x = 0; x < Around; x++, i++)
                        p[i] = 0.25f * (p[x + 1 < Around ? i + 1 : i + 1 - Around] + p[x > 0 ? i - 1 : i - 1 + Around] + p[i + up] + p[i + down] - squeeze[i]);
                }
            for (int y = 0, i = 0; y < High; y++)
            {
                int up = y + 1 < High ? Around : 0, down = y > 0 ? -Around : 0;
                for (int x = 0; x < Around; x++, i++)
                {
                    ax[i] -= 0.5f * (p[x + 1 < Around ? i + 1 : i + 1 - Around] - p[x > 0 ? i - 1 : i - 1 + Around]);
                    ay[i] -= 0.5f * (p[i + up] - p[i + down]);
                }
            }
        }

        /// <summary>Between the four nearest cells, in cells from the first.</summary>
        private void Read(float x, float y, out float ax, out float ay)
        {
            y = y < 0 ? 0 : y > High - 1.001f ? High - 1.001f : y;
            int x0 = (int)x, y0 = (int)y;
            if (x < x0) x0--;
            float tx = x - x0, ty = y - y0;
            while (x0 < 0) x0 += Around;
            while (x0 >= Around) x0 -= Around;
            int a = y0 * Around + x0, b = x0 + 1 < Around ? a + 1 : a + 1 - Around, c = a + Around, d = b + Around;
            float wa = (1 - tx) * (1 - ty), wb = tx * (1 - ty), wc = (1 - tx) * ty, wd = tx * ty;
            ax = _x[a] * wa + _x[b] * wb + _x[c] * wc + _x[d] * wd;
            ay = _y[a] * wa + _y[b] * wb + _y[c] * wc + _y[d] * wd;
        }
    }
}
