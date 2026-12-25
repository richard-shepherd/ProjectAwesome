using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// What fills the room besides the laser figure and the avatar: painted flowers, fireworks, beams, stars and
    /// fireflies. The plan of the track brings each of them in, and the person can switch each one by hand.
    /// </summary>
    public sealed class RoomEffects : IDisposable
    {
        private const int Sparks = 110, Beams = 26, BeamSegments = 24, Stars = 1700, PlantParts = 36 + 12 + 9;

        private struct Beam { public Vector3 End; public float Light; public Vector3 Colour; public float Seed; }

        private readonly Room _room;
        private readonly WallHands _hands;
        private readonly Garden _garden;
        private readonly Fireworks _fireworks;
        private readonly Fireflies _flies;
        private readonly BeamFan _fan = new BeamFan();
        private readonly Beam[] _beams = new Beam[Beams];
        private readonly ListDrawing<PlantLook> _drawPlants = new ListDrawing<PlantLook>("Flower", "_Plants", Garden.Most, 48, PlantParts * 6);
        private readonly ListDrawing<Burst> _drawBursts = new ListDrawing<Burst>("Firework", "_Bursts", Core.Fireworks.Most, 64, Sparks * 6);
        private readonly ListDrawing<Glow> _drawGlows = new ListDrawing<Glow>("Glow", "_Glows", Core.Fireflies.Count, 32, 6);
        private readonly ListDrawing<Beam> _drawBeams = new ListDrawing<Beam>("Beam", "_Beams", Beams, 32, BeamSegments * 6);
        private readonly Material _starMaterial = new Material(Resources.Load<Shader>("Star"));
        private readonly MaterialPropertyBlock _stars = new MaterialPropertyBlock();
        private float _time, _travel, _rush;
        private bool _eruptWanted;
        private readonly MetalEffects _metal;
        private readonly SeaEffects _sea;
        private float _lively;

        public RoomEffects(Room room, Track track)
        {
            _room = room;
            var map = new WallMap(room);
            _hands = new WallHands(map);
            _garden = new Garden(map);
            _fireworks = new Fireworks(map);
            _flies = new Fireflies(map);
            Plan = new SceneDirector(track);
            _metal = new MetalEffects(room);
            _sea = new SeaEffects(room);
        }

        public SceneDirector Plan { get; }
        /// <summary>How much of the laser figure there is. It makes way while the hands paint.</summary>
        public float Figure => Plan.Figure.Level;
        public int Flowers => _garden.Count;

        /// <summary>Every flower bursts into fireworks on the next beat.</summary>
        public void Erupt() => _eruptWanted = true;
        /// <summary>The walls shatter on the next beat.</summary>
        public void Shatter() => _metal.Shatter();
        /// <summary>A great wave breaks over the person.</summary>
        public void Wave(AvatarEffect figure) => _sea.Break(Plan, figure.Matter);
        /// <summary>How much of the avatar glows with sparks that have gathered on it, 0 to 1.</summary>
        public float Kindled => _metal.Kindled;
        public void Clear() { _garden.Wilt(); _metal.Clear(); }

        public void Dispose()
        {
            _drawPlants.Dispose();
            _drawBursts.Dispose();
            _drawGlows.Dispose();
            _drawBeams.Dispose();
            _metal.Dispose();
            _sea.Dispose();
        }

        /// <param name="figure">The avatar. Flowers and flames behind it are dimmer, so that it stays clear.</param>
        public void Tick(in BodyInput body, in MusicState music, AirField air, AvatarEffect figure, float dt)
        {
            var now = music;
            float avatar = figure.Middle, presence = figure.Presence, real = dt;
            _lively = figure.Energy;
            _hands.Update(body, dt);
            Plan.Update(music, _hands.Low, dt, m => Reached(m, now, figure));
            // While the room is frozen, hardly any time passes in it.
            dt *= Plan.Pace;
            _time += dt;
            if (Plan.Wilt) _garden.Wilt();
            // The pulse is highest just after a beat. Without one, as when paused, it goes at once.
            if (_eruptWanted && (music.Pulse > 0.85f || dt <= 0 || !(music.BeatSeconds > 0))) { _eruptWanted = false; Burst(); }

            _garden.Update(_hands, music, Plan.Paint.Level, air, dt);
            foreach (var flower in _garden.Popped) _fireworks.Pop(flower, _garden.Glare);
            _fireworks.Update(_hands, music, Plan.Fireworks.Level, dt);
            _flies.Update(_hands, music, Plan.Flies.Level, Plan.Paint.Level, dt);
            _fan.Update(body, real);

            _sea.Tick(Plan, _hands, figure.Shape, music, _lively, dt);
            (figure.Sand, figure.Water, figure.Bloom, figure.Under) = (Plan.Sand.Goal, Plan.Water.Goal, _sea.Bloom, _sea.Under);
            DrawStars(music, dt);
            if (Plan.Beams.Level > 0) DrawBeams(music);
            if (_garden.Count > 0)
            {
                var block = _drawPlants.Block;
                block.SetVector("_Half", new Vector4(_room.Width / 2, _room.Depth / 2, _room.Height));
                block.SetFloat("_Time2", _time);
                block.SetFloat("_Pulse", music.Pulse);
                block.SetVector("_Clear", new Vector4(avatar * _room.Depth / 2 / AvatarPetals.EyeDistance, 0.62f * presence));
                block.SetFloat("_Light", 0.85f + 0.25f * music.Intensity);
                _drawPlants.Draw(_garden.Looks, _garden.Count);
            }
            if (_fireworks.Visible)
            {
                _drawBursts.Block.SetInteger("_Sparks", Sparks);
                _drawBursts.Draw(_fireworks.All, Core.Fireworks.Most);
            }
            _metal.Tick(Plan, _hands, figure.Shape, music, _lively, dt, real);
            if (_flies.Visible) _drawGlows.Draw(_flies.Glows, Core.Fireflies.Count);
        }

        private void Reached(Moment m, in MusicState music, AvatarEffect figure)
        {
            if (_sea.Reached(m, Plan, figure.Matter)) return;
            if (_metal.Reached(m, _hands, music, _lively)) return;
            switch (m.what)
            {
                case "seed": _garden.Seed(m.count, music, 6); break;
                case "surge": _garden.Surge(); _rush = 1; break;
                case "erupt": Burst(); break;
                default: Debug.LogWarning("Unknown moment in the track: " + m.what); break;
            }
        }

        private void Burst()
        {
            _garden.Erupt();
            _rush = 1;
        }

        private void DrawStars(in MusicState music, float dt)
        {
            _rush *= Mathf.Exp(-dt / 1.6f);
            // They stream faster in fuller music and when the person is lively, and rush past at the big moments.
            float speed = 0.25f + 0.9f * music.Intensity * music.Intensity + 2.2f * _fan.Energy * music.Intensity + 16 * _rush;
            _travel = Mathf.Repeat(_travel + speed * dt, 44);
            float level = Plan.Stars.Level;
            if (level <= 0) return;
            _stars.SetFloat("_Travel", _travel);
            _stars.SetFloat("_Streak", 0.05f * speed);
            _stars.SetFloat("_Level", 0.85f * level);
            _stars.SetFloat("_Time2", _time);
            _stars.SetVector("_Tint", Color.HSVToRGB(music.AvatarHue, 0.55f, 1));
            ListDrawing<Glow>.Draw(_starMaterial, _stars, Stars * 6);
        }

        private void DrawBeams(in MusicState music)
        {
            float light = Plan.Beams.Level * (0.22f + 0.3f * music.Intensity + 0.25f * _fan.Energy);
            for (int i = 0; i < Beams; i++)
            {
                // Bands of light sweep across the fan, a place further on each beat.
                float along = i / (float)Beams, band = 0.5f + 0.5f * Mathf.Cos(2 * Mathf.PI * (float)(3 * along - music.Beat / 4 % 1));
                var colour = Color.HSVToRGB(Mathf.Repeat(music.Hue + (i % 2 == 0 ? 0 : 0.07f), 1), 0.86f, 1);
                _beams[i] = new Beam
                {
                    End = _fan.End((i + 0.5f) / Beams).ToUnity(), Light = light * (0.25f + 0.75f * band * band + 0.35f * music.Pulse),
                    Colour = new Vector3(colour.r, colour.g, colour.b), Seed = along
                };
            }
            _drawBeams.Block.SetVector("_Source", _fan.Source.ToUnity());
            _drawBeams.Block.SetFloat("_Time2", _time);
            _drawBeams.Draw(_beams, Beams);
        }
    }
}
