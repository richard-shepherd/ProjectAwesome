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
        /// <summary>Whether figures on every wall repeat what the person does.</summary>
        public float dancers;
        /// <summary>Whether an arc joins the hands, and a quick downward sweep strikes.</summary>
        public float lightning;
        /// <summary>Whether the walls crack where the hands sweep.</summary>
        public float cracks;
        /// <summary>Flames round the foot of the walls, which the hands raise.</summary>
        public float flames;
        public float embers;
        /// <summary>Whether the avatar burns, and whether it has wings.</summary>
        public float fire, wings;
        /// <summary>Whether everything in the room hangs still in the air. Only the avatar goes on moving.</summary>
        public float still;
        /// <summary>The beach and the sky all round, at the hour the section says.</summary>
        public float sea;
        /// <summary>How high the water stands against the walls: 0 out, 0.6 at the chest, and 1 right over the person.</summary>
        public float tide;
        public float fish, gulls;
        /// <summary>Whether a wave curls over the person, who rides it.</summary>
        public float surf;
        /// <summary>What drifts in the air or the water: sand by day, and specks that glow where they are stirred by night.</summary>
        public float motes;
        /// <summary>Whether the avatar is made of sand, or of water.</summary>
        public float sand, water;
    }

    /// <summary>One exact moment in a track when something happens all at once.</summary>
    [Serializable]
    public sealed class Moment
    {
        /// <summary>In seconds.</summary>
        public float at;
        /// <summary>"seed", "surge", "erupt", "shatter", "strike", "flare", "break" (a great wave) or "splash" (a smaller one).</summary>
        public string what;
        /// <summary>For "seed", how many flowers come up, and for "strike", how many bolts.</summary>
        public int count;
    }

    /// <summary>One thing that the music brings in and takes away, and that the person can switch by hand.</summary>
    public sealed class Feature
    {
        private readonly float _fadeSeconds;
        private float _music = float.NaN, _chosen;

        public Feature(float fadeSeconds = 1.2f) { _fadeSeconds = fadeSeconds; }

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

        /// <summary>An exact amount, for something that is more than on or off.</summary>
        public void Choose(float amount)
        {
            _chosen = amount;
            ByHand = true;
        }

        /// <summary>Gives it back to the music.</summary>
        public void Release() => ByHand = false;

        public void Update(float music, float dt)
        {
            if (music != _music) ByHand = false;
            _music = music;
            Level += Math.Clamp(Goal - Level, -dt / _fadeSeconds, dt / _fadeSeconds);
        }
    }

    /// <summary>Follows the plan of the track, unless the person has chosen otherwise, and says when its moments arrive.</summary>
    public sealed class SceneDirector
    {
        private const float LongestStep = 0.5f; // further than this, the track was skipped and did not play
        private readonly Moment[] _moments;
        private const float PaintSeconds = 2.5f;
        private float _time = float.NaN, _garden, _sinceLow = 100;

        public readonly Feature Paint = new Feature(), Fireworks = new Feature(), Beams = new Feature(), Stars = new Feature(), Flies = new Feature(), Figure = new Feature(), Dancers = new Feature();
        // These come on a hard beat, so they must be quick.
        public readonly Feature Lightning = new Feature(0.3f), Cracks = new Feature(0.3f), Flames = new Feature(0.5f), Embers = new Feature(), Wings = new Feature(0.3f), Fire = new Feature(0.3f), Still = new Feature(0.12f);
        public readonly Feature Sea = new Feature(2), Tide = new Feature(0.01f), Fish = new Feature(1.5f), Gulls = new Feature(1.5f), Surf = new Feature(0.3f), Motes = new Feature(1.5f), Sand = new Feature(0.01f), Water = new Feature(0.01f);
        private readonly Feature[] _all;
        private readonly SceneCue _everything;

        public SceneDirector(Track track)
        {
            _moments = track.moments ?? Array.Empty<Moment>();
            _everything = track.free != null && track.free.Length > 0 ? track.free[0] : Everything;
            _all = new[] { Paint, Fireworks, Beams, Stars, Flies, Figure, Dancers, Lightning, Cracks, Flames, Embers, Wings, Fire, Still, Sea, Tide, Fish, Gulls, Surf, Motes, Sand, Water };
        }

        /// <summary>How fast time runs for what is in the room: 1 as usual, and nearly 0 while it is frozen.</summary>
        public float Pace => 1 - 0.975f * Still.Level;

        /// <summary>
        /// Everything is available, and nothing changes unless the person changes it. The hands then do two things: low
        /// down they paint, and for a while after. Otherwise they shape the laser figure.
        /// </summary>
        public bool Free
        {
            get => _free;
            set
            {
                if (value == _free) return;
                _free = value;
                foreach (var f in _all) f.Release();
            }
        }
        private bool _free;

        /// <summary>Whether the flowers should fade away now.</summary>
        public bool Wilt { get; private set; }

        /// <summary>Calls back for each moment that has just been reached.</summary>
        /// <param name="low">Whether a hand is reaching low down, where flowers are planted.</param>
        public void Update(in MusicState music, bool low, float dt, Action<Moment> reached)
        {
            var scene = Free ? _everything : music.Scene ?? Plain;
            Paint.Update(scene.paint, dt);
            Fireworks.Update(scene.fireworks, dt);
            Beams.Update(scene.beams, dt);
            Stars.Update(scene.stars, dt);
            Flies.Update(scene.flies, dt);
            Dancers.Update(scene.dancers, dt);
            Lightning.Update(scene.lightning, dt);
            Cracks.Update(scene.cracks, dt);
            Flames.Update(scene.flames, dt);
            Embers.Update(scene.embers, dt);
            Wings.Update(scene.wings, dt);
            Fire.Update(scene.fire, dt);
            Still.Update(scene.still, dt);
            Sea.Update(scene.sea, dt);
            Tide.Update(scene.tide, dt);
            Fish.Update(scene.fish, dt);
            Gulls.Update(scene.gulls, dt);
            Surf.Update(scene.surf, dt);
            Motes.Update(scene.motes, dt);
            Sand.Update(scene.sand, dt);
            Water.Update(scene.water, dt);
            // The hands cannot do both, so the figure makes way for painting.
            _sinceLow = low ? 0 : _sinceLow + dt;
            float figure = Free && Paint.On ? (_sinceLow < PaintSeconds ? 0 : 1) : Paint.ByHand ? (Paint.On ? 0 : 1) : scene.figure;
            Figure.Update(figure, dt);

            bool played = music.Time >= _time && music.Time - _time < LongestStep, skipped = !float.IsNaN(_time) && !played;
            // Flowers painted when the music had no plans for them stay until it next has.
            Wilt = !Paint.On && scene.garden <= 0 && (_garden > 0 || skipped);
            _garden = scene.garden;
            if (played && !Free)
                foreach (var m in _moments)
                    if (m.at > _time && m.at <= music.Time) reached(m);
            _time = music.Time;
        }

        private static readonly SceneCue Plain = new SceneCue();
        private static readonly SceneCue Everything = new SceneCue { paint = 1, garden = 1, fireworks = 1, stars = 0.6f, flies = 0.6f };
    }
}
