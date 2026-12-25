using System.Numerics;
using System.Text.Json;
using ProjectAwesome.Core;
using Xunit;

public class KindlingTests
{
    private const float Dt = 1 / 60f, Eye = 1.6f;
    private static readonly WallMap Map = new(new Room(4, 4, 2.4f, Eye));

    private static Track Load(string name = "the-vengeful-one") => JsonSerializer.Deserialize<Track>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "tracks", name + ".json")),
        new JsonSerializerOptions { IncludeFields = true })!;

    private static AvatarShape Body(float aside = 0)
    {
        var s = new AvatarShape();
        void Put(Joint j, float x, float y) { s.Places[(int)j] = new Vector2(x + aside, y); s.Strengths[(int)j] = 1; }
        Put(Joint.Head, 0, 1.65f);
        Put(Joint.LeftShoulder, -0.18f, 1.42f); Put(Joint.RightShoulder, 0.18f, 1.42f); Put(Joint.LeftElbow, -0.4f, 1.2f); Put(Joint.RightElbow, 0.4f, 1.2f);
        Put(Joint.LeftWrist, -0.6f, 1.3f); Put(Joint.RightWrist, 0.6f, 1.3f); Put(Joint.LeftHand, -0.68f, 1.33f); Put(Joint.RightHand, 0.68f, 1.33f);
        Put(Joint.LeftHip, -0.12f, 0.9f); Put(Joint.RightHip, 0.12f, 0.9f); Put(Joint.LeftKnee, -0.13f, 0.5f); Put(Joint.RightKnee, 0.13f, 0.5f);
        Put(Joint.LeftAnkle, -0.14f, 0.1f); Put(Joint.RightAnkle, 0.14f, 0.1f); Put(Joint.LeftFoot, -0.18f, 0.05f); Put(Joint.RightFoot, 0.18f, 0.05f);
        return s;
    }

    private static MusicState At(float left) => new() { FireIn = left, FireOver = 4, Pulse = 0.5f };

    /// <summary>Lets it gather from 4 s before the fire until so many seconds before it, or after it.</summary>
    private static Kindling Until(float left, Action<Kindling>? each = null)
    {
        var k = new Kindling(Eye);
        for (float t = 4 - Dt; t > left; t -= Dt) { k.Update(new WallHands(Map), Body(), At(t), Dt); each?.Invoke(k); }
        return k;
    }

    private static float FromMiddle(Coal c) => new Vector2(c.Place.X, c.Place.Z - AvatarPetals.EyeDistance).Length();

    [Fact]
    public void Sparks_begin_all_round_the_room_and_all_end_on_the_body()
    {
        var early = Until(3.7f);
        Assert.Equal(0, early.Share);
        foreach (var (x, z) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
            Assert.True(early.Coals.Count(c => c.Place.X * x > 0 && c.Place.Z * z > 0) > Kindling.Count / 8);
        var late = Until(0.05f);
        Assert.Equal(1, late.Share, 0.001f);
        Assert.All(late.Coals, c => Assert.True(FromMiddle(c) < 0.8f && c.Place.Y is > -0.05f and < 1.85f && c.Heat > 0.2f));
    }

    [Fact]
    public void They_build_up_steadily_from_the_feet()
    {
        float before = 0;
        Until(0.05f, k => { Assert.InRange(k.Share - before, 0, 0.04f); before = k.Share; });
        var half = Until(1.4f);
        Assert.InRange(half.Share, 0.1f, 0.8f);
        float Landed(Func<float, bool> height) { var there = half.Coals.Where(c => FromMiddle(c) < 0.02f + 0.75f && height(c.Place.Y)); return there.Count(c => c.Tail == c.Place); }
        Assert.True(Landed(y => y < 0.9f) > 3 * Landed(y => y > 1.5f));
    }

    [Fact]
    public void Those_that_have_landed_go_with_the_body()
    {
        var k = Until(0.1f);
        var before = k.Coals.Select(c => c.Place).ToArray();
        // Only the last few are still on their way.
        var landed = Enumerable.Range(0, Kindling.Count).Where(i => k.Coals[i].Tail == k.Coals[i].Place).ToArray();
        Assert.True(landed.Length > 0.9f * Kindling.Count);
        k.Update(new WallHands(Map), Body(0.3f), At(0.08f), Dt);
        foreach (int i in landed) Assert.Equal(before[i].X + 0.3f, k.Coals[i].Place.X, 0.03f);
    }

    [Fact]
    public void They_all_fly_off_when_the_fire_comes_and_are_soon_gone()
    {
        var k = Until(-0.15f);
        Assert.True(k.Visible);
        Assert.True(k.Coals.Average(FromMiddle) > 0.4f);
        for (float t = 0.15f; t < 2; t += Dt) k.Update(new WallHands(Map), Body(), At(-t), Dt);
        Assert.False(k.Visible);
        Assert.True(k.Share < 0.01f);
    }

    [Fact]
    public void Nothing_shows_without_a_cue_or_a_person_or_after_a_jump()
    {
        var k = new Kindling(Eye);
        k.Update(new WallHands(Map), Body(), new MusicState(), Dt);
        Assert.False(k.Visible);
        k.Update(new WallHands(Map), new AvatarShape(), At(1), Dt); // nobody there
        Assert.All(k.Coals, c => Assert.Equal(0, c.Heat));
        // Skipping into the middle draws no streaks across the room, and skipping past the fire does not set them flying.
        k = new Kindling(Eye);
        k.Update(new WallHands(Map), Body(), At(1), Dt);
        Assert.All(k.Coals, c => Assert.Equal(c.Place, c.Tail));
        k.Update(new WallHands(Map), Body(), At(-20), Dt);
        Assert.False(k.Visible);
    }

    [Fact]
    public void A_sweep_of_the_hands_whips_the_whirl_round()
    {
        float Turned(float speed)
        {
            var k = new Kindling(Eye);
            var hands = new WallHands(Map);
            float s = 0, total = 0;
            for (float t = 4 - Dt; t > 2.6f; t -= Dt)
            {
                s += speed * Dt;
                var d = Vector3.Normalize(Map.Place(s, 1.5f) - new Vector3(0, Eye, 0));
                hands.Update(new BodyInput { Pointing = Vector3.UnitZ, Right = new HandPoint { Pointing = d, Brush = d, Sure = 1, Reach = 1 } }, Dt);
                var was = k.Coals.Select(c => c.Place).ToArray();
                k.Update(hands, Body(), At(t), Dt);
                if (t > 3.8f) continue;
                // Between the person and the avatar, sparks should go the way of the hand.
                var near = Enumerable.Range(0, Kindling.Count).Where(i => k.Coals[i].Place.Z < 1.6f).ToArray();
                total += near.Average(i => k.Coals[i].Place.X - was[i].X);
            }
            return total;
        }
        float still = Turned(0);
        Assert.True(Turned(3) > still + 0.5f && Turned(-3) < still - 0.5f);
    }

    [Fact]
    public void The_music_lights_the_fire_exactly_when_the_sparks_have_gathered()
    {
        var track = Load();
        var timeline = new TrackTimeline(track);
        Assert.Equal(new[] { 74.471f, 142.235f, 201.529f }, track.kindles.Select(k => k.fire));
        foreach (var k in track.kindles)
        {
            Assert.Equal(3.882f, k.fire - k.at, 0.002f); // eleven half beats
            Assert.Equal(0, timeline.At(k.fire - 0.02f).Scene.fire);
            Assert.Equal(1, timeline.At(k.fire + 0.001f).Scene.fire);
            Assert.Equal(1, timeline.At(k.fire - 1).FireIn!.Value, 0.001f);
        }
        // The first fire comes by itself.
        Assert.Null(timeline.At(28).FireIn);
        Assert.Null(new TrackTimeline(Load("i-feel-love")).At(200).FireIn);
    }

    [Fact]
    public void A_body_that_already_glows_catches_fire_everywhere_at_once()
    {
        float Feet(bool kindled)
        {
            var fire = new AvatarFire();
            fire.Update(Body(), Dt);
            fire.Follow(true, kindled);
            for (int i = 0; i < 6; i++) fire.Update(Body(), Dt);
            return fire.History[fire.Newest * AvatarShape.JointCount + (int)Joint.LeftFoot].Z;
        }
        Assert.True(Feet(true) > 0.6f && Feet(false) < 0.2f);
    }
}
