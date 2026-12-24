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
        private const int Copies = 5;
        private const float CopySpacing = 0.45f, CopyDelay = 0.09f, GlowHalfWidth = 0.075f;

        private readonly Material _material;
        private readonly System.Numerics.Vector3[] _line = new System.Numerics.Vector3[Spirograph.LinePoints];
        private readonly GraphicsBuffer _points = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Spirograph.LinePoints, 12);
        private readonly MaterialPropertyBlock[] _blocks = new MaterialPropertyBlock[Copies];

        public SpirographRenderer(Material material)
        {
            _material = material;
            for (int i = 0; i < Copies; i++) _blocks[i] = new MaterialPropertyBlock();
        }

        public void Dispose() => _points.Dispose();

        public void Draw(in SpirographState s, Room room, in MusicState music, float fade)
        {
            Spirograph.FillLine(s, _line);
            _points.SetData(_line);

            float pulse = music.Pulse * (0.4f + 0.6f * music.Intensity);
            // Livelier movement and fuller music both send the copies further back.
            float reach = 0.35f + 0.65f * Mathf.Max(music.Intensity, s.Energy);
            for (int i = 0; i < Copies; i++)
            {
                float strength = Mathf.Pow(0.55f, i) * (i == 0 ? 1 : reach) * fade;
                float beyond = 1.05f + CopySpacing * i * reach;
                var place = new FigurePlacement(s, room, beyond, 1 + 0.10f * pulse, s.Angle - s.Spin * CopyDelay * i);
                float hue = Mathf.Repeat(s.Hue + 0.035f * i, 1);
                var color = Color.HSVToRGB(hue, 0.88f, 1) * (s.Brightness * strength * (1 + 0.7f * pulse));

                var block = _blocks[i];
                LaserLine.SetPlace(block, place.Centre.ToUnity(), place.Right.ToUnity(), place.Up.ToUnity(), place.Forward.ToUnity(),
                    new Vector4(place.Radius, place.Depth, place.Distance, GlowHalfWidth * beyond));
                LaserLine.SetLight(block, color, music, 0.3f + 0.7f * music.Intensity, Mathf.Max(2, Mathf.Round(s.Loops)));
                LaserLine.Draw(_material, block, _points, Spirograph.LinePoints);
            }
        }
    }
}
