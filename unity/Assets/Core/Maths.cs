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
            return Wrap(a + d * t);
        }

        /// <summary>Red, green and blue, each from 0 to 1.</summary>
        public static System.Numerics.Vector3 Colour(float hue, float saturation, float value)
        {
            float Part(float shift) => value * (1 - saturation * Math.Clamp(2 - Math.Abs(Wrap(hue + shift) * 6 - 3), 0, 1));
            return new System.Numerics.Vector3(Part(0), Part(2 / 3f), Part(1 / 3f));
        }

        /// <summary>Brings a hue back to between 0 and 1.</summary>
        public static float Wrap(float hue) => hue - (float)Math.Floor(hue);
    }
}
