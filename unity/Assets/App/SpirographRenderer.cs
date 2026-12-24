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

        private static readonly int ColorId = Shader.PropertyToID("_Color"), BeatId = Shader.PropertyToID("_Beat"),
            RunnersId = Shader.PropertyToID("_Runners"), LoopsId = Shader.PropertyToID("_Loops"),
            LineId = Shader.PropertyToID("_Line"), CountId = Shader.PropertyToID("_Count"),
            CentreId = Shader.PropertyToID("_Centre"), RightId = Shader.PropertyToID("_Right"),
            UpId = Shader.PropertyToID("_Up"), ForwardId = Shader.PropertyToID("_Forward"), ShapeId = Shader.PropertyToID("_Shape");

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
            float beat = (float)(music.Beat - 4 * Math.Floor(music.Beat / 4));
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
                block.SetBuffer(LineId, _points);
                block.SetInteger(CountId, Spirograph.LinePoints);
                block.SetVector(CentreId, place.Centre.ToUnity());
                block.SetVector(RightId, place.Right.ToUnity());
                block.SetVector(UpId, place.Up.ToUnity());
                block.SetVector(ForwardId, place.Forward.ToUnity());
                block.SetVector(ShapeId, new Vector4(place.Radius, place.Depth, place.Distance, GlowHalfWidth * beyond));
                block.SetVector(ColorId, color);
                block.SetFloat(BeatId, beat);
                block.SetFloat(RunnersId, 0.3f + 0.7f * music.Intensity);
                block.SetFloat(LoopsId, Mathf.Max(2, Mathf.Round(s.Loops)));
                var p = new RenderParams(_material)
                {
                    layer = RoomView.WorldLayer, matProps = block,
                    // Never culled: the shader decides where everything goes.
                    worldBounds = new Bounds(Vector3.zero, Vector3.one * 1000)
                };
                Graphics.RenderPrimitives(p, MeshTopology.Triangles, Spirograph.LinePoints * 6);
            }
        }
    }
}
