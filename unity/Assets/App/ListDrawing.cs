using System;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>Hands a list of simple things to a shader that works out for itself how to draw each of them.</summary>
    internal sealed class ListDrawing<T> : IDisposable where T : struct
    {
        private readonly Material _material;
        private readonly GraphicsBuffer _buffer;
        private readonly int _verticesEach;

        /// <summary>For whatever else the shader needs.</summary>
        public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

        /// <param name="list">The name the shader has for the list.</param>
        /// <param name="stride">Bytes for each thing.</param>
        public ListDrawing(string shader, string list, int most, int stride, int verticesEach)
        {
            _material = new Material(Resources.Load<Shader>(shader));
            _buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, most, stride);
            _verticesEach = verticesEach;
            Block.SetBuffer(list, _buffer);
        }

        public void Dispose() => _buffer.Dispose();

        public void Draw(T[] things, int count)
        {
            if (count <= 0) return;
            _buffer.SetData(things, 0, 0, count);
            Draw(_material, Block, count * _verticesEach);
        }

        /// <summary>For a shader that finds its vertices elsewhere, and only looks things up in the list.</summary>
        public void Draw(T[] things, int count, int vertices)
        {
            if (count <= 0) return;
            _buffer.SetData(things, 0, 0, count);
            Draw(_material, Block, vertices);
        }

        public static void Draw(Material material, MaterialPropertyBlock block, int vertices)
        {
            var p = new RenderParams(material)
            {
                layer = RoomView.WorldLayer, matProps = block,
                // Never culled: the shader decides where everything goes.
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 1000)
            };
            Graphics.RenderPrimitives(p, MeshTopology.Triangles, vertices);
        }
    }
}
