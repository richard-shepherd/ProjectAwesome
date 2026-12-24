using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// Puts petals in drawing order, furthest first, so that nearer ones cover them. Sorting into shelves by distance
    /// is close enough, and those on one shelf keep the same order every frame, so they do not flicker.
    /// </summary>
    public sealed class PetalOrder
    {
        private const int Shelves = 768;
        private const float Nearest = 1.4f, Furthest = 4.4f, EyeHeight = 1.6f; // from the person's eyes
        private readonly int[] _shelves = new int[Shelves + 1];

        /// <summary>Copies both sets into one. Together they must fit.</summary>
        public void Fill(Petal[] first, Petal[] second, Petal[] ordered)
        {
            Array.Clear(_shelves, 0, _shelves.Length);
            foreach (ref readonly var p in first.AsSpan()) _shelves[Shelf(p.Place) + 1]++;
            foreach (ref readonly var p in second.AsSpan()) _shelves[Shelf(p.Place) + 1]++;
            for (int i = 0; i < Shelves; i++) _shelves[i + 1] += _shelves[i];
            foreach (ref readonly var p in first.AsSpan()) ordered[_shelves[Shelf(p.Place)]++] = p;
            foreach (ref readonly var p in second.AsSpan()) ordered[_shelves[Shelf(p.Place)]++] = p;
        }

        private static int Shelf(Vector3 place)
        {
            float distance = Vector3.Distance(place, new Vector3(0, EyeHeight, -AvatarPetals.EyeDistance));
            return Math.Clamp((int)((Furthest - distance) / (Furthest - Nearest) * Shelves), 0, Shelves - 1);
        }
    }
}
