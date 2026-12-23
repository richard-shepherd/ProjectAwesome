using System;

namespace ProjectAwesome.Core
{
    public static class Maths
    {
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;

        public static float Smooth(float t)
        {
            t = Math.Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }

        /// <summary>How far to move towards a target this frame, giving the same result at any frame rate.</summary>
        public static float Follow(float dt, float seconds) => 1 - (float)Math.Exp(-dt / seconds);

        /// <summary>The short way round the colour wheel.</summary>
        public static float LerpHue(float a, float b, float t)
        {
            float d = b - a;
            d -= (float)Math.Round(d);
            float h = a + d * t;
            return h - (float)Math.Floor(h);
        }
    }
}
