using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>Hands petals to the Petal shader.</summary>
    internal sealed class PetalDrawing : IDisposable
    {
        private const int Stride = 72, VerticesEach = 12;
        private static readonly int PetalsId = Shader.PropertyToID("_Petals"), CentreId = Shader.PropertyToID("_Centre"),
            ColorId = Shader.PropertyToID("_Color"), AccentId = Shader.PropertyToID("_Accent"),
            FlowId = Shader.PropertyToID("_Flow");

        private readonly Material _material = new Material(Resources.Load<Shader>("Petal"));
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly PetalOrder _order = new PetalOrder();
        private readonly Petal[] _ordered;
        private readonly GraphicsBuffer _buffer;

        public PetalDrawing(int count)
        {
            _ordered = new Petal[count];
            _buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count, Stride);
        }

        public void Dispose() => _buffer.Dispose();

        public void Draw(Petal[] first, Petal[] second, Vector3 centre, Color main, Color accent, float flow)
        {
            _order.Fill(first, second, _ordered);
            _buffer.SetData(_ordered);
            _block.SetBuffer(PetalsId, _buffer);
            _block.SetVector(CentreId, centre);
            _block.SetVector(ColorId, main);
            _block.SetVector(AccentId, accent);
            _block.SetFloat(FlowId, flow);
            var p = new RenderParams(_material)
            {
                layer = RoomView.WorldLayer, matProps = _block,
                // Never culled: the shader decides where everything goes.
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 1000)
            };
            Graphics.RenderPrimitives(p, MeshTopology.Triangles, _ordered.Length * VerticesEach);
        }
    }
}
