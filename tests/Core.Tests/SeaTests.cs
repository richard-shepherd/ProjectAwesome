using System.Numerics;
using System.Text.Json;
using ProjectAwesome.Core;
using Xunit;

public class SeaTests
{
    private const float Dt = 1 / 60f, Beat = 60 / 74.991f, FirstBeat = 0.6437f;
    private static readonly Room Room = new(4, 4, 2.4f, 1.6f);
    private static readonly WallMap Map = new(Room);
    private static readonly MusicState Music = new() { Intensity = 0.6f, BeatSeconds = Beat };

    private static Track Load(string name = "the-sea") => JsonSerializer.Deserialize<Track>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "tracks", name + ".json")),
        new JsonSerializerOptions { IncludeFields = true })!;

    private static HandPoint At(float s, float h)
    {
        var d = Vector3.Normalize(Map.Place(s, h) - Room.Eye);
        return new HandPoint { Pointing = d, Brush = d, Sure = 1, Reach = 1 };
    }

    private static BodyInput RightHand(float s, float h) => new() { Pointing = Vector3.UnitZ, Right = At(s, h) };

    /// <summary>Lets the water settle at a height, and then moves it with the hands.</summary>
    private static Tide Water(float tide, float seconds = 0, Func<float, BodyInput>? body = null, float dt = Dt, Action<Tide, WallHands>? each = null)
    {
        var water = new Tide(Map);
        var hands = new WallHands(Map);
        for (float t = 0; t < 12; t += Dt) water.Update(hands, Music, tide, 1, Dt);
        for (float t = 0; t < seconds; t += dt) { hands.Update(body!(t), dt); water.Update(hands, Music, tide, 1, dt); each?.Invoke(water, hands); }
        return water;
    }

    // ---- The track

    [Fact]
    public void Every_change_is_on_the_grid_of_half_beats()
    {
        var track = Load();
        foreach (float at in track.moments.Select(m => m.at).Concat(track.sections.Select(s => s.start)).Concat(track.scenes.Select(s => s.at)).Where(at => at > 0))
        {
            double halves = (at - FirstBeat) / (Beat / 2);
            Assert.True(Math.Abs(halves - Math.Round(halves)) * Beat / 2 < 0.003, $"{at} is not on a half beat");
        }
    }

    [Fact]
    public void Something_happens_each_time_the_choruses_reach_the_word_sea()
    {
        // Where the vowel was measured to open, on the separated voice.
        float[] sung = { 57.85f, 70.65f, 115.46f, 128.26f, 205.07f, 217.87f, 230.67f, 243.47f };
        var moments = Load().moments;
        foreach (float at in sung) Assert.Contains(moments, m => Math.Abs(m.at - at) < 0.02f);
        // The first of each chorus is the great one.
        foreach (float at in new[] { 57.85f, 115.46f, 205.07f }) Assert.Equal("break", moments.Single(m => Math.Abs(m.at - at) < 0.02f).what);
    }

    [Fact]
    public void The_person_is_under_water_only_from_the_word_sea_to_the_end_of_its_chorus()
    {
        var director = new SceneDirector(Load());
        var timeline = new TrackTimeline(Load());
        for (float t = 0.5f; t < 341; t += 0.1f)
        {
            director.Update(timeline.At(t), false, 0.1f, _ => { });
            Assert.True(director.Sea.On, $"no sea at {t}");
            bool under = t > 57.9f && t < 83.8f || t > 205.1f && t < 250.2f, between = !under && !(t > 57.8f && t < 83.95f || t > 205 && t < 250.35f);
            if (under) Assert.Equal(1, director.Tide.Goal);
            if (between) Assert.True(director.Tide.Goal <= Tide.MiddleTide, $"under water at {t}");
            Assert.False(director.Sand.On && director.Water.On);
        }
    }

    [Theory, InlineData("i-feel-love"), InlineData("the-vengeful-one")]
    public void Other_tracks_have_none_of_the_sea(string name)
    {
        var director = new SceneDirector(Load(name));
        var timeline = new TrackTimeline(Load(name));
        for (float t = 0; t < 400; t += 0.25f)
        {
            director.Update(timeline.At(t), false, 0.25f, _ => { });
            foreach (var f in new[] { director.Sea, director.Tide, director.Fish, director.Gulls, director.Surf, director.Motes, director.Sand, director.Water }) Assert.False(f.On);
        }
    }

    [Fact]
    public void Every_track_has_an_emblem_for_the_menu()
        => Assert.Equal(new[] { "flower", "wave", "flame" }, new[] { "i-feel-love", "the-sea", "the-vengeful-one" }.Select(n => Load(n).emblem));

    [Fact]
    public void The_day_passes_from_before_dawn_to_night_without_a_jump()
    {
        var timeline = new TrackTimeline(Load());
        var before = Daylight.At(timeline.At(0).Hour);
        float hour = timeline.At(0).Hour;
        Assert.True(before.Night > 0.4f && before.Sun.Y < 0);
        for (float t = 0; t < 341; t += Dt)
        {
            float now = timeline.At(t).Hour;
            Assert.True(now >= hour);
            hour = now;
            var light = Daylight.At(now);
            Assert.True(Vector3.Distance(light.Horizon, before.Horizon) < 0.01f && Vector3.Distance(light.Sun, before.Sun) < 0.01f && Math.Abs(light.Night - before.Night) < 0.01f, $"jumps at {t}");
            Assert.Equal(1, light.Sun.Length(), 0.001f);
            before = light;
        }
        Assert.Equal(1, before.Night, 0.001f);
        Assert.Equal(0, Daylight.At(12).Night);
    }

    // ---- The water

    [Fact]
    public void The_tide_stands_below_the_floor_when_out_and_over_the_ceiling_when_in()
    {
        Assert.False(Water(0).Visible);
        Assert.Equal(0, Water(0).Under);
        Assert.Equal(0, Water(0.5f).Under);
        var over = Water(1);
        Assert.Equal(1, over.Under);
        Assert.All(over.Looks, l => Assert.True(l.X > Room.Height + Room.Width / 2, "sky shows through the ceiling"));
    }

    [Fact]
    public void Water_climbs_after_a_raised_hand_and_falls_back_when_it_goes()
    {
        float still = Water(0.5f).At(1);
        var hands = new WallHands(Map);
        var water = Water(0.5f, 1.5f, _ => RightHand(1, 2.3f));
        Assert.True(water.At(1) > still + 0.6f, $"rose {water.At(1) - still}");
        Assert.True(water.At(1) > water.At(Map.Around / 2) + 0.6f, "it rose everywhere");
        for (float t = 0; t < 10; t += Dt) { hands.Update(default, Dt); water.Update(hands, Music, 0.5f, 1, Dt); }
        Assert.Equal(still, water.At(1), 0.25f);
    }

    [Fact]
    public void Hands_do_nothing_to_it_without_a_grip()
    {
        var hands = new WallHands(Map);
        var water = Water(0.5f);
        for (float t = 0; t < 1.5f; t += Dt) { hands.Update(RightHand(1, 2.3f), Dt); water.Update(hands, Music, 0.5f, 0, Dt); }
        Assert.Equal(water.Level, water.At(1), 0.2f);
    }

    [Theory, InlineData(1 / 144f), InlineData(1 / 60f), InlineData(1 / 12f)]
    public void Wild_sweeping_never_makes_it_run_away_at_any_frame_rate(float dt)
        => Water(0.5f, 20, t => RightHand(6 * MathF.Sin(5 * t), 1.2f + MathF.Sin(7 * t)), dt, (w, _) => Assert.All(w.Looks, l =>
        {
            Assert.InRange(l.X, w.Level - 1.3f, w.Level + 3);
            Assert.InRange(l.Y, 0, 1);
        }));

    [Fact]
    public void A_breaking_wave_closes_over_the_person_within_a_beat_and_the_tide_alone_does_not()
    {
        float Under(bool breaks)
        {
            var water = Water(0.5f);
            var hands = new WallHands(Map);
            if (breaks) water.Break();
            for (float t = 0; t < Beat; t += Dt) water.Update(hands, Music, 1, 1, Dt);
            return water.Under;
        }
        Assert.True(Under(true) > 0.9f, $"{Under(true)}");
        Assert.True(Under(false) < 0.3f, $"{Under(false)}");
    }

    // ---- What lives in it

    [Fact]
    public void Fish_gather_at_a_calm_hand_and_flee_a_quick_one()
    {
        var shoal = new Shoal(Map, 150, false);
        var hands = new WallHands(Map);
        var water = Water(1);
        float Near(float s, float h) => Enumerable.Range(0, 150).Count(i => new Vector2(Map.Across(s, shoal[i].X), shoal[i].Y - h).Length() < 1.0f);
        void Swim(float seconds, Func<float, BodyInput> body) { for (float t = 0; t < seconds; t += Dt) { hands.Update(body(t), Dt); shoal.Update(hands, Music, 1, water, Dt); } }
        Swim(4, _ => default);
        float before = Near(1, 1.3f);
        Swim(7, _ => RightHand(1, 1.3f));
        float gathered = Near(1, 1.3f);
        Assert.True(gathered > before + 60, $"{before} then {gathered}");
        Swim(3, _ => RightHand(1, 1.3f));
        Assert.True(Near(1, 1.3f) > before + 60, "they do not stay");
        Swim(1.5f, t => RightHand(1 + 0.8f * MathF.Sin(14 * t), 1.3f));
        Assert.True(Near(1, 1.3f) < gathered * 0.7f, $"{gathered} then {Near(1, 1.3f)}");
        for (int i = 0; i < 150; i++) Assert.True(float.IsFinite(shoal[i].X + shoal[i].Y));
    }

    [Fact]
    public void Fish_show_only_under_the_water_and_gulls_only_above_it()
    {
        foreach (float tide in new[] { 0f, 0.5f, 1 })
        {
            var water = Water(tide);
            var hands = new WallHands(Map);
            Shoal fish = new(Map, 100, false), gulls = new(Map, 14, true);
            for (float t = 0; t < 6; t += Dt) { fish.Update(hands, Music, 1, water, Dt); gulls.Update(hands, Music, 1, water, Dt); }
            for (int i = 0; i < fish.Count; i++) Assert.True(fish.Looks[i].Show == 0 || tide > 0);
            if (tide == 0) { Assert.Equal(0, Enumerable.Range(0, fish.Count).Sum(i => fish.Looks[i].Show)); Assert.True(gulls.Count > 0); }
            if (tide == 1) { Assert.True(fish.Count > 80); Assert.Equal(0, Enumerable.Range(0, gulls.Count).Sum(i => gulls.Looks[i].Show)); }
        }
    }

    [Fact]
    public void Quick_hands_make_bubbles_under_water_and_spray_above_it()
    {
        (int all, int bubbles) After(float tide)
        {
            var spray = new Spray(Map);
            Water(tide, 2, t => RightHand(1.5f * MathF.Sin(6 * t), 1.0f), Dt, (w, h) => spray.Update(h, w, Daylight.At(12), 1, Dt));
            return (spray.Count, spray.Bubbles);
        }
        Assert.True(After(1).bubbles > 10);
        var above = After(0.5f);
        Assert.True(above.all - above.bubbles > 10);
        var burst = new Spray(Map);
        for (int i = 0; i < 20; i++) burst.Burst(Water(1), true, 300);
        burst.Update(new WallHands(Map), Water(1), Daylight.At(12), 1, Dt);
        Assert.InRange(burst.Count, 1, Spray.Most);
    }

    // ---- The avatar of sand and water

    private static AvatarShape Standing()
    {
        var body = new AvatarShape();
        for (int i = 0; i < AvatarShape.JointCount; i++) { body.Places[i] = new Vector2(0, 0.1f + 1.5f * i / AvatarShape.JointCount); body.Strengths[i] = 1; }
        return body;
    }

    [Fact]
    public void Sand_rises_from_the_feet_and_crumbles_from_the_head()
    {
        var matter = new AvatarMatter();
        var body = Standing();
        Assert.False(matter.Visible);
        void Run(float seconds, float sand) { for (float t = 0; t < seconds; t += Dt) matter.Update(body, sand, 0, 0.2f, Dt); }
        Run(1, 1);
        Assert.True(matter.Cover(0.05f) > 0.9f && matter.Cover(1.6f) < 0.1f);
        Run(4, 1);
        Assert.Equal(1, matter.Cover(1.8f), 0.001f);
        Assert.Equal("sand", matter.Name);
        Run(2.0f, 0);
        Assert.True(matter.Cover(0.05f) > 0.9f && matter.Cover(1.6f) < 0.6f);
        Run(4, 0);
        Assert.False(matter.Visible);
        Assert.Null(matter.Name);
    }

    [Fact]
    public void Water_rises_over_the_sand_with_no_gap_and_at_once_when_a_wave_breaks()
    {
        var matter = new AvatarMatter();
        var body = Standing();
        for (float t = 0; t < 5; t += Dt) matter.Update(body, 1, 0, 0.2f, Dt);
        matter.Rush();
        for (float t = 0; t < 0.6f; t += Dt)
        {
            matter.Update(body, 0, 1, 0.2f, Dt);
            for (float h = 0; h < 1.8f; h += 0.1f) Assert.Equal(1, matter.Cover(h), 0.001f);
        }
        Assert.Equal(AvatarMatter.Full, matter.Water);
        Assert.Equal(AvatarMatter.Empty, matter.Sand);
        Assert.Equal(0, matter.Sandy);
    }

    [Fact]
    public void The_person_can_choose_what_it_is_made_of_until_the_music_next_changes_it()
    {
        var matter = new AvatarMatter();
        var body = Standing();
        void Run(float sand, float water) { for (int i = 0; i < 5; i++) matter.Update(body, sand, water, 0, Dt); }
        Run(1, 0);
        matter.Next(); Run(1, 0);
        Assert.Equal("water", matter.Name);
        matter.Next(); Run(1, 0);
        Assert.Null(matter.Name);
        matter.Next(); Run(1, 0);
        Assert.Equal("sand", matter.Name);
        Run(0, 1);
        Assert.Equal("water", matter.Name);
        Assert.False(matter.ByHand);
    }

    // ---- The wave to ride

    [Fact]
    public void Leaning_steers_the_board()
    {
        float Leaning(float by)
        {
            var surf = new Surfing();
            var body = new AvatarShape();
            for (int i = 0; i < AvatarShape.JointCount; i++) body.Strengths[i] = 1;
            foreach (var j in new[] { Joint.LeftShoulder, Joint.RightShoulder }) body.Places[(int)j] = new Vector2(by, 1.4f);
            for (float t = 0; t < 4; t += Dt) surf.Update(body, Music, 1, 0.3f, Dt);
            Assert.Equal(1, surf.Formed, 0.001f);
            Assert.InRange(surf.Travelled, 1, 256);
            return surf.Lean;
        }
        Assert.True(Leaning(0.3f) > 0.5f && Leaning(-0.3f) < -0.5f);
        Assert.Equal(0, Leaning(0), 0.001f);
    }
}
