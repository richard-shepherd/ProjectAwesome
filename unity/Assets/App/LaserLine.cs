using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>Hands the LaserLine shader what it needs, for anything drawn as glowing lines.</summary>
    internal static class LaserLine
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color"), BeatId = Shader.PropertyToID("_Beat"),
            RunnersId = Shader.PropertyToID("_Runners"), LoopsId = Shader.PropertyToID("_Loops"),
            LineId = Shader.PropertyToID("_Line"), LightId = Shader.PropertyToID("_Light"), AccentId = Shader.PropertyToID("_Accent"), CountId = Shader.PropertyToID("_Count"),
            CentreId = Shader.PropertyToID("_Centre"), RightId = Shader.PropertyToID("_Right"),
            UpId = Shader.PropertyToID("_Up"), ForwardId = Shader.PropertyToID("_Forward"), ShapeId = Shader.PropertyToID("_Shape");

        /// <param name="open">True for several lines that have ends, false for one closed loop.</param>
        public static Material NewMaterial(bool open)
        {
            var material = new Material(Resources.Load<Shader>("LaserLine"));
            if (open) material.EnableKeyword("OPEN_LINES");
            return material;
        }

        /// <param name="shape">Metres for each unit across and in depth, distance from the eye, and half the width of the glow.</param>
        public static void SetPlace(MaterialPropertyBlock block, Vector3 centre, Vector3 right, Vector3 up, Vector3 forward, Vector4 shape)
        {
            block.SetVector(CentreId, centre);
            block.SetVector(RightId, right);
            block.SetVector(UpId, up);
            block.SetVector(ForwardId, forward);
            block.SetVector(ShapeId, shape);
        }

        /// <param name="runners">Strength of the lights that run along the line.</param>
        /// <param name="runnerCount">How many of them, a whole number.</param>
        public static void SetLight(MaterialPropertyBlock block, Color color, in MusicState music, float runners, float runnerCount)
        {
            block.SetVector(ColorId, color);
            block.SetFloat(BeatId, (float)(music.Beat - 4 * Math.Floor(music.Beat / 4)));
            block.SetFloat(RunnersId, runners);
            block.SetFloat(LoopsId, runnerCount);
        }

        /// <summary>The second colour, for open lines only. How much of it shows is set at each point.</summary>
        public static void SetAccent(MaterialPropertyBlock block, Color color) => block.SetVector(AccentId, color);

        /// <param name="light">The strength and colour at each point. Needed for open lines only.</param>
        public static void Draw(Material material, MaterialPropertyBlock block, GraphicsBuffer points, int count, GraphicsBuffer light = null)
        {
            block.SetBuffer(LineId, points);
            if (light != null) block.SetBuffer(LightId, light);
            block.SetInteger(CountId, count);
            var p = new RenderParams(material)
            {
                layer = RoomView.WorldLayer, matProps = block,
                // Never culled: the shader decides where everything goes.
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 1000)
            };
            Graphics.RenderPrimitives(p, MeshTopology.Triangles, count * 6);
        }
    }
}
