using System.Collections.Generic;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>One figure under the person's control, plus any they have left hanging in the room.</summary>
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
        private readonly Material _material = new Material(Resources.Load<Shader>("LaserLine"));
        private readonly SpirographController _controller = new SpirographController();
        private readonly SpirographRenderer _live;
        private readonly List<Hanging> _hanging = new List<Hanging>();
        private readonly Stack<SpirographRenderer> _spare = new Stack<SpirographRenderer>();

        public LaserEffect(Room room) { _room = room; _live = new SpirographRenderer(_material); }

        public SpirographState Live => _controller.State;

        /// <summary>Leaves a copy of the live figure where it is. The oldest fades once there are too many.</summary>
        public void Hang()
        {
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
            _live.Dispose();
            foreach (var h in _hanging) h.Renderer.Dispose();
            foreach (var r in _spare) r.Dispose();
        }

        public void Tick(in BodyInput body, in MusicState music, float dt)
        {
            _live.Draw(_controller.Update(body, music, dt), _room, music, 1);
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
                h.Renderer.Draw(h.State, _room, music, 0.7f * h.Fade);
            }
        }
    }
}
