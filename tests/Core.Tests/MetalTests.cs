using System.Numerics;
using System.Text.Json;
using ProjectAwesome.Core;
using Xunit;

public class MetalTests
{
    private const float Dt = 1 / 60f, HalfBeat = 60 / 170f;
    private static readonly Room Room = new(4, 4, 2.4f, 1.6f);
    private static readonly WallMap Map = new(Room);
    private static readonly MusicState Music = new() { Intensity = 0.8f, BeatSeconds = 2 * HalfBeat, Hue = 0.6f };

    private static Track Load(string name = "the-vengeful-one") => JsonSerializer.Deserialize<Track>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "tracks", name + ".json")),
        new JsonSerializerOptions { IncludeFields = true })!;

    private static HandPoint At(float s, float h)
    {
        var d = Vector3.Normalize(Map.Place(s, h) - Room.Eye);
        return new HandPoint { Pointing = d, Brush = d, Sure = 1, Reach = 1 };
    }

    private static BodyInput Hands(Vector2? left, Vector2? right) => new()
    {
        Pointing = Vector3.UnitZ, Left = left is { } l ? At(l.X, l.Y) : default, Right = right is { } r ? At(r.X, r.Y) : default
    };

    private static void Run(float seconds, Func<float, BodyInput> body, Action<WallHands> each)
    {
        var hands = new WallHands(Map);
        for (float t = 0; t < seconds; t += Dt) { hands.Update(body(t), Dt); each(hands); }
    }

    // ---- The track

    [Fact]
    public void Every_big_change_is_on_the_grid_of_half_beats()
    {
        var track = Load();
        Assert.Equal(85, track.bpm);
        // The freezes are on purpose a little after the walls break, and the first scenes and sections begin with the file.
        var times = track.moments.Select(m => m.at).Concat(track.sections.Select(s => s.start)).Concat(track.scenes.Where(s => s.still == 0).Select(s => s.at));
        foreach (float at in times)
            Assert.True(Math.Abs(at / HalfBeat - Math.Round(at / HalfBeat)) * HalfBeat < 0.002, $"{at} is not on a half beat");
    }

    [Fact]
    public void The_walls_break_where_the_drums_were_measured_to_return()
    {
        // The onsets of the separated drums, and for the last two, where everything but the voice stops.
        float[] measured = { 70.584f, 138.350f, 169.41f, 200.12f, 248.12f };
        var breaks = Load().moments.Where(m => m.what == "shatter").Select(m => m.at).ToArray();
        Assert.Equal(measured.Length, breaks.Length);
        for (int i = 0; i < measured.Length; i++) Assert.Equal(measured[i], breaks[i], 0.01f);
    }

    [Fact]
    public void Wings_open_on_the_title_word_and_the_room_freezes_only_while_the_voice_is_alone()
    {
        var director = new SceneDirector(Load());
        var timeline = new TrackTimeline(Load());
        float wings = -1;
        var opened = new List<float>();
        for (float t = 1; t < 261; t += Dt)
        {
            director.Update(timeline.At(t), false, Dt, _ => { });
            if (director.Wings.On && wings <= 0) opened.Add(t);
            wings = director.Wings.On ? 1 : 0;
            bool alone = t > 200.118f && t < 201.529f || t > 248.118f && t < 251.294f;
            if (director.Pace < 0.5f) Assert.True(alone || t < 201.7f && t > 201 || t < 251.5f && t > 251, $"frozen at {t}");
            if (t > 201 && t < 201.5f || t > 249 && t < 251.2f) Assert.True(director.Pace < 0.05f, $"not frozen at {t}");
            if (t > 201.65f && t < 248) Assert.True(director.Pace > 0.99f, $"still slow at {t}");
        }
        Assert.Equal(3, opened.Count);
        for (int i = 0; i < 3; i++) Assert.Equal(new[] { 80.118f, 147.882f, 207.176f }[i], opened[i], 0.03f);
    }

    [Fact]
    public void In_the_choruses_the_flames_come_in_on_the_word_God()
    {
        var director = new SceneDirector(Load());
        var timeline = new TrackTimeline(Load());
        var lit = new List<float>();
        var flares = new List<float>();
        bool was = false;
        for (float t = 1; t < 261; t += Dt)
        {
            director.Update(timeline.At(t), false, Dt, m => { if (m.what == "flare") flares.Add(m.at); });
            bool on = director.Flames.On;
            // The avatar and the walls catch fire together.
            if (on && !was) { lit.Add(t); Assert.True(director.Fire.On); }
            was = on;
        }
        // The first riff, then "God" where the separated voice was measured to start it. The fast drums are between them.
        float[] expected = { 28.235f, 74.471f, 142.235f, 169.412f, 201.529f };
        Assert.Equal(expected.Length, lit.Count);
        for (int i = 0; i < expected.Length; i++) Assert.Equal(expected[i], lit[i], 0.03f);
        // In the last chorus the fire is already burning, so it leaps up instead.
        foreach (float god in new[] { 74.471f, 142.235f, 201.529f, 224.118f }) Assert.Contains(god, flares);
    }

    [Fact]
    public void Lightning_never_has_the_colour_of_the_avatar()
    {
        var t = new TrackTimeline(Load());
        for (float s = 0; s < 261; s += 0.05f)
        {
            var now = t.At(s);
            Assert.True(Apart(now.AvatarHue, now.Hue) > 0.15f && Apart(now.AvatarAccentHue, now.Hue) > 0.15f, $"too close at {s}");
        }
    }

    [Fact]
    public void Free_mode_offers_what_suits_the_track()
    {
        foreach (var (name, metal) in new[] { ("the-vengeful-one", true), ("i-feel-love", false) })
        {
            var director = new SceneDirector(Load(name)) { Free = true };
            director.Update(new TrackTimeline(Load(name)).At(100), false, Dt, _ => { });
            Assert.Equal(metal, director.Flames.On);
            Assert.Equal(!metal, director.Paint.On);
        }
    }

    [Fact]
    public void Nothing_metal_reaches_the_first_track()
    {
        var director = new SceneDirector(Load("i-feel-love"));
        var timeline = new TrackTimeline(Load("i-feel-love"));
        for (float t = 0; t < 372; t += 0.25f)
        {
            director.Update(timeline.At(t), false, 0.25f, _ => { });
            foreach (var f in new[] { director.Lightning, director.Cracks, director.Flames, director.Embers, director.Wings, director.Fire, director.Still }) Assert.False(f.On);
            Assert.Equal(1, director.Pace);
        }
    }

    // ---- Cracks

    [Fact]
    public void The_pieces_cover_every_direction_without_gaps()
    {
        var cracks = new Cracks();
        // The corners of each triangle, as directions. Together they must cover the walls and ceiling about once.
        var random = new Random(1);
        int covered = 0, twice = 0, all = 0;
        for (int n = 0; n < 1500; n++)
        {
            var d = Vector3.Normalize(Map.Place((float)random.NextDouble() * 16, (float)random.NextDouble() * 4.2f) - Room.Eye);
            int hits = 0;
            for (int i = 0; i < cracks.Corners.Length; i += 3)
            {
                Vector3 a = cracks.Corners[i].Place, b = cracks.Corners[i + 1].Place, c = cracks.Corners[i + 2].Place;
                float x = Vector3.Dot(d, Vector3.Cross(a, b)), y = Vector3.Dot(d, Vector3.Cross(b, c)), z = Vector3.Dot(d, Vector3.Cross(c, a));
                if ((x > 0 && y > 0 && z > 0 || x < 0 && y < 0 && z < 0) && Vector3.Dot(a, d) > 0) hits++;
            }
            all++;
            if (hits > 0) covered++;
            if (hits > 1) twice++;
        }
        Assert.True(covered > 0.985f * all, $"{covered} of {all}");
        Assert.True(twice < 0.03f * all, $"{twice} of {all} twice");
    }

    [Fact]
    public void Sweeping_cracks_the_walls_faster_than_standing_still()
    {
        float Share(Func<float, BodyInput> body)
        {
            var cracks = new Cracks();
            Run(8, body, h => cracks.Update(h, Music, 1, Dt));
            return cracks.Share;
        }
        float still = Share(_ => Hands(null, null)), sweeping = Share(t => Hands(new Vector2(-1.5f + 1.2f * MathF.Sin(2.5f * t), 1.2f), new Vector2(1.5f + 1.2f * MathF.Sin(2 * t), 1.4f)));
        Assert.InRange(still, 0.03f, 0.6f);
        Assert.True(sweeping > still + 0.1f, $"{still} still, {sweeping} sweeping");
    }

    [Fact]
    public void Cracks_grow_where_the_hand_is()
    {
        var cracks = new Cracks();
        var hand = Vector3.Normalize(Map.Place(1.2f, 1.4f) - Room.Eye);
        cracks.Strike(hand, 1);
        Run(0.25f, _ => Hands(null, null), h => cracks.Update(h, Music, 1, Dt));
        Assert.True(cracks.Count > 10);
        int near = cracks.Pieces.Take(cracks.Count).Count(p => Vector3.Dot(Vector3.Normalize(p.To), hand) > 0.7f);
        Assert.True(near > 0.8f * cracks.Count, $"{near} of {cracks.Count}");
    }

    [Fact]
    public void Shattering_starts_at_the_front_clears_the_cracks_and_ends()
    {
        var cracks = new Cracks();
        Run(2, _ => Hands(null, null), h => cracks.Update(h, Music, 1, Dt));
        cracks.Shatter(0.5f);
        Assert.True(cracks.Flying);
        Assert.Equal(0, cracks.Count);
        var front = cracks.Shards.OrderByDescending(s => Vector3.Normalize(s.Middle).Z).ToArray();
        Assert.True(front[0].Age > front[^1].Age + 0.2f);
        Assert.InRange(front[^1].Age, -0.4f, 0);
        Run(2, _ => Hands(null, new Vector2(1, 1)), h => { cracks.Update(h, Music, 1, Dt); cracks.Strike(Vector3.UnitZ, 1); Assert.Equal(0, cracks.Count); });
        Run(Cracks.ShardLife - 1.4f, _ => Hands(null, null), h => cracks.Update(h, Music, 0, Dt));
        Assert.False(cracks.Flying);
        // Nothing cracks while there is no wall, and afterwards it can all happen again.
        Run(2, _ => Hands(null, null), h => cracks.Update(h, Music, 1, Dt));
        Assert.True(cracks.Count > 0);
    }

    // ---- Lightning

    [Fact]
    public void A_quick_downward_sweep_strikes_once_where_it_goes()
    {
        var lightning = new Lightning(Map);
        var hits = new List<Vector3>();
        // Up slowly, and down 1.6 m in a fifth of a second.
        Run(3, t => Hands(null, new Vector2(1, t < 2 ? 0.4f + 0.8f * t : Math.Max(0.4f, 2 - 8 * (t - 2)))),
            h => lightning.Update(h, Music, 1, Dt, (d, strength) => { hits.Add(d); Assert.InRange(strength, 0, 1); }));
        Assert.Single(hits);
        var place = Map.Find(hits[0]);
        Assert.Equal(1, place.X, 0.2f);
        Assert.InRange(place.Y, 0, 1.6f);
    }

    [Fact]
    public void Lowering_a_hand_calmly_or_throwing_it_up_does_not_strike()
    {
        var lightning = new Lightning(Map);
        Run(4, t => Hands(null, new Vector2(1, t < 1 ? 0.4f + 1.6f * Maths.Smooth(t * 4) : Math.Max(0.4f, 2 - 1.2f * (t - 1)))), h => lightning.Update(h, Music, 1, Dt, null));
        Assert.Equal(0, lightning.Struck);
    }

    [Fact]
    public void The_arc_joins_the_hands_and_goes_when_they_do()
    {
        var lightning = new Lightning(Map);
        Run(1, _ => Hands(new Vector2(-1.5f, 1), new Vector2(1.4f, 1.5f)), h => lightning.Update(h, Music, 1, Dt, null));
        var arc = lightning.All[0];
        Assert.True(arc.Bright > 0.3f);
        Assert.Equal(-1.5f, Map.Find(arc.From).X, 0.1f);
        Assert.Equal(1.4f, Map.Find(arc.To).X, 0.1f);
        Run(0.5f, _ => Hands(null, null), h => lightning.Update(h, Music, 1, Dt, null));
        Assert.False(lightning.Visible);
    }

    // ---- Flames

    [Fact]
    public void Flames_climb_to_a_raised_hand_and_only_there()
    {
        var fire = new WallFire(Map);
        Run(1, _ => Hands(null, new Vector2(1, 2)), h => fire.Update(h, Music, 1, Dt));
        float At(float s) => fire.Heights[(int)MathF.Round((s < 0 ? s + 16 : s) / 16 * WallFire.Columns) % WallFire.Columns];
        Assert.InRange(At(1), 1.9f, 2.6f);
        Assert.InRange(At(-2), 0.1f, 0.6f);
        Run(4, _ => Hands(null, null), h => fire.Update(h, Music, 0, Dt));
        Assert.False(fire.Visible);
    }

    [Fact]
    public void A_sideways_sweep_sends_a_wave_round_the_room()
    {
        var fire = new WallFire(Map);
        float highest = 0;
        Run(1.6f, t => Hands(null, new Vector2(Math.Min(1.5f, -1 + 6 * t), 1.2f)), h =>
        {
            fire.Update(h, Music, 1, Dt);
            highest = Math.Max(highest, fire.Heights[(int)(5 / 16f * WallFire.Columns)]); // well past where the hand stops
        });
        Assert.Equal(1, fire.Waves);
        Assert.True(highest > 0.9f, $"{highest}");
    }

    // ---- Wings and fire

    private static AvatarShape Body(float wrists)
    {
        var body = new AvatarShape();
        Array.Fill(body.Strengths, 1);
        void Put(Joint j, float x, float y) => body.Places[(int)j] = new Vector2(x, y);
        Put(Joint.LeftShoulder, -0.19f, 1.42f); Put(Joint.RightShoulder, 0.19f, 1.42f);
        Put(Joint.LeftHip, -0.12f, 0.9f); Put(Joint.RightHip, 0.12f, 0.9f);
        Put(Joint.LeftWrist, -0.5f, wrists); Put(Joint.RightWrist, 0.5f, wrists);
        return body;
    }

    [Fact]
    public void Wings_open_with_the_arms_and_point_outwards()
    {
        var wings = new Wings();
        for (float t = 0; t < 3; t += Dt) wings.Update(Body(0.85f), Music, 1, Dt);
        float folded = wings.Open(true), narrow = wings.All.Max(f => f.Root.X + f.Along.X * f.Length);
        for (float t = 0; t < 2; t += Dt) wings.Update(Body(1.9f), Music, 1, Dt);
        float wide = wings.All.Max(f => f.Root.X + f.Along.X * f.Length);
        Assert.True(wings.Open(true) > folded + 0.5f && wide > narrow + 0.4f, $"{folded} to {wings.Open(true)}, {narrow} m to {wide} m");
        // A mirror image, apart from small differences.
        Assert.Equal(-wide, wings.All.Min(f => f.Root.X + f.Along.X * f.Length), 0.15f);
        for (float t = 0; t < 2; t += Dt) wings.Update(Body(1.9f), Music, 0, Dt);
        Assert.False(wings.Visible);
    }

    [Fact]
    public void The_music_lights_the_avatar_at_its_changes_and_the_person_can_differ()
    {
        var fire = new AvatarFire();
        fire.Follow(false);
        Assert.False(fire.Alight);
        fire.Follow(true);
        Assert.True(fire.Alight);
        fire.Toggle(); // put out by hand
        fire.Follow(true);
        Assert.False(fire.Alight);
        fire.Follow(false);
        fire.Toggle(); // lit by hand
        fire.Follow(false);
        Assert.True(fire.Alight);
        fire.Follow(true);
        Assert.True(fire.Alight);
    }

    [Fact]
    public void Nothing_runs_away_in_slow_or_missing_frames()
    {
        var cracks = new Cracks(); var wings = new Wings(); var fire = new WallFire(Map); var lightning = new Lightning(Map); var embers = new Embers();
        var hands = new WallHands(Map);
        var random = new Random(4);
        for (int i = 0; i < 1500; i++)
        {
            float dt = i % 50 == 0 ? 0 : 0.1f * (float)random.NextDouble();
            hands.Update(random.Next(12) == 0 ? Hands(null, null) : Hands(new Vector2(16 * (float)random.NextDouble(), 4 * (float)random.NextDouble()), new Vector2(2 * MathF.Sin(i * 0.3f), 2)), dt);
            if (i % 200 == 199) cracks.Shatter(1);
            cracks.Update(hands, Music, 1, dt); wings.Update(Body(0.8f + (float)random.NextDouble()), Music, 1, dt); fire.Update(hands, Music, 1, dt); embers.Update(hands, Music, dt);
            lightning.Update(hands, Music, 1, dt, cracks.Strike);
            Assert.All(fire.Heights, h => Assert.InRange(h, 0, 4.5f));
            Assert.All(wings.All, f => Assert.True(f.Length is >= 0 and < 1.5f && float.IsFinite(f.Root.X + f.Along.Y)));
            Assert.True(float.IsFinite(embers.Turned + embers.Risen + embers.Rise));
            Assert.All(cracks.Pieces.Take(cracks.Count), p => Assert.True(float.IsFinite(p.From.X + p.To.Y + p.Heat)));
        }
    }

    private static float Apart(float a, float b) => MathF.Abs(a - b - MathF.Round(a - b));
}
