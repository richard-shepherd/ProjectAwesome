using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// The person as a figure standing just beyond the front wall and facing them like a mirror image. It is either woven
    /// from strands of light, which flare and trail echoes and ribbons where they move, or made of petals, which fly off
    /// and return. It can also be made of sand or of water. The music turns it from one into the other, and so can the person. It has colours of its own, and is dimmer than the figure they are shaping, which is in front.
    /// </summary>
    public sealed class AvatarEffect : IDisposable
    {
        // To be tuned by eye.
        private const int Copies = 6, Runners = 24;
        private const float Distance = AvatarPetals.EyeDistance, CopySpacing = 0.22f; // metres from the eye
        private const float GlowHalfWidth = 0.046f, KindledGlow = 3.2f, BrightnessBesideFigure = 0.68f;
        private const float InnerGlowHalfWidth = 0.2f, InnerGlow = 0.16f;
        private const float PetalBrightness = 1.55f, PetalSaturation = 0.84f, PaleSaturation = 0.5f, PaleAccentSaturation = 0.1f;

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
        private readonly AvatarPetals _petals = new AvatarPetals();
        private readonly LoosePetals _loose;
        private readonly PetalDrawing _petalDrawing;
        private AvatarMood _mood;
        private readonly AvatarChange _change = new AvatarChange();
        private readonly AvatarShape _lit = new AvatarShape();
        private const int Flames = 6400;
        private readonly AvatarFire _fire = new AvatarFire();
        private readonly Material _fireMaterial = new Material(Resources.Load<Shader>("Fire"));
        private readonly MaterialPropertyBlock _fireBlock = new MaterialPropertyBlock();
        private readonly GraphicsBuffer _fireHistory = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AvatarFire.Samples * AvatarShape.JointCount, 16);
        private float _time, _hairStrength;
        private readonly Dancers _dancers;
        private readonly AvatarMatter _matter = new AvatarMatter();
        private readonly MatterDrawing _matterDrawing = new MatterDrawing();
        private const float LinesInMatter = 0.04f, HairOnMatter = 0.10f; // the light that is left where sand or water covers it
        private readonly float[] _lightShares = new float[AvatarShape.JointCount];

        /// <param name="loose">Other petals in the room, drawn together with the avatar's so that nearer ones cover those behind.</param>
        /// <param name="air">What carries the avatar's own petals while they are off the body.</param>
        public AvatarEffect(BodyPose pose, LoosePetals loose, AirField air)
        {
            _loose = loose;
            _petals.Air = air;
            _body = new AvatarBody(pose, Copies);
            _dancers = new Dancers(_material);
            for (int i = 0; i < Copies; i++) _copies[i] = new Copy();
            _petalDrawing = new PetalDrawing(_petals.Count + LoosePetals.Count);
        }

        public bool Wanted { get => _body.Wanted; set => _body.Wanted = value; }
        /// <summary>How it is changing between petals and light.</summary>
        public AvatarChange Change => _change;
        /// <summary>How much of it petals have covered, 0 to 1.</summary>
        public float Formed => _petals.Formed;

        /// <summary>Flames, which the person lights and puts out by crossing their arms.</summary>
        public AvatarFire Fire => _fire;
        /// <summary>How much of it glows with sparks, before it catches fire, 0 to 1. Its lines heat up with them.</summary>
        public float Kindled { get; set; }
        /// <summary>The sand or water it is made of.</summary>
        public AvatarMatter Matter => _matter;
        /// <summary>What the music wants it to be made of, and how brightly a breaking wave lights it. All from 0 to 1.</summary>
        public float Sand { get; set; }
        public float Water { get; set; }
        public float Bloom { get; set; }
        /// <summary>How far the person is under water, 0 to 1.</summary>
        public float Under { get; set; }
        /// <summary>The body as it is now.</summary>
        public AvatarShape Shape => _body[0];
        /// <summary>How lively the person is, 0 to 1.</summary>
        public float Energy => _mood.Energy;
        /// <summary>How far it stands to the right of the middle, in metres, and how much of it there is, 0 to 1.</summary>
        public float Middle => (_body[0].Places[(int)ProjectAwesome.Core.Joint.LeftShoulder].X + _body[0].Places[(int)ProjectAwesome.Core.Joint.RightShoulder].X) / 2;
        public float Presence => _body[0].Strengths[(int)ProjectAwesome.Core.Joint.LeftShoulder];

        public void Dispose()
        {
            _fireHistory.Dispose();
            _matterDrawing.Dispose();
            _dancers.Dispose();
            foreach (var c in _copies) c.Dispose();
            _glow.Dispose();
            _petalDrawing.Dispose();
        }

        /// <param name="dancers">How many of the backing dancers are there, 0 to 1.</param>
        public void Tick(in MusicState music, float dancers, float dt)
        {
            _body.Update(dt);
            _mood.Update(music, _body.Energy, dt);
            _change.Update(music, _mood.Energy, dt);
            var wish = _change.Wish;
            if (!Wanted) wish.Air = 0;
            float mane = Mathf.SmoothStep(0, 1, _petals.Cover(ProjectAwesome.Core.Joint.Head));
            if (_hair.Mane != mane) _hair.Mane = mane;
            _hair.Update(_body[0], _mood.Flow, dt);
            _petals.Update(_body[0], _hair, _mood, wish, dt);
            _loose.Finish();
            if (_petals.Visible || _loose.Visible) DrawPetals(music);

            _matter.Update(_body[0], Sand, Water, _mood.Energy, dt);
            _matterDrawing.Draw(_matter, _body[0], _hair, music, _mood.Pulse, Bloom, Under, _time);
            // Light shows wherever petals, sand or water do not cover it.
            for (int i = 0; i < _lightShares.Length; i++)
                _lightShares[i] = _petals.Light((ProjectAwesome.Core.Joint)i) * Mathf.Lerp(1, LinesInMatter, _matter.Cover(_body[0].Places[i].Y));
            float head = _petals.Light(ProjectAwesome.Core.Joint.Head) * _body[0].Strengths[(int)ProjectAwesome.Core.Joint.Head];
            _hairStrength = head * Mathf.Lerp(1, HairOnMatter, _matter.Cover(_body[0].Places[(int)ProjectAwesome.Core.Joint.Head].Y));
            _lit.CopyFrom(_body[0], _lightShares);
            _streamers.Update(_lit, dt);
            DrawLight(music, dancers, dt);
            _time += dt;
            _fire.Update(_body[0], dt);
            if (_fire.Visible) DrawFire(music);
        }

        private void DrawFire(in MusicState music)
        {
            _fireHistory.SetData(_fire.History);
            _fireBlock.SetBuffer("_History", _fireHistory);
            _fireBlock.SetInteger("_Newest", _fire.Newest);
            _fireBlock.SetInteger("_Samples", AvatarFire.Samples);
            _fireBlock.SetInteger("_Joints", AvatarShape.JointCount);
            _fireBlock.SetFloat("_Since", _fire.SinceNewest);
            _fireBlock.SetFloat("_Step", AvatarFire.Step);
            _fireBlock.SetFloat("_Time2", _time);
            _fireBlock.SetFloat("_Pulse", _mood.Pulse);
            _fireBlock.SetFloat("_Away", Distance);
            ListDrawing<Glow>.Draw(_fireMaterial, _fireBlock, Flames * 6);
        }

        private void DrawPetals(in MusicState music)
        {
            float brightness = PetalBrightness * (0.75f + 0.25f * music.Intensity) * (1 + 0.12f * _mood.Pulse);
            Color main = Soft(music.PetalHue, Mathf.Lerp(PetalSaturation, PaleSaturation, music.PetalPale), music.PetalPale),
                accent = Soft(music.PetalAccentHue, Mathf.Lerp(PetalSaturation, PaleAccentSaturation, music.PetalPale), music.PetalPale);
            _petalDrawing.Draw(_petals.Petals, _loose.Petals, new Vector3(0, 0, Distance), main * brightness, accent * brightness, _mood.Flow);
        }

        private void DrawLight(in MusicState music, float dancers, float dt)
        {
            float brightness = BrightnessBesideFigure * (0.6f + 0.4f * music.Intensity) * (1 + 0.3f * _mood.Pulse);
            float runners = 0.25f + 0.35f * music.Intensity;
            Color main = Even(music.AvatarHue) * brightness, accent = Even(music.AvatarAccentHue) * brightness;
            // Among flames or gathering sparks, the lines glow like embers.
            float hot = Mathf.Max(_fire.Share, Kindled), glow = brightness * Mathf.Lerp(1, KindledGlow, Kindled);
            main = Color.Lerp(main, new Color(1, 0.3f, 0.06f) * (0.5f * glow), hot);
            accent = Color.Lerp(accent, new Color(1, 0.55f, 0.15f) * (0.6f * glow), hot);
            for (int i = Copies - 1; i > 0; i--)
            {
                _lit.CopyFrom(_body[i], _lightShares);
                if (!_lit.Visible) continue;
                _lines.FillEcho(_lit, _mood);
                float strength = Mathf.Pow(0.75f, i);
                Draw(_copies[i], Distance + CopySpacing * i, GlowHalfWidth, main * strength, accent * strength, music, runners, Runners / 4);
            }
            _lit.CopyFrom(_body[0], _lightShares);
            if (!_lit.Visible)
            {
                _dancers.Remember(null, dt);
                if (dancers > 0) _dancers.Draw(music, main, accent, dancers);
                return;
            }
            _lines.FillGlow(_lit, _mood);
            Draw(_glow, Distance, InnerGlowHalfWidth, main * InnerGlow, accent * InnerGlow, music, 0, 1);
            _lines.FillBody(_lit, _hair, _streamers, _mood, _hairStrength);
            Draw(_copies[0], Distance, GlowHalfWidth, main, accent, music, runners, Runners);
            _dancers.Remember(_lines, dt);
            if (dancers > 0) _dancers.Draw(music, main, accent, dancers);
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
        private static Color Even(float hue, float saturation = 0.85f)
        {
            var c = Color.HSVToRGB(hue, saturation, 1);
            return c * Mathf.Pow(0.5f / (0.3f * c.r + 0.59f * c.g + 0.11f * c.b), 0.4f);
        }

        /// <summary>The tint of a petal. Its brightest part stays at 1, because petals are lit and do not glow.</summary>
        private static Color Soft(float hue, float saturation, float pale)
        {
            var c = Even(hue, saturation);
            // Evening out would turn white petals grey, so pale ones are brought up to 1 as well.
            return c / Mathf.Lerp(Mathf.Max(1, c.maxColorComponent), c.maxColorComponent, pale);
        }
    }
}
