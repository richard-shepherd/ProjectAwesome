using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// The person as a few laser lines, standing just beyond the front wall and facing them like a mirror image, with
    /// fainter copies trailing behind. It is dimmer and calmer than the figure they are shaping, which is in front.
    /// </summary>
    public sealed class AvatarEffect : IDisposable
    {
        // To be tuned by eye.
        private const int Copies = 4, Runners = 6;
        private const float Distance = 2.6f, CopySpacing = 0.4f; // metres from the eye
        private const float GlowHalfWidth = 0.06f, BrightnessBesideFigure = 0.55f;

        private sealed class Copy
        {
            public readonly GraphicsBuffer Points = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AvatarLines.PointCount, 12);
            public readonly GraphicsBuffer Strengths = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AvatarLines.PointCount, 4);
            public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        }

        private readonly Material _material = LaserLine.NewMaterial(open: true);
        private readonly AvatarBody _body;
        private readonly AvatarLines _lines = new AvatarLines();
        private readonly Copy[] _copies = new Copy[Copies];

        public AvatarEffect(BodyPose pose)
        {
            _body = new AvatarBody(pose, Copies);
            for (int i = 0; i < Copies; i++) _copies[i] = new Copy();
        }

        public bool Wanted { get => _body.Wanted; set => _body.Wanted = value; }

        public void Dispose()
        {
            foreach (var c in _copies) { c.Points.Dispose(); c.Strengths.Dispose(); }
        }

        public void Tick(in MusicState music, float dt)
        {
            _body.Update(dt);
            float pulse = music.Pulse * (0.4f + 0.6f * music.Intensity);
            float brightness = BrightnessBesideFigure * (0.45f + 0.45f * music.Intensity) * (1 + 0.35f * pulse);
            float reach = 0.35f + 0.65f * music.Intensity;
            for (int i = 0; i < Copies; i++)
            {
                if (!_body[i].Visible) continue;
                _lines.Fill(_body[i]);
                var copy = _copies[i];
                copy.Points.SetData(_lines.Points);
                copy.Strengths.SetData(_lines.Strengths);

                float distance = Distance + CopySpacing * i * reach;
                float strength = brightness * Mathf.Pow(0.5f, i);
                var color = Color.HSVToRGB(Mathf.Repeat(music.Hue + 0.035f * i, 1), 0.88f, 1) * strength;
                LaserLine.SetPlace(copy.Block, new Vector3(0, 0, distance), Vector3.right, Vector3.up, Vector3.forward,
                    new Vector4(1, 0, distance, GlowHalfWidth * distance / 2));
                LaserLine.SetLight(copy.Block, color, music, 0.2f + 0.3f * music.Intensity, Runners);
                LaserLine.Draw(_material, copy.Block, copy.Points, AvatarLines.PointCount, copy.Strengths);
            }
        }
    }
}
