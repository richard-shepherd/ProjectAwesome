using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>The light over the beach at one time of day.</summary>
    public struct Daylight
    {
        /// <summary>Towards the sun. It rises to the left of straight ahead and sets to the right.</summary>
        public Vector3 Sun;
        public Vector3 SunColour, Zenith, Horizon;
        /// <summary>Deep water, and shallow water with the light through it.</summary>
        public Vector3 Deep, Shallow;
        public Vector3 Sand, Foam;
        /// <summary>From 0 by day to 1 when the stars are out and the water glows where it is stirred.</summary>
        public float Night;

        private const float Sunrise = 6, Sunset = 19;

        private static Vector3 C(float r, float g, float b) => new Vector3(r, g, b);

        // Bright at noon, but never so bright that the person does not stand out: this fills every wall.
        private static readonly (float hour, Daylight light)[] Hours =
        {
            (4.5f, new Daylight { SunColour = C(0.5f, 0.25f, 0.3f), Zenith = C(0.012f, 0.02f, 0.06f), Horizon = C(0.09f, 0.07f, 0.13f), Deep = C(0.006f, 0.018f, 0.04f), Shallow = C(0.03f, 0.09f, 0.13f), Sand = C(0.07f, 0.06f, 0.075f), Foam = C(0.22f, 0.26f, 0.34f), Night = 0.75f }),
            (6, new Daylight { SunColour = C(1.3f, 0.6f, 0.32f), Zenith = C(0.05f, 0.09f, 0.2f), Horizon = C(0.5f, 0.25f, 0.2f), Deep = C(0.012f, 0.05f, 0.09f), Shallow = C(0.07f, 0.2f, 0.24f), Sand = C(0.26f, 0.18f, 0.14f), Foam = C(0.55f, 0.46f, 0.45f), Night = 0.1f }),
            (8, new Daylight { SunColour = C(1.2f, 0.9f, 0.6f), Zenith = C(0.05f, 0.21f, 0.46f), Horizon = C(0.5f, 0.52f, 0.52f), Deep = C(0.008f, 0.1f, 0.19f), Shallow = C(0.05f, 0.42f, 0.45f), Sand = C(0.58f, 0.45f, 0.29f), Foam = C(0.85f, 0.88f, 0.88f) }),
            (12, new Daylight { SunColour = C(1.1f, 1, 0.8f), Zenith = C(0.03f, 0.24f, 0.62f), Horizon = C(0.34f, 0.62f, 0.76f), Deep = C(0.004f, 0.13f, 0.26f), Shallow = C(0.03f, 0.55f, 0.56f), Sand = C(0.7f, 0.56f, 0.36f), Foam = C(1, 1.08f, 1.08f) }),
            (16.5f, new Daylight { SunColour = C(1.25f, 0.85f, 0.45f), Zenith = C(0.04f, 0.17f, 0.42f), Horizon = C(0.58f, 0.48f, 0.38f), Deep = C(0.008f, 0.09f, 0.18f), Shallow = C(0.06f, 0.4f, 0.41f), Sand = C(0.58f, 0.41f, 0.22f), Foam = C(0.88f, 0.82f, 0.72f) }),
            (18.6f, new Daylight { SunColour = C(1.5f, 0.55f, 0.16f), Zenith = C(0.07f, 0.06f, 0.2f), Horizon = C(0.68f, 0.24f, 0.12f), Deep = C(0.025f, 0.035f, 0.09f), Shallow = C(0.18f, 0.2f, 0.24f), Sand = C(0.32f, 0.17f, 0.11f), Foam = C(0.7f, 0.42f, 0.34f), Night = 0.05f }),
            (19.6f, new Daylight { SunColour = C(0.8f, 0.2f, 0.18f), Zenith = C(0.03f, 0.03f, 0.12f), Horizon = C(0.32f, 0.1f, 0.17f), Deep = C(0.012f, 0.02f, 0.06f), Shallow = C(0.06f, 0.11f, 0.19f), Sand = C(0.13f, 0.08f, 0.1f), Foam = C(0.32f, 0.3f, 0.42f), Night = 0.5f }),
            (21, new Daylight { SunColour = C(0.1f, 0.05f, 0.08f), Zenith = C(0.006f, 0.01f, 0.035f), Horizon = C(0.03f, 0.045f, 0.09f), Deep = C(0.003f, 0.012f, 0.03f), Shallow = C(0.01f, 0.08f, 0.13f), Sand = C(0.045f, 0.045f, 0.065f), Foam = C(0.1f, 0.42f, 0.5f), Night = 1 })
        };

        /// <param name="hour">From 0 to 24, or 0 where a track has no sea, which gives a clear morning.</param>
        public static Daylight At(float hour)
        {
            if (hour <= 0) hour = 9.5f;
            int i = 0;
            while (i + 2 < Hours.Length && hour >= Hours[i + 1].hour) i++;
            var (from, a) = Hours[i];
            var (to, b) = Hours[i + 1];
            float t = Maths.Smooth((hour - from) / (to - from));
            float day = (hour - Sunrise) / (Sunset - Sunrise);
            float across = Maths.Lerp(-30, 20, day) * MathF.PI / 180, up = 34 * MathF.Sin(MathF.PI * Math.Clamp(day, -0.2f, 1.2f)) * MathF.PI / 180;
            return new Daylight
            {
                Sun = new Vector3(MathF.Sin(across) * MathF.Cos(up), MathF.Sin(up), MathF.Cos(across) * MathF.Cos(up)),
                SunColour = Vector3.Lerp(a.SunColour, b.SunColour, t), Zenith = Vector3.Lerp(a.Zenith, b.Zenith, t), Horizon = Vector3.Lerp(a.Horizon, b.Horizon, t),
                Deep = Vector3.Lerp(a.Deep, b.Deep, t), Shallow = Vector3.Lerp(a.Shallow, b.Shallow, t), Sand = Vector3.Lerp(a.Sand, b.Sand, t),
                Foam = Vector3.Lerp(a.Foam, b.Foam, t), Night = Maths.Lerp(a.Night, b.Night, t)
            };
        }
    }
}
