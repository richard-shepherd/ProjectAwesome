using System.Numerics;
using System.Text.Json;
using ProjectAwesome.Core;
using Xunit;

public class RoomEffectTests
{
    private const float Dt = 1 / 60f;
    private static readonly Room Room = new(4, 4, 2.4f, 1.6f);
    private static readonly WallMap Map = new(Room);
    private static readonly MusicState Music = new() { Intensity = 0.8f, BeatSeconds = 0.48f, PetalHue = 0.93f, PetalAccentHue = 0.99f };

    private static Track Load() => JsonSerializer.Deserialize<Track>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "tracks", "i-feel-love.json")),
        new JsonSerializerOptions { IncludeFields = true })!;

    /// <summary>A right hand over a place on the walls.</summary>
    private static BodyInput Hand(float s, float h, float reach = 1)
    {
        var d = Vector3.Normalize(Map.Place(s, h) - Room.Eye);
        return new BodyInput { Pointing = d, Right = new HandPoint { Pointing = d, Brush = d, Sure = 1, Reach = reach } };
    }

    private sealed class Scene
    {
        public readonly WallHands Hands = new(Map);
        public readonly Garden Garden = new(Map);
        public readonly Fireworks Fireworks = new(Map);
        public readonly Fireflies Flies = new(Map);
        public readonly AirField Air = new();
        public MusicState Music = RoomEffectTests.Music;
        public float Paint = 1, Throwing, FliesOut;

        public void Run(float seconds, Func<float, BodyInput> body, Action? each = null, float dt = Dt)
        {
            for (float t = 0; t < seconds; t += dt)
            {
                Music.Beat += dt / Music.BeatSeconds;
                Hands.Update(body(t), dt);
                Garden.Update(Hands, Music, Paint, Air, dt);
                foreach (var p in Garden.Popped) Fireworks.Pop(p);
                Fireworks.Update(Hands, Music, Throwing, dt);
                Flies.Update(Hands, Music, FliesOut, Paint, dt);
                each?.Invoke();
            }
        }

        public PlantLook[] Plants => Garden.Looks.Take(Garden.Count).ToArray();
    }

    [Fact]
    public void Walls_and_ceiling_unfold_and_fold_back()
    {
        for (float s = -7.95f; s < 8; s += 0.13f)
            for (float h = 0; h < 4.2f; h += 0.17f)
            {
                var place = Map.Place(s, h);
                var back = Map.Find(place - Room.Eye);
                Assert.True(MathF.Abs(Map.Across(s, back.X)) < 0.01f && MathF.Abs(h - back.Y) < 0.01f, $"{s}, {h} came back as {back}");
                // Neighbours stay neighbours, at the corners and round the back too.
                Assert.True(Vector3.Distance(place, Map.Place(s + 0.02f, h)) < 0.03f && Vector3.Distance(place, Map.Place(s, h + 0.02f)) < 0.035f, $"torn at {s}, {h}");
            }
        Assert.Equal(0, Map.Find(new Vector3(0, -1, 0.1f)).Y);
        Assert.InRange(Map.Find(Vector3.UnitY).Y, 4.3f, 4.41f);
    }

    [Fact]
    public void A_low_sweep_plants_flowers_and_a_slow_one_plants_larger_ones()
    {
        Scene slow = new(), fast = new();
        slow.Run(5, t => Hand(-1 + 0.4f * t, 0.3f));
        fast.Run(0.5f, t => Hand(-1 + 4 * t, 0.3f));
        Assert.InRange(slow.Garden.Count, 12, 30);
        Assert.InRange(fast.Garden.Count, 7, 24);
        Assert.True(slow.Plants.Average(p => p.Size) > 1.3f * fast.Plants.Average(p => p.Size));
        Assert.All(slow.Plants, p => Assert.InRange(p.S, -1.2f, 1.2f));
    }

    [Theory]
    [InlineData(0.3f, 0, "hanging")]
    [InlineData(1.5f, 1, "high")]
    public void A_hanging_hand_or_a_high_sweep_plants_nothing(float height, float reach, string which)
    {
        var s = new Scene();
        s.Run(3, t => Hand(MathF.Sin(2 * t), height, reach));
        Assert.True(s.Garden.Count == 0, which);
    }

    [Fact]
    public void Nothing_is_planted_unless_painting_is_on()
    {
        var s = new Scene { Paint = 0 };
        s.Run(3, t => Hand(MathF.Sin(2 * t), 0.3f));
        Assert.Equal(0, s.Garden.Count);
    }

    [Fact]
    public void Flowers_climb_after_the_hand_and_faster_goes_higher()
    {
        float Tallest(float seconds, float top)
        {
            var s = new Scene();
            s.Run(4, t => Hand(-0.4f + 0.2f * t, 0.3f));
            float before = s.Plants.Max(p => p.Length);
            s.Run(seconds, t => Hand(0, 0.3f + (top - 0.3f) * t / seconds));
            s.Run(3, _ => Hand(0, top));
            Assert.True(s.Plants.Max(p => p.Length) > before + 0.4f);
            return s.Plants.Max(p => p.Foot + p.Length);
        }
        float gentle = Tallest(2.5f, 1.6f), quick = Tallest(0.35f, 1.6f);
        Assert.InRange(gentle, 1.3f, 1.95f);
        Assert.True(quick > gentle + 0.3f, $"{quick} after a quick sweep and {gentle} after a gentle one");
        Assert.True(Tallest(0.4f, 2.6f) > 2.7f, "over the ceiling");
    }

    [Fact]
    public void Only_flowers_near_the_hand_climb()
    {
        var s = new Scene();
        s.Run(5, t => Hand(-1.5f + 0.6f * t, 0.3f));
        s.Run(0.2f, _ => default);
        s.Run(0.8f, t => Hand(1.2f, 0.3f + 2 * t));
        s.Run(2, _ => default);
        Assert.True(s.Plants.Where(p => p.S > 1).Max(p => p.Length) > 1);
        Assert.True(s.Plants.Where(p => p.S < 0.5f).Max(p => p.Length) < 0.8f);
    }

    [Fact]
    public void The_garden_never_overflows_and_the_surge_is_higher_when_it_is_full()
    {
        Scene few = new(), many = new();
        few.Garden.Seed(10, Music, 1);
        many.Garden.Seed(Garden.Most + 100, Music, 1);
        many.Run(20, t => Hand(1.9f * MathF.Sin(3 * t), 0.2f + 0.2f * MathF.Sin(t)));
        few.Run(6, _ => default);
        Assert.InRange(many.Garden.Count, 200, Garden.Most);
        float a = few.Plants.Average(p => p.Length), b = many.Plants.Average(p => p.Length);
        few.Garden.Surge(); many.Garden.Surge();
        few.Run(3, _ => default); many.Run(3, _ => default);
        Assert.True(few.Plants.Average(p => p.Length) > a + 0.2f);
        Assert.True(many.Plants.Average(p => p.Length) - b > 1.5f * (few.Plants.Average(p => p.Length) - a));
        Assert.All(many.Plants, p => Assert.InRange(p.Length, 0, 3.91f));
    }

    [Fact]
    public void Erupting_turns_every_flower_into_a_firework_from_the_front_outwards()
    {
        var s = new Scene();
        s.Garden.Seed(80, Music, 1);
        s.Run(3, _ => default);
        s.Garden.Erupt();
        s.Run(0.3f, _ => default);
        Assert.InRange(s.Garden.Count, 1, 79);
        Assert.All(s.Plants, p => Assert.True(MathF.Abs(p.S) > 0.7f));
        Assert.True(s.Fireworks.Visible);
        s.Run(2, _ => default);
        Assert.Equal(0, s.Garden.Count);
        s.Run(4, _ => default);
        Assert.False(s.Fireworks.Visible);
    }

    [Fact]
    public void A_throw_launches_one_firework_that_bursts_on_a_half_beat_where_the_hand_went()
    {
        var s = new Scene { Paint = 0, Throwing = 1 };
        s.Run(0.5f, _ => Hand(0.5f, 0.6f));
        double? burst = null;
        s.Run(0.3f, t => Hand(0.5f, 0.6f + 1.5f * Maths.Smooth(t / 0.3f)), Look);
        s.Run(1.2f, t => Hand(0.5f, 2.1f - t), Look);
        void Look() { if (burst == null && s.Fireworks.All.Any(b => b.Life > 0 && b.Age >= 0)) burst = s.Music.Beat; }
        Assert.Equal(1, s.Fireworks.Launched);
        Assert.NotNull(burst);
        double off = Math.Abs(burst!.Value * 2 - Math.Round(burst.Value * 2)) / 2 * Music.BeatSeconds;
        Assert.True(off < 0.02, $"{off} s from a half beat");
        var place = Map.Find(s.Fireworks.All.First(b => b.Life > 0).Place - Room.Eye);
        Assert.True(MathF.Abs(place.X - 0.5f) < 0.2f && place.Y > 1.6f, $"burst at {place}");
    }

    [Fact]
    public void Gentle_movement_and_sideways_sweeps_throw_nothing()
    {
        var s = new Scene { Throwing = 1 };
        s.Run(4, t => Hand(1.5f * MathF.Sin(4 * t), 1 + 0.5f * MathF.Sin(2 * t)));
        Assert.Equal(0, s.Fireworks.Launched);
    }

    [Fact]
    public void Fireflies_gather_round_a_calm_hand_and_scatter_from_a_quick_one()
    {
        var s = new Scene { FliesOut = 1, Paint = 0 };
        int Near() => s.Flies.Glows.Count(g => g.Size > 0 && Vector3.Distance(Vector3.Normalize(g.Place - Room.Eye), Vector3.Normalize(Map.Place(0.8f, 1.7f) - Room.Eye)) < 0.35f);
        s.Run(3, _ => default);
        int before = Near();
        s.Run(6, _ => Hand(0.8f, 1.7f));
        int gathered = Near();
        s.Run(1.5f, t => Hand(0.8f + 0.5f * MathF.Sin(12 * t), 1.7f));
        Assert.True(gathered > before + 15, $"{before} before and {gathered} after");
        Assert.True(Near() < 0.6f * gathered, $"{gathered} gathered and {Near()} stayed");
    }

    [Theory]
    [InlineData(1 / 15f)]
    [InlineData(1 / 200f)]
    public void Wild_hands_never_break_anything(float dt)
    {
        var s = new Scene { Throwing = 1, FliesOut = 1 };
        s.Run(8, t => Hand(7 * MathF.Sin(5 * t), 2 + 2 * MathF.Sin(9 * t)), () =>
        {
            foreach (var p in s.Plants)
                if (!(float.IsFinite(p.Lean) && MathF.Abs(p.Lean) <= 0.8f && p.Length is >= 0 and <= 3.91f && p.Open is >= 0 and <= 1)) Assert.Fail("a flower went wrong");
            foreach (var g in s.Flies.Glows) if (!float.IsFinite(g.Place.X + g.Place.Y + g.Place.Z)) Assert.Fail("a firefly went wrong");
            foreach (var b in s.Fireworks.All) if (!float.IsFinite(b.Place.X + b.Age)) Assert.Fail("a firework went wrong");
        }, dt);
    }

    [Fact]
    public void The_beams_open_with_the_hands_and_stay_ahead_of_the_person()
    {
        var fan = new BeamFan();
        void Hold(float spread, Vector3 pointing) { for (int i = 0; i < 120; i++) fan.Update(new BodyInput { Pointing = pointing, Spread = spread }, Dt); }
        Hold(0, Vector3.UnitZ);
        float narrow = fan.Spread;
        Hold(1, Vector3.Normalize(new Vector3(1, 0.5f, -2)));
        Assert.True(narrow < 0.6f && fan.Spread > 6);
        Assert.True(fan.Source.Z > 1 && fan.Source.X > 1);
    }

    [Fact]
    public void The_plan_follows_the_song_and_the_person_can_overrule_it_until_it_next_changes()
    {
        var track = Load();
        var timeline = new TrackTimeline(track);
        var plan = new SceneDirector(track);
        var reached = new List<string>();
        void Play(float from, float to) { for (float t = from; t < to; t += Dt) plan.Update(timeline.At(t), false, Dt, m => reached.Add(m.what)); }

        Play(190, 210);
        Assert.True(plan.Paint.Level == 1 && plan.Figure.Level == 0 && !plan.Fireworks.On);
        plan.Paint.Toggle();
        Play(210, 215);
        Assert.True(plan.Paint.Level == 0 && plan.Figure.Level == 1 && plan.Paint.ByHand);
        plan.Paint.Toggle();
        Play(215, 256);
        Assert.False(plan.Paint.On || plan.Paint.ByHand);
        Assert.Equal(1, plan.Figure.Level);
        Play(256, 303);
        Assert.Equal(new[] { "seed", "surge", "erupt" }, reached);
    }

    [Fact]
    public void Turning_a_wheel_with_one_hand_low_is_not_painting()
    {
        var hands = new WallHands(Map);
        BodyInput Both(float left, float right) => new() { Left = Hand(-1, left).Right, Right = Hand(1, right).Right };
        hands.Update(Both(0.3f, 0.4f), Dt);
        Assert.True(hands.Low);
        hands.Update(Both(0.3f, 1.8f), Dt);
        Assert.False(hands.Low);
        hands.Update(new BodyInput { Left = Hand(-1, 1.8f, 0).Right, Right = Hand(1, 0.3f).Right }, Dt);
        Assert.True(hands.Low); // the other one is only hanging
    }

    [Fact]
    public void In_free_mode_the_music_changes_nothing_and_low_hands_paint()
    {
        var track = Load();
        var timeline = new TrackTimeline(track);
        var plan = new SceneDirector(track) { Free = true };
        int reached = 0;
        void Play(float from, float to, bool low) { for (float t = from; t < to; t += Dt) plan.Update(timeline.At(t), low, Dt, _ => reached++); }
        Play(195, 200, false);
        Assert.True(plan.Paint.On && plan.Fireworks.On && plan.Figure.Level == 1);
        Play(200, 202, true);
        Assert.Equal(0, plan.Figure.Level);
        Play(202, 204, false);
        Assert.Equal(0, plan.Figure.Level); // still long enough to sweep upwards
        Play(204, 208, false);
        Assert.Equal(1, plan.Figure.Level);
        plan.Fireworks.Toggle();
        Play(208, 304, false);
        Assert.False(plan.Fireworks.On || plan.Wilt);
        Assert.Equal(0, reached);
        plan.Free = false;
        Play(304, 306, false);
        Assert.True(plan.Fireworks.On && !plan.Paint.On);
    }

    [Fact]
    public void Skipping_does_not_set_off_what_was_skipped_and_clears_the_flowers()
    {
        var track = Load();
        var timeline = new TrackTimeline(track);
        var plan = new SceneDirector(track);
        int reached = 0;
        plan.Update(timeline.At(210), false, Dt, _ => reached++);
        plan.Update(timeline.At(240), false, Dt, _ => reached++);
        Assert.False(plan.Wilt);
        plan.Update(timeline.At(20), false, Dt, _ => reached++);
        Assert.True(plan.Wilt);
        plan.Update(timeline.At(20 + Dt), false, Dt, _ => reached++);
        Assert.False(plan.Wilt);
        Assert.Equal(0, reached);
    }

    [Fact]
    public void Big_moments_land_on_beats_and_the_eruption_on_the_word()
    {
        var track = Load();
        var timeline = new TrackTimeline(track);
        foreach (var m in track.moments)
        {
            double beat = timeline.At(m.at).Beat;
            Assert.True(Math.Abs(beat - Math.Round(beat)) < 0.05, $"{m.what} at {m.at} is beat {beat}");
        }
        Assert.Contains(track.petals, p => p.burst == track.moments.Single(m => m.what == "erupt").at);
    }

    [Fact]
    public void A_comfortable_reach_covers_the_wall_from_the_floor_to_the_ceiling()
    {
        var pose = new BodyPose { Found = true, Aspect = 16 / 9f };
        void Put(BodyPart part, float x, float y) => pose.Points[(int)part] = new BodyPoint { Picture = new Vector2((0.9f + 0.15f * x) / pose.Aspect, 0.6f + 0.15f * y), Confidence = 1 };
        HandPoint Reach(float x, float y)
        {
            var hands = new HandBody(pose);
            Put(BodyPart.LeftShoulder, -0.5f, 0); Put(BodyPart.RightShoulder, 0.5f, 0); Put(BodyPart.LeftWrist, -0.65f, -1.5f); Put(BodyPart.RightWrist, x, y);
            BodyInput input = default;
            for (int i = 0; i < 60; i++) input = hands.Read(Dt);
            Assert.Equal(0, input.Left.Reach);
            return input.Right;
        }
        var low = Reach(1.5f, -1.1f);
        Assert.True(low.Reach > 0.9f && Map.Find(low.Brush).Y < 0.6f, $"low: {low.Reach}, {Map.Find(low.Brush)}");
        Assert.True(Map.Find(Reach(0.8f, 1.4f).Brush).Y > 2.4f);
    }
}
