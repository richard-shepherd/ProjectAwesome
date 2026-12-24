using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>Draws the avatar's body of sand or water, and what falls from it.</summary>
    internal sealed class MatterDrawing : IDisposable
    {
        private const int Falling = 5200;
        private const float Margin = 0.3f, Crown = 0.115f, Curve = 5; // metres round the body, from the middle of the head to its top, and how fast that falls away

        private readonly Material _body = new Material(Resources.Load<Shader>("Matter")), _shed = new Material(Resources.Load<Shader>("Shed"));
        private readonly MaterialPropertyBlock _bodyBlock = new MaterialPropertyBlock(), _shedBlock = new MaterialPropertyBlock();
        private readonly GraphicsBuffer _joints = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AvatarShape.JointCount, 16);
        private readonly GraphicsBuffer _history = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AvatarMatter.Samples * AvatarShape.JointCount, 16);
        private const int HairNodes = 7, HairStep = 2; // of those in AvatarHair
        private readonly Vector4[] _hair = new Vector4[AvatarHair.Strands * HairNodes];
        private readonly GraphicsBuffer _hairBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AvatarHair.Strands * HairNodes, 16);
        private readonly Vector4[] _places = new Vector4[AvatarShape.JointCount];

        public void Dispose()
        {
            _joints.Dispose();
            _hairBuffer.Dispose();
            _history.Dispose();
        }

        /// <param name="under">How far the person is under water, 0 to 1.</param>
        /// <param name="bloom">How brightly a breaking wave lights it, 0 to 1.</param>
        public void Draw(AvatarMatter matter, AvatarShape shape, AvatarHair hair, in MusicState music, float pulse, float bloom, float under, float time)
        {
            var light = Daylight.At(music.Hour);
            if (matter.Visible && shape.Visible)
            {
                Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
                for (int i = 0; i < _places.Length; i++)
                {
                    var p = new Vector2(shape.Places[i].X, shape.Places[i].Y);
                    _places[i] = new Vector4(p.x, p.y, shape.Strengths[i], shape.Energies[i]);
                    low = Vector2.Min(low, p);
                    high = Vector2.Max(high, p);
                }
                _joints.SetData(_places);
                SeaEffects.Light(_bodyBlock, light, time);
                Hair(hair, shape.Places[(int)ProjectAwesome.Core.Joint.Head], ref low, ref high);
                _bodyBlock.SetBuffer("_Joints", _joints);
                _bodyBlock.SetVector("_Box", new Vector4(low.x - Margin, low.y - Margin, high.x + Margin, high.y + Margin));
                _bodyBlock.SetFloat("_Away", AvatarPetals.EyeDistance);
                _bodyBlock.SetFloat("_Sand", matter.Sand);
                _bodyBlock.SetFloat("_Water", matter.Water);
                _bodyBlock.SetFloat("_Pulse", pulse);
                _bodyBlock.SetFloat("_Bloom", bloom);
                ListDrawing<Glow>.Draw(_body, _bodyBlock, 6);
            }
            if (!matter.Falling) return;
            _history.SetData(matter.History);
            SeaEffects.Light(_shedBlock, light, time);
            _shedBlock.SetBuffer("_History", _history);
            _shedBlock.SetInteger("_Newest", matter.Newest);
            _shedBlock.SetInteger("_Samples", AvatarMatter.Samples);
            _shedBlock.SetInteger("_Joints", AvatarShape.JointCount);
            _shedBlock.SetFloat("_Since", matter.SinceNewest);
            _shedBlock.SetFloat("_Step", AvatarMatter.Step);
            _shedBlock.SetFloat("_Away", AvatarPetals.EyeDistance);
            _shedBlock.SetFloat("_Sandy", matter.Sandy);
            _shedBlock.SetFloat("_Under", under);
            ListDrawing<Glow>.Draw(_shed, _shedBlock, Falling * 6);
        }

        /// <summary>Every other strand, as a lock that narrows to its end.</summary>
        private void Hair(AvatarHair hair, System.Numerics.Vector2 head, ref Vector2 low, ref Vector2 high)
        {
            Vector2 from = Vector2.positiveInfinity, to = Vector2.negativeInfinity;
            int count = 0;
            for (int k = 0; k < AvatarHair.Strands; k += 2)
                for (int i = 0; i < HairNodes; i++)
                {
                    var place = hair.Place(k, i * HairStep);
                    // It springs up from the parting, which would look like ears on a solid body, so it lies close to the head.
                    float aside = Mathf.Min(Mathf.Abs(place.X - head.X), 0.14f), crown = head.Y + Crown - Curve * aside * aside;
                    var p = new Vector2(place.X, place.Y > crown ? crown + 0.15f * (place.Y - crown) : place.Y);
                    from = Vector2.Min(from, p);
                    to = Vector2.Max(to, p);
                    _hair[count++] = new Vector4(p.x, p.y, Mathf.Lerp(0.014f, 0.004f, i / (HairNodes - 1f)), 1);
                }
            _hairBuffer.SetData(_hair, 0, 0, count);
            _bodyBlock.SetBuffer("_Hair", _hairBuffer);
            _bodyBlock.SetInteger("_HairNodes", HairNodes);
            _bodyBlock.SetInteger("_HairPoints", count);
            _bodyBlock.SetVector("_HairBox", new Vector4(from.x - 0.08f, from.y - 0.08f, to.x + 0.08f, to.y + 0.08f));
            low = Vector2.Min(low, from);
            high = Vector2.Max(high, to);
        }
    }
}
