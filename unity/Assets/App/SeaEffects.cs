using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// A day at the beach all round the person: the sky, the sea, and water that climbs the walls and closes over them, with
    /// fish, gulls, spray, drifting sand and a wave to ride. The plan of the track brings each of them in, and the person can
    /// switch each one by hand.
    /// </summary>
    public sealed class SeaEffects : IDisposable
    {
        private const int Fish = 170, Gulls = 18, Motes = 2600, TrailLength = 20, RoomVertices = 30;
        private const float TrailGap = 1 / 22f, BloomSeconds = 0.9f;

        private readonly Room _room;
        private readonly Tide _tide;
        private readonly Spray _spray;
        private readonly Shoal _fish, _gulls;
        private readonly Embers _drift = new Embers();
        private readonly Surfing _surf = new Surfing();
        private readonly GraphicsBuffer _tideBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Tide.Columns, 8);
        private readonly GraphicsBuffer _trailBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 2 * TrailLength, 16);
        private readonly Vector4[] _trail = new Vector4[2 * TrailLength];
        private readonly Material _sea = New("Sea"), _barrel = New("Barrel"), _mote = New("Mote"), _board = New("Board");
        private readonly MaterialPropertyBlock _seaBlock = new MaterialPropertyBlock(), _barrelBlock = new MaterialPropertyBlock(),
            _moteBlock = new MaterialPropertyBlock(), _boardBlock = new MaterialPropertyBlock();
        private readonly ListDrawing<Swimmer> _drawFish = new ListDrawing<Swimmer>("Swimmer", "_Swimmers", Fish, 56, 6), _drawGulls = new ListDrawing<Swimmer>("Swimmer", "_Swimmers", Gulls, 56, 6);
        private readonly ListDrawing<DropLook> _drawDrops = new ListDrawing<DropLook>("Drop", "_Drops", Spray.Most, 48, 6);
        private float _time, _bloom, _sinceTrail;

        public SeaEffects(Room room)
        {
            _room = room;
            var map = new WallMap(room);
            _tide = new Tide(map);
            _spray = new Spray(map);
            _fish = new Shoal(map, Fish, false);
            _gulls = new Shoal(map, Gulls, true);
        }

        private static Material New(string shader) => new Material(Resources.Load<Shader>(shader));

        /// <summary>Brightens the water for a moment when a wave breaks.</summary>
        public float Bloom => _bloom * _bloom;
        /// <summary>How far the person is under water, 0 to 1.</summary>
        public float Under { get; private set; }

        public void Dispose()
        {
            _tideBuffer.Dispose();
            _trailBuffer.Dispose();
            _drawFish.Dispose();
            _drawGulls.Dispose();
            _drawDrops.Dispose();
        }

        /// <summary>Does what the track says should happen at this exact moment. False if it is not one of these.</summary>
        public bool Reached(Moment m, SceneDirector plan, AvatarMatter avatar)
        {
            switch (m.what)
            {
                case "break": Break(plan, avatar); return true;
                case "splash": Splash(plan, 0.45f); return true;
                default: return false;
            }
        }

        /// <summary>A great wave breaks over the person.</summary>
        public void Break(SceneDirector plan, AvatarMatter avatar)
        {
            _tide.Break();
            avatar.Rush();
            _bloom = 1;
            if (plan.Surf.On) _surf.Throw();
            _spray.Burst(_tide, false, 260);
            if (plan.Tide.Goal > Tide.MiddleTide || _tide.Under > 0.5f) _spray.Burst(_tide, true, 320);
        }

        private void Splash(SceneDirector plan, float strength)
        {
            // Coming up from under water is a rush too, but one that falls away.
            bool under = _tide.Under > 0.5f;
            _tide.Break(strength + (under && plan.Tide.Goal < 0.9f ? 0.5f : 0));
            _bloom = Mathf.Max(_bloom, 0.75f);
            _spray.Burst(_tide, under, under ? 160 : 120);
        }

        public static void Light(MaterialPropertyBlock block, in Daylight light, float time)
        {
            block.SetVector("_Sun", light.Sun.ToUnity());
            block.SetVector("_SunColour", light.SunColour.ToUnity());
            block.SetVector("_Zenith", light.Zenith.ToUnity());
            block.SetVector("_Horizon", light.Horizon.ToUnity());
            block.SetVector("_Deep", light.Deep.ToUnity());
            block.SetVector("_Shallow", light.Shallow.ToUnity());
            block.SetVector("_SandColour", light.Sand.ToUnity());
            block.SetVector("_FoamColour", light.Foam.ToUnity());
            block.SetFloat("_Night", light.Night);
            block.SetFloat("_Time2", time);
        }

        public void Tick(SceneDirector plan, WallHands hands, AvatarShape avatar, in MusicState music, float lively, float dt)
        {
            float level = Mathf.SmoothStep(0, 1, plan.Sea.Level);
            _time += dt;
            _bloom = Mathf.Max(0, _bloom - dt / BloomSeconds);
            // A rider's hands drag through the wave instead.
            _tide.Update(hands, music, plan.Sea.On ? plan.Tide.Goal : 0, 1 - _surf.Formed, dt);
            _drift.Update(hands, music, dt);
            _surf.Update(avatar, music, plan.Surf.Goal, lively, dt);
            Trail(hands, dt);
            Under = _tide.Under * level;
            if (level <= 0 && plan.Motes.Level <= 0 && _surf.Formed <= 0) return;

            var light = Daylight.At(music.Hour);
            _spray.Update(hands, _tide, light, Mathf.Max(level, _surf.Formed), dt);
            _fish.Update(hands, music, plan.Fish.Level, _tide, dt);
            _gulls.Update(hands, music, plan.Gulls.Level * (1 - light.Night), _tide, dt);

            if (level > 0)
            {
                _tideBuffer.SetData(_tide.Looks);
                Room(_seaBlock, light);
                _seaBlock.SetBuffer("_Tide", _tideBuffer);
                _seaBlock.SetInteger("_Columns", Tide.Columns);
                _seaBlock.SetFloat("_Level", level);
                _seaBlock.SetFloat("_Intensity", music.Intensity);
                _seaBlock.SetVector("_LeftHand", Stirring(hands.Left));
                _seaBlock.SetVector("_RightHand", Stirring(hands.Right));
                // Hidden where the wave curls over it, but still there through the way out.
                ListDrawing<Glow>.Draw(_sea, _seaBlock, RoomVertices);
            }
            if (_surf.Formed > 0) DrawSurf(hands, music, light);
            if (_fish.Count > 0) { Light(_drawFish.Block, light, _time); _drawFish.Draw(_fish.Looks, _fish.Count); }
            if (_gulls.Count > 0) { Light(_drawGulls.Block, light, _time); _drawGulls.Draw(_gulls.Looks, _gulls.Count); }
            if (_spray.Count > 0) _drawDrops.Draw(_spray.Looks, _spray.Count);
            if (plan.Motes.Level > 0)
            {
                _trailBuffer.SetData(_trail);
                Light(_moteBlock, light, _time);
                _moteBlock.SetBuffer("_Trail", _trailBuffer);
                _moteBlock.SetInteger("_TrailLength", TrailLength);
                _moteBlock.SetFloat("_Turned", _drift.Turned);
                _moteBlock.SetFloat("_Swirl", _drift.Swirl);
                _moteBlock.SetFloat("_Level", plan.Motes.Level);
                _moteBlock.SetFloat("_Pulse", music.Pulse);
                _moteBlock.SetFloat("_Under", Under);
                _moteBlock.SetFloat("_Bloom", Bloom);
                ListDrawing<Glow>.Draw(_mote, _moteBlock, Motes * 6);
            }
        }

        private void DrawSurf(WallHands hands, in MusicState music, in Daylight light)
        {
            Room(_barrelBlock, light);
            _barrelBlock.SetFloat("_Level", Mathf.Clamp01(4 * _surf.Formed));
            _barrelBlock.SetFloat("_Formed", _surf.Formed);
            _barrelBlock.SetFloat("_Lean", _surf.Lean);
            _barrelBlock.SetFloat("_Travelled", _surf.Travelled);
            _barrelBlock.SetVector("_LeftHand", Pointing(hands.Left, hands.Left.Reach));
            _barrelBlock.SetVector("_RightHand", Pointing(hands.Right, hands.Right.Reach));
            _barrelBlock.SetFloat("_Pulse", music.Pulse);
            ListDrawing<Glow>.Draw(_barrel, _barrelBlock, RoomVertices);
            if (_surf.Shown <= 0) return;
            Light(_boardBlock, light, _time);
            _boardBlock.SetVector("_Middle", new Vector4(_surf.Board.X, _surf.Board.Y, -0.30f * _surf.Lean, AvatarPetals.EyeDistance));
            _boardBlock.SetVector("_BoardColour", new Vector4(1, 0.32f, 0.12f));
            _boardBlock.SetVector("_StripeColour", new Vector4(1, 0.93f, 0.8f));
            _boardBlock.SetFloat("_Shown", _surf.Shown);
            _boardBlock.SetFloat("_Carve", _surf.Carve);
            _boardBlock.SetFloat("_Travelled", _surf.Travelled);
            ListDrawing<Glow>.Draw(_board, _boardBlock, 6);
        }

        private void Room(MaterialPropertyBlock block, in Daylight light)
        {
            Light(block, light, _time);
            block.SetVector("_Half", new Vector4(_room.Width / 2, _room.Depth / 2, _room.Height));
            block.SetVector("_Eye", _room.Eye.ToUnity());
            block.SetFloat("_Bloom", Bloom);
        }

        private static Vector4 Stirring(in WallHand hand) => Pointing(hand, hand.Reach * Mathf.Clamp01(0.2f + hand.Speed.Length() / 2.5f));

        private static Vector4 Pointing(in WallHand hand, float strength)
        {
            var d = hand.Known ? hand.Pointing.ToUnity() : Vector3.forward;
            return new Vector4(d.x, d.y, d.z, hand.Known ? strength : 0);
        }

        /// <summary>Remembers where the hands have pointed, newest first.</summary>
        private void Trail(WallHands hands, float dt)
        {
            _sinceTrail += dt;
            if (_sinceTrail >= TrailGap)
            {
                _sinceTrail = 0;
                for (int h = 0; h < 2; h++) Array.Copy(_trail, h * TrailLength, _trail, h * TrailLength + 1, TrailLength - 1);
            }
            _trail[0] = Stirring(hands.Left);
            _trail[TrailLength] = Stirring(hands.Right);
        }
    }
}
