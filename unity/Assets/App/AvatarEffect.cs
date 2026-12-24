using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// The person as a figure woven from strands of light, standing just beyond the front wall and facing them like a
    /// mirror image. Where they move it flares, and trails echoes and ribbons behind it. It has colours of its own, and
    /// is dimmer than the figure they are shaping, which is in front.
    /// </summary>
    public sealed class AvatarEffect : IDisposable
    {
        // To be tuned by eye.
        private const int Copies = 6, Runners = 24;
        private const float Distance = 2.6f, CopySpacing = 0.22f; // metres from the eye
        private const float GlowHalfWidth = 0.046f, BrightnessBesideFigure = 0.68f;
        private const float InnerGlowHalfWidth = 0.2f, InnerGlow = 0.16f;

        private sealed class Copy
        {
            public readonly GraphicsBuffer Points = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AvatarLines.MaxPoints, 12);
            public readonly GraphicsBuffer Light = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AvatarLines.MaxPoints, 8);
            public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
            public void Dispose() { Points.Dispose(); Light.Dispose(); }
        }

        private readonly Material _material = LaserLine.NewMaterial(open: true);
        private readonly AvatarBody _body;
        private readonly AvatarStreamers _streamers = new AvatarStreamers();
        private readonly AvatarHair _hair = new AvatarHair();
        private readonly AvatarLines _lines = new AvatarLines();
        private readonly Copy[] _copies = new Copy[Copies];
        private readonly Copy _glow = new Copy();
        private AvatarMood _mood;

        public AvatarEffect(BodyPose pose)
        {
            _body = new AvatarBody(pose, Copies);
            for (int i = 0; i < Copies; i++) _copies[i] = new Copy();
        }

        public bool Wanted { get => _body.Wanted; set => _body.Wanted = value; }

        public void Dispose()
        {
            foreach (var c in _copies) c.Dispose();
            _glow.Dispose();
        }

        public void Tick(in MusicState music, float dt)
        {
            _body.Update(dt);
            _mood.Update(music, _body.Energy, dt);
            _streamers.Update(_body[0], dt);
            _hair.Update(_body[0], _mood.Flow, dt);

            float brightness = BrightnessBesideFigure * (0.6f + 0.4f * music.Intensity) * (1 + 0.3f * _mood.Pulse);
            float runners = 0.25f + 0.35f * music.Intensity;
            Color main = Even(music.AvatarHue) * brightness, accent = Even(music.AvatarAccentHue) * brightness;
            for (int i = Copies - 1; i > 0; i--)
            {
                if (!_body[i].Visible) continue;
                _lines.FillEcho(_body[i], _mood);
                float strength = Mathf.Pow(0.75f, i);
                Draw(_copies[i], Distance + CopySpacing * i, GlowHalfWidth, main * strength, accent * strength, music, runners, Runners / 4);
            }
            if (!_body[0].Visible) return;
            _lines.FillGlow(_body[0], _mood);
            Draw(_glow, Distance, InnerGlowHalfWidth, main * InnerGlow, accent * InnerGlow, music, 0, 1);
            _lines.FillBody(_body[0], _hair, _streamers, _mood);
            Draw(_copies[0], Distance, GlowHalfWidth, main, accent, music, runners, Runners);
        }

        /// <summary>Draws the lines as they are now.</summary>
        /// <param name="glow">Half the width of the glow in metres, as it would appear at the wall.</param>
        private void Draw(Copy copy, float distance, float glow, Color main, Color accent, in MusicState music, float runners, int runnerCount)
        {
            copy.Points.SetData(_lines.Points, 0, 0, _lines.Count);
            copy.Light.SetData(_lines.Light, 0, 0, _lines.Count);
            LaserLine.SetPlace(copy.Block, new Vector3(0, 0, distance), Vector3.right, Vector3.up, Vector3.forward,
                new Vector4(1, 1, distance, glow * distance / 2));
            LaserLine.SetLight(copy.Block, main, music, runners, runnerCount);
            LaserLine.SetAccent(copy.Block, accent);
            LaserLine.Draw(_material, copy.Block, copy.Points, _lines.Count, copy.Light);
        }

        /// <summary>A pure colour, evened out so that gold does not outshine violet. Otherwise some sections would be far brighter than others.</summary>
        private static Color Even(float hue)
        {
            var c = Color.HSVToRGB(hue, 0.85f, 1);
            return c * Mathf.Pow(0.5f / (0.3f * c.r + 0.59f * c.g + 0.11f * c.b), 0.4f);
        }
    }
}
