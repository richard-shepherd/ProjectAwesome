using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// A fan of laser beams from far beyond the front wall, passing over the person along the walls and ceiling. The
    /// hands hold it as they hold the figure: where they point aims it, apart or together opens and closes it, and
    /// turning them like a steering wheel turns it.
    /// </summary>
    public sealed class BeamFan
    {
        // To be tuned by trying it. Metres, seconds and radians.
        private const float AimSeconds = 0.18f, OpenSeconds = 0.15f, Narrow = 0.45f, SourceAway = 11, PastPerson = 7, Radius = 7.5f;
        private const float RestTurn = 0.10f, TurnFall = 0.8f, FastestTurn = 5;

        private Vector3 _aim = Vector3.UnitZ;
        private float _open = 0.4f, _roll, _turn = RestTurn;

        /// <summary>Where they come from, measured from the eye.</summary>
        public Vector3 Source => _aim * SourceAway;
        /// <summary>How far round it is spread. A whole turn makes a tunnel.</summary>
        public float Spread => Maths.Lerp(Narrow, 2 * MathF.PI, _open);
        public float Roll => _roll;
        public float Energy { get; private set; }

        public void Update(in BodyInput body, float dt)
        {
            if (dt <= 0) return;
            var ahead = body.Pointing;
            // Always from somewhere ahead, however far round or up the hands go.
            ahead.Z = Math.Max(ahead.Z, 0.55f);
            var aim = Vector3.Lerp(_aim, Vector3.Normalize(ahead), Maths.Follow(dt, AimSeconds));
            float moved = Vector3.Distance(aim, _aim) / dt;
            _aim = Vector3.Normalize(aim);
            _open += (Math.Clamp(body.Spread, 0, 1) - _open) * Maths.Follow(dt, OpenSeconds);
            if (!body.Holding && body.Turned != 0) _turn += (Math.Clamp(body.Turned / dt, -FastestTurn, FastestTurn) - _turn) * Maths.Follow(dt, 0.1f);
            else _turn += ((_turn < 0 ? -RestTurn : RestTurn) - _turn) * Maths.Follow(dt, TurnFall);
            _roll = MathF.IEEERemainder(_roll + _turn * dt, 2 * MathF.PI);
            float energy = Math.Min(1, Math.Max(body.Speed, moved));
            Energy += (energy - Energy) * Maths.Follow(dt, energy > Energy ? 0.08f : 1);
        }

        /// <summary>Where a beam goes once it has passed the person, measured from the eye.</summary>
        /// <param name="along">From 0 to 1 across the fan. 0.5 is the middle, which points upwards when nothing has turned it.</param>
        public Vector3 End(float along)
        {
            float angle = MathF.PI / 2 + _roll + (along - 0.5f) * Spread;
            return new Vector3(MathF.Cos(angle) * Radius, MathF.Sin(angle) * Radius, -PastPerson);
        }
    }
}
