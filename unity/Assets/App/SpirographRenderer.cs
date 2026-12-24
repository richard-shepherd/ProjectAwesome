using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// Draws one figure, with fainter copies receding behind the wall. The points of the line are worked out once
    /// a frame, and the graphics card does the rest.
    /// </summary>
    public sealed class SpirographRenderer : IDisposable
    {
        private const float GlowHalfWidth = 0.075f;

        private readonly Material _material;
        private readonly GraphicsBuffer _points = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Spirograph.LinePoints, 12);
        private readonly MaterialPropertyBlock[] _blocks = new MaterialPropertyBlock[FigureLine.Copies];

        public SpirographRenderer(Material material)
        {
            _material = material;
            for (int i = 0; i < _blocks.Length; i++) _blocks[i] = new MaterialPropertyBlock();
        }

        /// <summary>The figure as it was last drawn.</summary>
        public FigureLine Line { get; } = new FigureLine();

        public void Dispose() => _points.Dispose();

        /// <param name="light">How strongly each point shows, as the figure breaks up into petals.</param>
        /// <param name="draw">False when none of it shows. Its line is still kept up to date.</param>
        public void Draw(in SpirographState s, Room room, in MusicState music, float fade, GraphicsBuffer light, bool draw)
        {
            Line.Set(s, room, music);
            if (!draw) return;
            _points.SetData(Line.Points);
            for (int i = 0; i < _blocks.Length; i++)
            {
                float strength = Mathf.Pow(0.55f, i) * (i == 0 ? 1 : Line.Reach) * fade;
                var place = Line.Copy(i);
                float hue = Mathf.Repeat(s.Hue + 0.035f * i, 1);
                var color = Color.HSVToRGB(hue, 0.88f, 1) * (s.Brightness * strength * (1 + 0.7f * Line.Pulse));

                var block = _blocks[i];
                LaserLine.SetPlace(block, place.Centre.ToUnity(), place.Right.ToUnity(), place.Up.ToUnity(), place.Forward.ToUnity(),
                    new Vector4(place.Radius, place.Depth, place.Distance, GlowHalfWidth * Line.Beyond(i)));
                LaserLine.SetLight(block, color, music, 0.3f + 0.7f * music.Intensity, Mathf.Max(2, Mathf.Round(s.Loops)));
                LaserLine.Draw(_material, block, _points, Spirograph.LinePoints, light);
            }
        }
    }
}
