using System;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// Decides how much of the laser figure has broken up into petals. It stays whole until the avatar has fully
    /// gathered, and a moment later bursts all at once: at the moment the music gives, or otherwise on a beat. It comes back as the avatar's petals leave.
    /// </summary>
    public sealed class FigureBreak
    {
        // To be tuned by trying it, in seconds.
        private const float ShortestPause = 0.15f, LongestPause = 0.7f, BurstSeconds = 0.2f;
        private const float FormedAt = 0.98f, NearlyFormed = 0.9f, WholeAgainAt = 0.3f; // shares of the avatar that are petals

        private float _pause;
        private double _beat;
        private bool _bursting;

        /// <summary>From 0 for a whole figure to 1 for only petals.</summary>
        public float Share { get; private set; }

        /// <param name="formed">How much of the avatar's petals have arrived, 0 to 1.</param>
        public void Update(in PetalWish wish, float formed, in MusicState music, float dt)
        {
            bool beat = Math.Floor(music.Beat) != Math.Floor(_beat);
            _beat = music.Beat;
            if (dt <= 0) return;
            if (!wish.Gathering)
            {
                _bursting = false;
                _pause = 0;
                Share = Math.Min(Share, Math.Clamp(wish.Body / (1 - WholeAgainAt), 0, 1));
                return;
            }
            if (!_bursting && music.BurstIn is float due) _bursting = due <= 0 && formed >= NearlyFormed;
            else if (!_bursting)
            {
                _pause = formed >= FormedAt ? _pause + dt : 0;
                // Without a beat, as when the music is paused, it goes by itself.
                _bursting = _pause >= LongestPause || (_pause >= ShortestPause && beat);
            }
            if (_bursting) Share = Math.Min(1, Share + dt / BurstSeconds);
        }
    }
}
