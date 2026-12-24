using System.Collections.Generic;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// One figure under the person's control, plus any they have left hanging in the room. Once the avatar has turned to
    /// petals, all of them burst into petals too, which the hands then stir as wind.
    /// </summary>
    public sealed class LaserEffect : System.IDisposable
    {
        private const int MaxHanging = 6;
        private const float FadeSeconds = 1.5f;

        private sealed class Hanging
        {
            public SpirographState State;
            public SpirographRenderer Renderer;
            public float Fade = 1;
            public bool Leaving;
        }

        private readonly Room _room;
        private readonly Material _material = LaserLine.NewMaterial(open: false);
        private readonly SpirographController _controller = new SpirographController();
        private readonly SpirographRenderer _live;
        private readonly List<Hanging> _hanging = new List<Hanging>();
        private readonly List<FigureLine> _lines = new List<FigureLine>();
        private readonly float[] _light = new float[Spirograph.LinePoints];
        private readonly GraphicsBuffer _lightBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Spirograph.LinePoints, 4);
        private readonly FigureBreak _break = new FigureBreak();
        private float _broken = -1, _presence = 1;
        private readonly Stack<SpirographRenderer> _spare = new Stack<SpirographRenderer>();

        public LaserEffect(Room room) { _room = room; _live = new SpirographRenderer(_material); }

        public SpirographState Live => _controller.State;
        /// <summary>What the figures break up into.</summary>
        public LoosePetals Petals { get; } = new LoosePetals();
        /// <summary>The air those petals and the avatar's are carried by.</summary>
        public AirField Air { get; } = new AirField();

        /// <summary>Leaves a copy of the live figure where it is. The oldest fades once there are too many.</summary>
        public void Hang()
        {
            if (_broken > 0.5f || _presence < 0.5f) return; // there is nothing to see
            _hanging.Add(new Hanging { State = _controller.State, Renderer = _spare.Count > 0 ? _spare.Pop() : new SpirographRenderer(_material) });
            int staying = 0;
            for (int i = _hanging.Count - 1; i >= 0; i--)
                if (!_hanging[i].Leaving && ++staying > MaxHanging) _hanging[i].Leaving = true;
        }

        public void Clear()
        {
            foreach (var h in _hanging) h.Leaving = true;
        }

        public void Dispose()
        {
            Petals.Finish();
            _live.Dispose();
            _lightBuffer.Dispose();
            foreach (var h in _hanging) h.Renderer.Dispose();
            foreach (var r in _spare) r.Dispose();
        }

        /// <param name="wish">How the avatar is changing between light and petals.</param>
        /// <param name="formed">How much of the avatar petals have covered, 0 to 1.</param>
        /// <param name="presence">How much of the figures there is, 0 to 1. They fade out while the hands are busy with something else.</param>
        /// <param name="breeze">How much the hands stir the air while the figure is whole, 0 to 1.</param>
        public void Tick(in BodyInput body, in MusicState music, in PetalWish wish, float formed, float presence, float breeze, float dt)
        {
            Petals.Finish();
            _presence = presence;
            _break.Update(wish, formed, music, dt);
            float broken = _break.Share;
            if (broken != _broken)
            {
                _broken = broken;
                LoosePetals.FillLight(broken, _light);
                _lightBuffer.SetData(_light);
            }
            bool shows = broken < 1 && presence > 0;
            _live.Draw(_controller.Update(body, music, dt), _room, music, presence, _lightBuffer, shows);
            _lines.Clear();
            _lines.Add(_live.Line);
            for (int i = _hanging.Count - 1; i >= 0; i--)
            {
                var h = _hanging[i];
                if (h.Leaving) h.Fade -= dt / FadeSeconds;
                if (h.Fade <= 0)
                {
                    _spare.Push(h.Renderer);
                    _hanging.RemoveAt(i);
                    continue;
                }
                h.State.Energy *= Mathf.Exp(-dt / 2);
                SpirographController.Animate(ref h.State, music, dt);
                h.Renderer.Draw(h.State, _room, music, 0.7f * h.Fade * presence, _lightBuffer, shows);
                if (!h.Leaving) _lines.Add(h.Renderer.Line);
            }
            // The hands let go of the figure and take hold of the air by the same amount.
            Air.Update(body, Mathf.Max(broken, breeze), dt);
            Petals.Begin(_lines, broken, Air, _controller.State.Energy, dt);
        }
    }
}
