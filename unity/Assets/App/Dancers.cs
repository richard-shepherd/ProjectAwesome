using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// Backing dancers: figures of light on every wall that do what the person did, a beat or more later. They are the
    /// avatar's own lines, kept for a while and drawn again, so they cost very little.
    /// </summary>
    internal sealed class Dancers : IDisposable
    {
        private const int Kept = 130;
        private const float Gap = 1 / 62f, GlowHalfWidth = 0.05f;

        private sealed class Moment
        {
            public readonly GraphicsBuffer Points = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AvatarLines.MaxPoints, 12);
            public readonly GraphicsBuffer Light = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AvatarLines.MaxPoints, 8);
            public int Count;
            public float Time = float.NegativeInfinity;
        }

        private readonly struct Dancer
        {
            /// <summary>Degrees round the room from the front wall, then how far away and how far to the side, in metres.</summary>
            public readonly float Wall, Away, Aside, Beats, Bright;
            public Dancer(float wall, float away, float aside, float beats, float bright) { Wall = wall; Away = away; Aside = aside; Beats = beats; Bright = bright; }
        }

        // In pairs, so that the movement seems to travel outwards from the person and round the room.
        private static readonly Dancer[] All =
        {
            new Dancer(0, 4.4f, -1.9f, 1, 0.62f), new Dancer(0, 4.4f, 1.9f, 1, 0.62f),
            new Dancer(0, 6.6f, -4.3f, 2, 0.45f), new Dancer(0, 6.6f, 4.3f, 2, 0.45f),
            new Dancer(-90, 3.2f, 0, 3, 0.7f), new Dancer(90, 3.2f, 0, 3, 0.7f), new Dancer(180, 3.2f, 0, 4, 0.7f)
        };

        private readonly Material _material;
        private readonly Moment[] _moments = new Moment[Kept];
        private readonly MaterialPropertyBlock[] _blocks = new MaterialPropertyBlock[All.Length];
        private int _newest;
        private float _time;

        public Dancers(Material openLines)
        {
            _material = openLines;
            for (int i = 0; i < Kept; i++) _moments[i] = new Moment();
            for (int i = 0; i < _blocks.Length; i++) _blocks[i] = new MaterialPropertyBlock();
        }

        public void Dispose()
        {
            foreach (var m in _moments) { m.Points.Dispose(); m.Light.Dispose(); }
        }

        /// <summary>Remembers how the avatar looks now.</summary>
        /// <param name="lines">Its lines, or null when there is nothing to see.</param>
        public void Remember(AvatarLines lines, float dt)
        {
            _time += dt;
            if (_time - _moments[_newest].Time < Gap) return;
            _newest = (_newest + 1) % Kept;
            var m = _moments[_newest];
            m.Time = _time;
            m.Count = lines?.Count ?? 0;
            if (m.Count == 0) return;
            m.Points.SetData(lines.Points, 0, 0, m.Count);
            m.Light.SetData(lines.Light, 0, 0, m.Count);
        }

        public void Draw(in MusicState music, Color main, Color accent, float level)
        {
            for (int i = 0; i < All.Length; i++)
            {
                var d = All[i];
                var then = At(_time - d.Beats * (music.BeatSeconds > 0 ? music.BeatSeconds : 0.5f));
                if (then == null || then.Count == 0) continue;
                var turn = Quaternion.Euler(0, d.Wall, 0);
                Vector3 right = turn * Vector3.right, ahead = turn * Vector3.forward;
                // They come in one pair after another.
                float light = d.Bright * Mathf.Clamp01(level * (1 + All.Length * 0.3f) - i / 2 * 0.6f);
                if (light <= 0) continue;
                var block = _blocks[i];
                LaserLine.SetPlace(block, ahead * d.Away + right * d.Aside, right, Vector3.up, ahead, new Vector4(1, 1, d.Away, GlowHalfWidth * d.Away / 2));
                LaserLine.SetLight(block, main * light, music, 0.4f, 24);
                LaserLine.SetAccent(block, accent * light);
                LaserLine.Draw(_material, block, then.Points, then.Count, then.Light);
            }
        }

        /// <summary>The nearest moment before this time, or null if it has been forgotten.</summary>
        private Moment At(float time)
        {
            for (int k = 0; k < Kept; k++)
            {
                var m = _moments[(_newest - k + Kept) % Kept];
                if (m.Time <= time) return float.IsNegativeInfinity(m.Time) ? null : m;
            }
            return _moments[(_newest + 1) % Kept];
        }
    }
}
