using System.Numerics;
using ProjectAwesome.Core;
using Xunit;

public class HandTests
{
    private const float Dt = 1 / 60f;
    private static readonly MusicState Music = new() { Intensity = 0.5f, Hue = 0.6f };

    /// <summary>A seated person: shoulders 0.2 picture heights wide, with nothing below them in sight.</summary>
    private sealed class Person
    {
        public readonly BodyPose Pose = new() { Found = true, Aspect = 16 / 9f };
        public readonly HandBody Hands;
        public float Width = 0.2f;
        public Vector2 Centre = new(0.9f, 0.6f);
        public Person() { Hands = new HandBody(Pose); }

        public void Put(BodyPart part, Vector2 widths, float confidence = 1)
        {
            var p = Centre + widths * Width;
            Pose.Points[(int)part] = new BodyPoint { Picture = new Vector2(p.X / Pose.Aspect, p.Y), Confidence = confidence };
        }

        /// <summary>Places the hands in shoulder widths from between the shoulders. Null means out of sight.</summary>
        public void Reach(Vector2? left, Vector2? right)
        {
            Put(BodyPart.LeftShoulder, new(-0.5f, 0)); Put(BodyPart.RightShoulder, new(0.5f, 0));
            Put(BodyPart.LeftWrist, left ?? default, left == null ? 0.1f : 1);
            Put(BodyPart.RightWrist, right ?? default, right == null ? 0.1f : 1);
        }

        /// <summary>Runs at 60 frames a second, with a new pose only 15 times a second, as with the real webcam.</summary>
        public List<BodyInput> Run(float seconds, Func<float, (Vector2?, Vector2?)> reach, Action<BodyInput>? each = null)
        {
            var all = new List<BodyInput>();
            for (int i = 0; i < seconds / Dt; i++)
            {
                if (i % 4 == 0) { var (l, r) = reach(i * Dt); Reach(l, r); }
                var input = Hands.Read(Dt);
                each?.Invoke(input);
                all.Add(input);
            }
            return all;
        }
    }

    private static (Vector2?, Vector2?) Wheel(float angle, float gap = 2, Vector2 middle = default)
    {
        var half = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * gap / 2;
        return (middle - half, middle + half);
    }

    [Fact]
    public void Points_where_the_middle_of_the_hands_is()
    {
        var p = new Person();
        var ahead = p.Run(0.5f, _ => Wheel(0, 2, new(0, -0.5f)))[^1].Pointing;
        Assert.True(Vector3.Distance(ahead, Vector3.UnitZ) < 0.01f);
        var right = p.Run(0.5f, _ => Wheel(0, 2, new(1, -0.5f)))[^1].Pointing;
        Assert.True(right.X > 0.4f);
        var up = p.Run(0.5f, _ => Wheel(0, 2, new(0, 1.5f)))[^1].Pointing;
        Assert.True(up.Y > 0.4f && MathF.Abs(up.X) < 0.01f);
        Assert.Equal(1, up.Length(), 3);
    }

    [Fact]
    public void Gap_between_hands_sets_the_spread()
    {
        var p = new Person();
        Assert.True(p.Run(0.5f, _ => Wheel(0, 0.3f))[^1].Spread < 0.02f);
        Assert.InRange(p.Run(0.5f, _ => Wheel(0, 1.9f))[^1].Spread, 0.45f, 0.55f);
        Assert.True(p.Run(0.5f, _ => Wheel(0, 4))[^1].Spread > 0.98f);
    }

    [Fact]
    public void Distance_from_the_camera_makes_no_difference()
    {
        Person near = new() { Width = 0.3f }, far = new() { Width = 0.08f, Centre = new(0.5f, 0.7f) };
        var a = near.Run(0.5f, _ => Wheel(0.3f, 2, new(0.6f, 0.4f)))[^1];
        var b = far.Run(0.5f, _ => Wheel(0.3f, 2, new(0.6f, 0.4f)))[^1];
        Assert.True(Vector3.Distance(a.Pointing, b.Pointing) < 0.001f);
        Assert.Equal(a.Spread, b.Spread, 3);
    }

    [Fact]
    public void Turning_the_hands_right_round_adds_up_to_one_turn()
    {
        var p = new Person();
        p.Run(0.5f, _ => Wheel(0));
        float turned = p.Run(2.5f, t => Wheel(MathF.Min(t / 2, 1) * 2 * MathF.PI)).Sum(i => i.Turned);
        Assert.Equal(2 * MathF.PI, turned, 1);
    }

    [Fact]
    public void Hands_close_together_do_not_turn()
    {
        var p = new Person();
        var random = new Random(1);
        Assert.All(p.Run(2, _ => Wheel(random.NextSingle() * 6, 0.3f)), i => Assert.Equal(0, i.Turned));
    }

    [Fact]
    public void Losing_and_finding_a_hand_moves_smoothly()
    {
        var p = new Person();
        Vector2 l = new(-1, 0), r = new(1, 0);
        var all = p.Run(3, t => (t is > 1 and < 2 ? null : l, r));
        Assert.Equal(2, p.Hands.Hands);
        Assert.True(all[110].Pointing.X > 0.5f); // follows the one hand
        Assert.True(MathF.Abs(all[^1].Pointing.X) < 0.01f);
        for (int i = 1; i < all.Count; i++) Assert.True(Vector3.Distance(all[i - 1].Pointing, all[i].Pointing) < 0.1f);
        Assert.All(all, i => Assert.True(MathF.Abs(i.Turned) < 0.01f));
    }

    [Fact]
    public void Nobody_in_sight_leaves_everything_where_it_was()
    {
        var p = new Person();
        var before = p.Run(0.5f, _ => Wheel(0, 2, new(1, 0)))[^1];
        p.Pose.Found = false;
        for (int i = 0; i < 60; i++) p.Hands.Read(Dt);
        var after = p.Hands.Read(Dt);
        Assert.Equal(0, p.Hands.Hands);
        Assert.True(Vector3.Distance(before.Pointing, after.Pointing) < 0.01f);
        Assert.True(after.Speed < 0.01f);
    }

    [Fact]
    public void Someone_new_is_measured_afresh()
    {
        var p = new Person { Width = 0.35f };
        p.Run(1, _ => Wheel(0, 1.9f));
        p.Pose.Found = false;
        for (int i = 0; i < 90; i++) p.Hands.Read(Dt);
        p.Pose.Found = true; p.Width = 0.1f;
        Assert.InRange(p.Run(0.5f, _ => Wheel(0, 1.9f))[^1].Spread, 0.45f, 0.55f);
    }

    [Fact]
    public void Flick_keeps_spinning_and_clockwise_adds_loops()
    {
        var p = new Person();
        var c = new SpirographController();
        void Drive(BodyInput i) => c.Update(i, Music, Dt);
        p.Run(1, _ => Wheel(0), Drive);
        float loops = c.State.Loops;
        // A quarter turn clockwise in 0.3 s, then still.
        p.Run(0.7f, t => Wheel(-MathF.Min(t / 0.3f, 1) * MathF.PI / 2), Drive);
        Assert.InRange(c.State.Loops - loops, 3, 6);
        Assert.True(c.State.Spin < -1.5f, $"spin {c.State.Spin}");
    }

    [Fact]
    public void Still_hands_with_a_little_jitter_leave_the_figure_calm()
    {
        var p = new Person();
        var c = new SpirographController();
        var random = new Random(2);
        Vector2 Shake() => new(random.NextSingle() * 0.04f - 0.02f, random.NextSingle() * 0.04f - 0.02f);
        p.Run(4, _ => (new Vector2(-1, 0) + Shake(), new Vector2(1, 0) + Shake()), i => c.Update(i, Music, Dt));
        Assert.True(c.State.Energy < 0.15f, $"energy {c.State.Energy}");
        Assert.InRange(MathF.Abs(c.State.Spin), 0, 0.4f);
        Assert.InRange(c.State.Loops, 4.8f, 5.2f);
    }

    [Fact]
    public void Pulling_the_hands_apart_gives_energy_although_the_middle_is_still()
    {
        var p = new Person();
        var c = new SpirographController();
        p.Run(2, t => Wheel(0, 2 + 1.2f * MathF.Sin(t * 8)), i => c.Update(i, Music, Dt));
        Assert.True(c.State.Energy > 0.5f, $"energy {c.State.Energy}");
    }

    private sealed class FixedBody : IBodySource
    {
        public BodyInput Input = new() { Pointing = new Vector3(-0.8f, 0, 0.6f), Spread = 0.2f };
        public BodyInput Read(float dt) => Input;
    }

    [Fact]
    public void Mouse_takes_over_while_used_and_then_hands_it_back()
    {
        var p = new Person();
        bool used = false;
        var both = new HandsOrMouse(p.Hands, new FixedBody(), () => used);
        BodyInput now = default;
        void Go(float seconds)
        {
            for (int i = 0; i < seconds / Dt; i++)
            {
                var next = both.Read(Dt);
                if (now.Pointing != default) Assert.True(Vector3.Distance(now.Pointing, next.Pointing) < 0.2f);
                now = next;
            }
        }
        Go(0.5f);
        Assert.False(both.ByHand); // nobody in sight yet
        var (l, r) = Wheel(0, 2, new(1, 0)); p.Reach(l, r);
        Go(1); Assert.True(both.ByHand && now.Pointing.X > 0.4f);
        used = true; Go(1); Assert.True(!both.ByHand && now.Pointing.X < -0.75f);
        used = false; Go(1); Assert.False(both.ByHand);
        Go(1.5f); Assert.True(both.ByHand && now.Pointing.X > 0.4f);
        p.Pose.Found = false; Go(1); Assert.True(both.ByHand && now.Pointing.X > 0.4f); // stays where it was left
    }
}
