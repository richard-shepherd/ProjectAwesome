using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// Lets the mouse work beside the hands. Whoever is active has control: the mouse while it is being used and for a
    /// moment after, and otherwise the hands. If neither is active, everything stays as it was left.
    /// </summary>
    public sealed class HandsOrMouse : IBodySource
    {
        private const float MouseKeepsSeconds = 1.5f, GlideSeconds = 0.4f;

        private readonly HandBody _hands;
        private readonly IBodySource _mouse;
        private readonly Func<bool> _mouseUsed;
        private float _sinceMouse = float.MaxValue, _glide;
        private BodyInput _last, _from;
        private bool _started;

        public HandsOrMouse(HandBody hands, IBodySource mouse, Func<bool> mouseUsed)
        {
            _hands = hands; _mouse = mouse; _mouseUsed = mouseUsed;
        }

        public bool ByHand { get; private set; }

        public BodyInput Read(float dt)
        {
            var hands = _hands.Read(dt);
            var mouse = _mouse.Read(dt);
            _sinceMouse = _mouseUsed() ? 0 : _sinceMouse + dt;

            bool byHand = _sinceMouse >= MouseKeepsSeconds && (_hands.Hands > 0 || ByHand);
            bool changed = byHand != ByHand && _started;
            if (changed) { _glide = 1; _from = _last; }
            ByHand = byHand;
            _started = true;

            var now = byHand ? hands : mouse;
            // Letting go of the hands for a moment stops the change from looking like a sweep.
            if (changed) now.Left = now.Right = default;
            // Glide across when control changes, instead of jumping.
            _glide = Math.Max(0, _glide - dt / GlideSeconds);
            if (_glide > 0)
            {
                float rest = Maths.Smooth(_glide);
                var between = Vector3.Lerp(now.Pointing, _from.Pointing, rest);
                if (between.LengthSquared() > 1e-4f) now.Pointing = Vector3.Normalize(between);
                now.Spread = Maths.Lerp(now.Spread, _from.Spread, rest);
            }
            return _last = now;
        }
    }
}
