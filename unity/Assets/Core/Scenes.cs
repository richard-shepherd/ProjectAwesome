using System;

namespace ProjectAwesome.Core
{
    /// <summary>What the room offers from this moment in a track. Every amount is from 0 to 1.</summary>
    [Serializable]
    public sealed class SceneCue
    {
        /// <summary>In seconds.</summary>
        public float at;
        /// <summary>Whether there is a laser figure to shape.</summary>
        public float figure = 1;
        /// <summary>Whether the hands plant and grow flowers.</summary>
        public float paint;
        /// <summary>Whether flowers stay once they have been planted. They fade when this returns to 0.</summary>
        public float garden;
        /// <summary>Whether a quick upward sweep throws a firework.</summary>
        public float fireworks;
        public float beams, stars, flies;
    }

    /// <summary>One exact moment in a track when something happens all at once.</summary>
    [Serializable]
    public sealed class Moment
    {
        /// <summary>In seconds.</summary>
        public float at;
        /// <summary>"seed", "surge" or "erupt".</summary>
        public string what;
        /// <summary>For "seed", how many flowers come up.</summary>
        public int count;
    }

    /// <summary>One thing that the music brings in and takes away, and that the person can switch by hand.</summary>
    public sealed class Feature
    {
        private const float FadeSeconds = 1.2f;
        private float _music = float.NaN, _chosen;

        /// <summary>How much there is of it now, 0 to 1.</summary>
        public float Level { get; private set; }
        /// <summary>Whether the person has chosen, instead of the music. The music takes over again at its next change.</summary>
        public bool ByHand { get; private set; }
        public float Goal => ByHand ? _chosen : float.IsNaN(_music) ? 0 : _music;
        public bool On => Goal > 0;

        public void Toggle()
        {
            _chosen = On ? 0 : 1;
            ByHand = true;
        }

        public void Update(float music, float dt)
        {
            if (music != _music) ByHand = false;
            _music = music;
            Level += Math.Clamp(Goal - Level, -dt / FadeSeconds, dt / FadeSeconds);
        }
    }

    /// <summary>Follows the plan of the track, unless the person has chosen otherwise, and says when its moments arrive.</summary>
    public sealed class SceneDirector
    {
        private const float LongestStep = 0.5f; // further than this, the track was skipped and did not play
        private readonly Moment[] _moments;
        private float _time = float.NaN, _garden;

        public readonly Feature Paint = new Feature(), Fireworks = new Feature(), Beams = new Feature(), Stars = new Feature(), Flies = new Feature(), Figure = new Feature();

        public SceneDirector(Track track) { _moments = track.moments ?? Array.Empty<Moment>(); }

        /// <summary>Whether the flowers should fade away now.</summary>
        public bool Wilt { get; private set; }

        /// <summary>Calls back for each moment that has just been reached.</summary>
        public void Update(in MusicState music, float dt, Action<Moment> reached)
        {
            var scene = music.Scene ?? Plain;
            Paint.Update(scene.paint, dt);
            Fireworks.Update(scene.fireworks, dt);
            Beams.Update(scene.beams, dt);
            Stars.Update(scene.stars, dt);
            Flies.Update(scene.flies, dt);
            // The hands cannot do both, so the figure makes way for painting.
            Figure.Update(Paint.ByHand ? (Paint.On ? 0 : 1) : scene.figure, dt);

            bool played = music.Time >= _time && music.Time - _time < LongestStep, skipped = !float.IsNaN(_time) && !played;
            // Flowers painted when the music had no plans for them stay until it next has.
            Wilt = !Paint.On && scene.garden <= 0 && (_garden > 0 || skipped);
            _garden = scene.garden;
            if (played)
                foreach (var m in _moments)
                    if (m.at > _time && m.at <= music.Time) reached(m);
            _time = music.Time;
        }

        private static readonly SceneCue Plain = new SceneCue();
    }
}
