using System.Numerics;
using ProjectAwesome.Core;
using Xunit;

public class HairTests
{
    private static readonly Vector2 Rest = new(0, 1.66f);
    private const int Tip = AvatarHair.Nodes - 1;

    private static AvatarShape Shape(Vector2 head)
    {
        var s = new AvatarShape();
        Array.Fill(s.Strengths, 1);
        s.Places[(int)Joint.LeftShoulder] = new(-0.185f, 1.42f);
        s.Places[(int)Joint.RightShoulder] = new(0.185f, 1.42f);
        s.Places[(int)Joint.Head] = head;
        return s;
    }

    private static AvatarHair Move(Func<float, Vector2> head, float seconds, float dt = 1 / 60f, Action<AvatarHair, float>? each = null)
    {
        var hair = new AvatarHair();
        for (int i = 0; i < seconds / dt; i++) { hair.Update(Shape(head(i * dt)), 0, dt); each?.Invoke(hair, i * dt); }
        return hair;
    }

    private static Vector2 Circling(float t) => Rest + new Vector2(0.15f * MathF.Sin(t * 7.5f), -0.13f + 0.13f * MathF.Cos(t * 7.5f));
    private static float AverageTip(AvatarHair h, Func<Vector3, float> of) => Enumerable.Range(0, AvatarHair.Strands).Average(k => of(h.Place(k, Tip)));

    [Fact]
    public void Lifts_from_the_scalp_and_then_hangs_to_the_shoulders()
    {
        var hair = Move(_ => Rest, 3);
        for (int k = 0; k < AvatarHair.Strands; k++)
        {
            Assert.True(hair.Place(k, 1).Y > hair.Place(k, 0).Y, $"strand {k} is limp at the root");
            Assert.True(hair.Place(k, Tip).Y < Rest.Y - 0.05f, $"strand {k} does not hang");
            for (int i = 0; i <= Tip; i++) Assert.True(hair.Liveliness(k, i) < 0.1f, $"strand {k} node {i} twitches by {hair.Liveliness(k, i)} at {hair.Place(k, i)}");
        }
        Assert.InRange(AverageTip(hair, p => p.Y), 1.25f, 1.5f);
        Assert.InRange(AverageTip(hair, p => p.X), -0.05f, 0.05f);
    }

    [Fact]
    public void Does_not_hang_over_the_face()
    {
        var hair = Move(_ => Rest, 3);
        for (int k = 0; k < AvatarHair.Strands; k++)
            for (int i = 0; i <= Tip; i++)
            {
                var p = hair.Place(k, i);
                Assert.False(p.Z < 0.02f && MathF.Abs(p.X) < 0.06f && p.Y < Rest.Y + 0.05f && p.Y > Rest.Y - 0.13f, $"strand {k}");
            }
    }

    [Fact]
    public void Swings_on_after_the_head_stops()
    {
        float furthest = 0;
        Move(t => Rest + new Vector2(0.25f * Math.Clamp(t - 1, 0, 0.2f) / 0.2f, 0), 2.2f, each: (h, t) =>
        {
            if (t > 1.2f) furthest = MathF.Max(furthest, AverageTip(h, p => p.X) - 0.25f);
        });
        Assert.True(furthest > 0.05f, $"only {furthest}");
    }

    [Fact]
    public void Circling_the_head_windmills_it()
    {
        // How far round the head the tips go, in turns.
        float turned = 0, before = 0, highest = -1;
        Move(Circling, 6, each: (h, t) =>
        {
            var head = Circling(t);
            var away = new Vector2(AverageTip(h, p => p.X), AverageTip(h, p => p.Y)) - head;
            float angle = MathF.Atan2(away.X, away.Y) / MathF.Tau;
            if (t > 1) { turned += angle - before - MathF.Round(angle - before); highest = MathF.Max(highest, away.Y); }
            before = angle;
        });
        Assert.True(MathF.Abs(turned) > 4, $"{turned} turns, highest {highest}");
        Assert.True(highest > 0.1f, $"highest {highest}");
    }

    [Theory]
    [InlineData(1 / 20f)]
    [InlineData(1 / 60f)]
    [InlineData(1 / 240f)]
    public void Never_stretches_or_flies_apart(float dt)
    {
        var random = new Random(2);
        var hair = Move(t => Circling(t * 1.6f) + new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * 0.03f, 5, dt, (h, _) =>
        {
            for (int k = 0; k < AvatarHair.Strands; k++)
                for (int i = 1; i <= Tip; i++)
                    Assert.InRange(Vector3.Distance(h.Place(k, i), h.Place(k, i - 1)), 0.03f, 0.046f);
        });
        Assert.True(float.IsFinite(AverageTip(hair, p => p.Y)));
    }

    [Fact]
    public void A_mane_is_longer_blows_to_one_side_and_grows_smoothly()
    {
        var hair = new AvatarHair();
        for (int i = 0; i < 120; i++) hair.Update(Shape(Rest), 0, 1 / 60f);
        float Length() => Enumerable.Range(0, AvatarHair.Strands).Average(k => Enumerable.Range(1, Tip).Sum(i => Vector3.Distance(hair.Place(k, i), hair.Place(k, i - 1))));
        float tip = AverageTip(hair, p => p.X), length = Length();
        for (int i = 0; i < 240; i++)
        {
            var before = hair.Place(3, Tip);
            hair.Mane = MathF.Min(1, i / 54f);
            hair.Update(Shape(Rest), 0, 1 / 60f);
            Assert.True(Vector3.Distance(before, hair.Place(3, Tip)) < 0.05f, $"jumps by {Vector3.Distance(before, hair.Place(3, Tip))} at frame {i}");
        }
        Assert.True(AverageTip(hair, p => p.X) > tip + 0.08f, $"only {AverageTip(hair, p => p.X) - tip} to the side");
        Assert.True(Length() > length + 0.12f, $"only {Length() - length} longer");
        for (int k = 0; k < AvatarHair.Strands; k++)
            for (int i = 0; i <= Tip; i++)
            {
                var p = hair.Place(k, i);
                Assert.False(p.Z < 0.02f && MathF.Abs(p.X) < 0.06f && p.Y < Rest.Y + 0.05f && p.Y > Rest.Y - 0.13f, $"strand {k} hangs over the face");
            }
    }

    [Fact]
    public void Appears_already_hanging()
    {
        var first = Move(_ => Rest, 1 / 60f);
        var later = Move(_ => Rest, 3);
        Assert.InRange(AverageTip(first, p => p.Y) - AverageTip(later, p => p.Y), -0.03f, 0.03f);
    }

    [Fact]
    public void Comes_to_rest_when_the_head_does()
    {
        var before = new Vector3[AvatarHair.Strands];
        Move(t => t < 2 ? Circling(t) : Rest, 10, each: (h, t) =>
        {
            for (int k = 0; k < before.Length; k++)
            {
                if (t > 9) Assert.True(Vector3.Distance(before[k], h.Place(k, Tip)) * 60 < 0.05f, $"strand {k} still moves at {Vector3.Distance(before[k], h.Place(k, Tip)) * 60} m/s");
                before[k] = h.Place(k, Tip);
            }
        });
    }
}
