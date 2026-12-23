using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>Draws one figure, with fainter copies receding behind the wall.</summary>
    public sealed class SpirographRenderer
    {
        private const int Copies = 5;
        private const float CopySpacing = 0.45f, CopyDelay = 0.09f, GlowHalfWidth = 0.075f;

        private static readonly int ColorId = Shader.PropertyToID("_Color"), BeatId = Shader.PropertyToID("_Beat"),
            RunnersId = Shader.PropertyToID("_Runners"), LoopsId = Shader.PropertyToID("_Loops");
        private static Vector2[] _uv;
        private static int[] _triangles;

        private readonly Material _material;
        private readonly RibbonBuilder _ribbon = new RibbonBuilder();
        private readonly Mesh[] _meshes = new Mesh[Copies];
        private readonly MaterialPropertyBlock[] _blocks = new MaterialPropertyBlock[Copies];
        private readonly Vector3[] _vertices = new Vector3[RibbonBuilder.VertexCount];

        public SpirographRenderer(Material material)
        {
            _material = material;
            if (_uv == null) MakeShared();
            for (int i = 0; i < Copies; i++)
            {
                var mesh = new Mesh { name = "Spirograph" };
                mesh.MarkDynamic();
                mesh.vertices = _vertices;
                mesh.uv = _uv;
                mesh.triangles = _triangles;
                // Never culled: the positions change every frame.
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
                _meshes[i] = mesh;
                _blocks[i] = new MaterialPropertyBlock();
            }
        }

        public void Draw(SpirographState s, Room room, in MusicState music, float fade)
        {
            float pulse = music.Pulse * (0.4f + 0.6f * music.Intensity);
            float beat = (float)(music.Beat - 4 * System.Math.Floor(music.Beat / 4));
            // Livelier movement and fuller music both send the copies further back.
            float reach = 0.35f + 0.65f * Mathf.Max(music.Intensity, s.Energy);
            for (int i = 0; i < Copies; i++)
            {
                float strength = Mathf.Pow(0.55f, i) * (i == 0 ? 1 : reach) * fade;
                var copy = s;
                copy.Angle -= s.Spin * CopyDelay * i;
                float beyond = 1.05f + CopySpacing * i * reach;
                _ribbon.Build(copy, room, beyond, 1 + 0.10f * pulse, GlowHalfWidth * beyond);
                for (int v = 0; v < _vertices.Length; v++) _vertices[v] = _ribbon.Positions[v].ToUnity();
                _meshes[i].SetVertices(_vertices, 0, _vertices.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);

                float hue = Mathf.Repeat(s.Hue + 0.035f * i, 1);
                var color = Color.HSVToRGB(hue, 0.88f, 1) * (s.Brightness * strength * (1 + 0.7f * pulse));
                var block = _blocks[i];
                block.SetVector(ColorId, color);
                block.SetFloat(BeatId, beat);
                block.SetFloat(RunnersId, 0.3f + 0.7f * music.Intensity);
                block.SetFloat(LoopsId, Mathf.Max(2, Mathf.Round(s.Loops)));
                var p = new RenderParams(_material) { layer = RoomView.WorldLayer, matProps = block };
                Graphics.RenderMesh(p, _meshes[i], 0, Matrix4x4.identity);
            }
        }

        private static void MakeShared()
        {
            _uv = new Vector2[RibbonBuilder.VertexCount];
            _triangles = new int[RibbonBuilder.Segments * 6];
            for (int i = 0; i <= RibbonBuilder.Segments; i++)
            {
                float along = i / (float)RibbonBuilder.Segments;
                _uv[2 * i] = new Vector2(-1, along);
                _uv[2 * i + 1] = new Vector2(1, along);
            }
            for (int i = 0; i < RibbonBuilder.Segments; i++)
            {
                int v = 2 * i, t = 6 * i;
                _triangles[t] = v; _triangles[t + 1] = v + 2; _triangles[t + 2] = v + 1;
                _triangles[t + 3] = v + 1; _triangles[t + 4] = v + 2; _triangles[t + 5] = v + 3;
            }
        }
    }
}
