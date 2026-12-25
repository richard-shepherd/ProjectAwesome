using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// What fills the room in heavy music: lightning, walls that crack and shatter, flames, embers, and burning wings on
    /// the avatar. The plan of the track brings each of them in, and the person can switch each one by hand.
    /// </summary>
    public sealed class MetalEffects : IDisposable
    {
        private const int Embers = 1300, BoltPieces = 56 + 9 * 14, FireRows = 11, FeatherParts = 6;

        private readonly Room _room;
        private readonly Lightning _lightning;
        private readonly WallFire _fire;
        private readonly Cracks _cracks = new Cracks();
        private readonly Wings _wings = new Wings();
        private readonly Embers _embers = new Embers();
        private readonly Kindling _kindling;
        private readonly System.Random _random = new System.Random(23);
        private readonly Action<System.Numerics.Vector3, float> _hit;
        private readonly ListDrawing<Bolt> _drawBolts = new ListDrawing<Bolt>("Lightning", "_Bolts", Lightning.Most, 64, BoltPieces * 6);
        private readonly ListDrawing<CrackPiece> _drawCracks;
        private readonly ListDrawing<Shard> _drawShards;
        private readonly ListDrawing<float> _drawFire = new ListDrawing<float>("WallFire", "_Heights", WallFire.Columns, 4, FireRows * 6);
        private readonly ListDrawing<Feather> _drawWings = new ListDrawing<Feather>("Wing", "_Feathers", Wings.Count, 32, FeatherParts * 6);
        private readonly ListDrawing<Coal> _drawCoals = new ListDrawing<Coal>("Coal", "_Coals", Kindling.Count, 32, 6);
        private readonly GraphicsBuffer _corners;
        private readonly Material _emberMaterial = new Material(Resources.Load<Shader>("Ember"));
        private readonly MaterialPropertyBlock _emberBlock = new MaterialPropertyBlock();
        private float _time;
        private bool _shatterWanted;

        public MetalEffects(Room room)
        {
            _room = room;
            var map = new WallMap(room);
            _lightning = new Lightning(map);
            _fire = new WallFire(map);
            _kindling = new Kindling(room.Eye.Y);
            _hit = (direction, strength) => _cracks.Strike(direction, strength);
            _drawCracks = new ListDrawing<CrackPiece>("Crack", "_Pieces", _cracks.Pieces.Length, 32, 6);
            // Every corner is a vertex of its own, so the list of pieces is only looked up.
            _drawShards = new ListDrawing<Shard>("Shard", "_Shards", _cracks.Shards.Length, 48, 1);
            _corners = new GraphicsBuffer(GraphicsBuffer.Target.Structured, _cracks.Corners.Length, 16);
            _corners.SetData(_cracks.Corners);
            _drawShards.Block.SetBuffer("_Corners", _corners);
        }

        public void Dispose()
        {
            _drawBolts.Dispose();
            _drawCracks.Dispose();
            _drawShards.Dispose();
            _drawFire.Dispose();
            _drawWings.Dispose();
            _drawCoals.Dispose();
            _corners.Dispose();
        }

        /// <summary>How much of the avatar glows with sparks that have gathered on it, 0 to 1.</summary>
        public float Kindled => _kindling.Share;

        /// <summary>The walls break on the next beat.</summary>
        public void Shatter() => _shatterWanted = true;
        public void Clear() => _cracks.Heal();

        /// <summary>Does what the track says should happen at this exact moment. False if it is not one of these.</summary>
        public bool Reached(Moment m, WallHands hands, in MusicState music, float lively)
        {
            switch (m.what)
            {
                case "shatter": Break(lively); return true;
                case "flare": _fire.Flare(); return true;
                case "strike": for (int i = 0; i < Math.Max(1, m.count); i++) Strike(i, hands, music); return true;
                default: return false;
            }
        }

        private void Break(float lively)
        {
            _cracks.Shatter(lively);
            _fire.Flare();
        }

        /// <summary>Lightning in time with the song comes down where the hands are, or else somewhere ahead.</summary>
        private void Strike(int i, WallHands hands, in MusicState music)
        {
            var hand = i == 0 ? hands.Right : hands.Left;
            var place = i < 2 && hand.Known && hand.Reach > 0.35f ? hand.Place
                : new System.Numerics.Vector2((i % 2 == 0 ? 1 : -1) * (1.1f + 1.8f * (float)_random.NextDouble()), 0.2f + 1.1f * (float)_random.NextDouble());
            _lightning.Strike(place, 0.8f, music, _hit);
        }

        /// <param name="dt">In the time of the effects, which almost stops while the room is frozen.</param>
        /// <param name="real">In real time, for the avatar's wings and the sparks that gather on it, which go on following the person.</param>
        public void Tick(SceneDirector plan, WallHands hands, AvatarShape avatar, in MusicState music, float lively, float dt, float real)
        {
            _time += dt;
            // The pulse is highest just after a beat. Without one, as when paused, it goes at once.
            if (_shatterWanted && (music.Pulse > 0.85f || real <= 0 || !(music.BeatSeconds > 0))) { _shatterWanted = false; Break(lively); }
            _lightning.Update(hands, music, plan.Lightning.Level, dt, _hit);
            _cracks.Update(hands, music, plan.Cracks.Level, dt);
            _fire.Update(hands, music, plan.Flames.Level, dt);
            _embers.Update(hands, music, dt);
            _wings.Update(avatar, music, plan.Wings.Goal, real);
            _kindling.Update(hands, avatar, music, real);

            // A frozen room is dimmer, so that the person stands out.
            float dim = 1 - 0.45f * plan.Still.Level;
            if (_fire.Visible)
            {
                float middle = (avatar.Places[(int)Core.Joint.LeftShoulder].X + avatar.Places[(int)Core.Joint.RightShoulder].X) / 2;
                var block = _drawFire.Block;
                block.SetInteger("_Columns", WallFire.Columns);
                block.SetVector("_Half", new Vector4(_room.Width / 2, _room.Depth / 2, _room.Height));
                block.SetVector("_Clear", new Vector4(middle * _room.Depth / 2 / AvatarPetals.EyeDistance, 0.6f * avatar.Strengths[(int)Core.Joint.LeftShoulder]));
                block.SetFloat("_Time2", _time);
                block.SetFloat("_Light", (0.8f + 0.25f * music.Intensity + 0.12f * music.Pulse) * dim);
                _drawFire.Draw(_fire.Heights, WallFire.Columns);
            }
            if (_cracks.Flying) _drawShards.Draw(_cracks.Shards, _cracks.Shards.Length, _cracks.Corners.Length);
            if (_cracks.Count > 0)
            {
                _drawCracks.Block.SetFloat("_Time2", _time);
                _drawCracks.Draw(_cracks.Pieces, _cracks.Count);
            }
            if (_wings.Visible)
            {
                _drawWings.Block.SetFloat("_Away", AvatarPetals.EyeDistance);
                _drawWings.Block.SetFloat("_Time2", _time);
                _drawWings.Draw(_wings.All, Wings.Count);
            }
            if (_kindling.Visible) _drawCoals.Draw(_kindling.Coals, Kindling.Count);
            if (_lightning.Visible) _drawBolts.Draw(_lightning.All, Lightning.Most);
            if (plan.Embers.Level > 0)
            {
                _emberBlock.SetFloat("_Risen", _embers.Risen);
                _emberBlock.SetFloat("_Turned", _embers.Turned);
                _emberBlock.SetFloat("_Rise", _embers.Rise);
                _emberBlock.SetFloat("_Swirl", _embers.Swirl);
                _emberBlock.SetFloat("_Level", plan.Embers.Level);
                _emberBlock.SetFloat("_Time2", _time);
                _emberBlock.SetFloat("_Pulse", music.Pulse);
                ListDrawing<Glow>.Draw(_emberMaterial, _emberBlock, Embers * 6);
            }
        }
    }
}
