using System;

namespace ProjectAwesome.Core
{
    /// <summary>How much of the avatar should be petals at one moment, and how many should be loose in the room.</summary>
    public struct PetalWish
    {
        /// <summary>From 0 for all light to 1 for all petals.</summary>
        public float Body;
        /// <summary>The share of the petals not on the body that drift about the room, 0 to 1.</summary>
        public float Air;
        /// <summary>Whether petals are arriving. If not, they are leaving. It says which go next when Body is in between.</summary>
        public bool Gathering;
        /// <summary>Seconds until all of them should have arrived, when the music says so.</summary>
        public float? Due;

        /// <summary>The whole avatar in petals.</summary>
        public static PetalWish Full => new PetalWish { Body = 1, Gathering = true };
    }

    /// <summary>
    /// Turns the avatar from light into petals and back. The music decides when, and the person can also do it by hand.
    /// How they move shapes it: gently while they are calm, and in a burst when they are lively.
    /// </summary>
    public sealed class AvatarChange
    {
        // To be tuned by trying it. How long a whole change takes at the least.
        private const float GentleSeconds = 4.5f, SuddenSeconds = 1.1f, AirSeconds = 3;
        private const float LandingSeconds = 2.2f; // how long before they are due the last ones set off

        private PetalWish _wish;
        private float _goal;
        private bool _toPetals;

        public PetalWish Wish => _wish;
        /// <summary>Whether the person has chosen, instead of the music. The music takes over again at its next change.</summary>
        public bool ByHand { get; private set; }
        /// <summary>Whether it is made of petals, or turning into them.</summary>
        public bool Petals => ByHand ? _toPetals : _goal > 0.5f;

        /// <summary>Changes to the other one, even if a change is under way.</summary>
        public void Swap()
        {
            _toPetals = !Petals;
            ByHand = true;
        }

        /// <param name="energy">How lively the person is, 0 to 1.</param>
        public void Update(in MusicState music, float energy, float dt)
        {
            if (dt <= 0) return;
            if (music.PetalGoal != _goal) ByHand = false;
            _goal = music.PetalGoal;

            float body = ByHand ? (_toPetals ? 1 : 0) : music.Petals;
            // When the music asks for a change all at once, the person sets the pace.
            float step = dt * Maths.Lerp(1 / GentleSeconds, 1 / SuddenSeconds, Math.Clamp(energy, 0, 1));
            _wish.Due = ByHand || _goal < 1 || !(music.BurstIn > 0) ? null : music.BurstIn;
            if (_wish.Due is float due && body > _wish.Body)
                step = Math.Max(step, dt * (1 - _wish.Body) / Math.Max(due - LandingSeconds, 0.3f));
            if (body != _wish.Body) _wish.Gathering = body > _wish.Body;
            _wish.Body += Math.Clamp(body - _wish.Body, -step, step);
            _wish.Air += Math.Clamp(music.PetalAir - _wish.Air, -dt / AirSeconds, dt / AirSeconds);
        }
    }
}
