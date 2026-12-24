using System.Numerics;
using System.Runtime.InteropServices;
using ProjectAwesome.Core;
using Xunit;

public class PetalTests
{
    private const float Dt = 1 / 60f;

    /// <summary>Someone standing with their arms out, whose right arm can be waved up and down.</summary>
    private sealed class Dancer
    {
        public readonly AvatarShape Shape = new();
        public readonly AvatarHair Hair = new();
        public readonly AvatarPetals Petals = new();
        public readonly Petal[] Drawn;
        public PetalWish Wish = PetalWish.Full;

        public Dancer()
        {
            Drawn = new Petal[Petals.Count];
            Array.Fill(Shape.Strengths, 1);
            Put(Joint.Head, 0, 1.66f);
            Both(Joint.LeftShoulder, 0.185f, 1.42f); Both(Joint.LeftElbow, 0.45f, 1.42f); Both(Joint.LeftWrist, 0.7f, 1.42f); Both(Joint.LeftHand, 0.8f, 1.42f);
            Both(Joint.LeftHip, 0.11f, 0.9f); Both(Joint.LeftKnee, 0.12f, 0.5f); Both(Joint.LeftAnkle, 0.12f, 0.09f); Both(Joint.LeftFoot, 0.16f, 0.04f);
        }

        private void Put(Joint j, float x, float y) => Shape.Places[(int)j] = new Vector2(x, y);
        private void Both(Joint left, float x, float y) { Put(left, -x, y); Put(left + 1, x, y); }

        /// <param name="wave">How fast the right hand goes at most, in metres a second.</param>
        public void Run(float seconds, float wave = 0, float dt = Dt, Action? each = null)
        {
            for (float t = 0; t < seconds; t += dt)
            {
                float lift = wave / 6 * MathF.Sin(6 * t), lively = Math.Clamp(wave / 2.4f, 0, 1);
                Put(Joint.RightElbow, 0.45f, 1.42f + 0.4f * lift); Put(Joint.RightWrist, 0.7f, 1.42f + 0.85f * lift); Put(Joint.RightHand, 0.8f, 1.42f + lift);
                Shape.Energies[(int)Joint.RightElbow] = 0.4f * lively;
                Shape.Energies[(int)Joint.RightWrist] = Shape.Energies[(int)Joint.RightHand] = lively;
                Hair.Update(Shape, 0, dt);
                Petals.Update(Shape, Hair, new AvatarMood { Energy = wave > 0 ? 0.5f : 0 }, Wish, dt);
                Petals.CopyTo(Drawn);
                each?.Invoke();
            }
        }

        /// <summary>How many petals lie along the forearm and hand on one side.</summary>
        public int OnArm(Joint wrist)
        {
            Vector2 from = Shape.Places[(int)wrist - 2], to = Shape.Places[(int)wrist + 2];
            return Drawn.Count(p => p.Loose < 0.5f && FromLine(new Vector2(p.Place.X, p.Place.Y), from, to) < 0.16f); // room for those that float off the arm
        }

        private static float FromLine(Vector2 p, Vector2 a, Vector2 b)
        {
            float t = Math.Clamp(Vector2.Dot(p - a, b - a) / (b - a).LengthSquared(), 0, 1);
            return Vector2.Distance(p, a + (b - a) * t);
        }
    }

    [Fact]
    public void Matches_what_the_shader_reads() => Assert.Equal(72, Marshal.SizeOf<Petal>());

    [Fact]
    public void Lie_on_the_body_while_the_person_is_still()
    {
        var d = new Dancer();
        d.Run(4);
        Assert.Equal(0, d.Petals.InTheAir);
        var before = d.Drawn.Where(p => p.Loose < 1).ToDictionary(p => (p.Seed, p.Size), p => p.Place);
        d.Run(Dt);
        foreach (var p in d.Drawn.Where(p => p.Loose < 1)) Assert.True(Vector3.Distance(before[(p.Seed, p.Size)], p.Place) < 0.001f);
        Assert.True(d.Drawn.Count(p => p.Loose >= 1) > 100, "a few always drift around it");
    }

    [Fact]
    public void Fly_off_only_the_part_that_moves_and_come_back()
    {
        var d = new Dancer();
        d.Run(1);
        int right = d.OnArm(Joint.RightWrist), left = d.OnArm(Joint.LeftWrist);
        d.Run(3, wave: 3);
        Assert.InRange(d.OnArm(Joint.RightWrist), right * 0.3f, right * 0.85f); // some go, and enough stay to show the arm
        Assert.InRange(d.OnArm(Joint.LeftWrist), left * 0.97f, left * 1.03f);
        d.Run(6);
        Assert.Equal(0, d.Petals.InTheAir);
        Assert.InRange(d.OnArm(Joint.RightWrist), right * 0.97f, right * 1.03f);
    }

    [Fact]
    public void Slow_movement_throws_nothing_and_leaves_nothing_behind()
    {
        var d = new Dancer();
        d.Run(1);
        int right = d.OnArm(Joint.RightWrist);
        d.Run(3, wave: 0.5f, each: () => Assert.InRange(d.OnArm(Joint.RightWrist), right * 0.95f, right * 1.05f));
        Assert.Equal(0, d.Petals.InTheAir);
    }

    [Fact]
    public void Carry_on_the_way_they_were_thrown()
    {
        var d = new Dancer();
        float highest = 0;
        d.Run(1);
        d.Run(1, wave: 3.5f, each: () => highest = MathF.Max(highest, d.Drawn.Where(p => p.Place.X is > 0.6f and < 1).Max(p => p.Place.Y - d.Shape.Places[(int)Joint.RightHand].Y)));
        Assert.True(highest > 0.3f, $"only {highest} m past the hand");
    }

    [Theory]
    [InlineData(1 / 12f)]
    [InlineData(1 / 60f)]
    [InlineData(1 / 240f)]
    public void Never_blow_up_at_any_frame_rate(float dt)
    {
        var d = new Dancer();
        d.Run(5, wave: 6, dt: dt, each: () =>
        {
            // Checked by hand, because an assertion for each petal in every frame takes many seconds.
            foreach (var p in d.Drawn)
            {
                // In a minute of waving this hard, the furthest measured was 4.4 m.
                bool fine = (p.Place - new Vector3(0, 1.1f, 0)).Length() < 5 && MathF.Abs(p.Normal.Length() - 1) < 0.1f
                    && MathF.Abs(p.Along.Length() - 1) < 0.1f && p.Tint is >= 0 and <= 1 && float.IsFinite(p.Spin);
                if (!fine) Assert.Fail($"at {p.Place}, normal {p.Normal}, along {p.Along}, tint {p.Tint}, spin {p.Spin}");
            }
        });
        Assert.True(d.Petals.InTheAir > 0);
    }

    [Fact]
    public void Do_not_show_where_a_part_is_out_of_sight()
    {
        var d = new Dancer();
        for (var j = Joint.LeftHip; j <= Joint.RightFoot; j++) d.Shape.Strengths[(int)j] = 0;
        d.Run(1);
        Assert.All(d.Drawn.Where(p => p.Loose < 1 && p.Place.Y < 0.8f), p => Assert.Equal(0, p.Show));
        Assert.True(d.Drawn.Count(p => p.Show > 0.8f) > 1000);
    }

    private static float FromEye(Petal p) => Vector3.Distance(p.Place, new Vector3(0, 1.6f, -AvatarPetals.EyeDistance));

    [Fact]
    public void Are_drawn_from_back_to_front_with_none_lost()
    {
        var d = new Dancer();
        d.Run(1);
        for (int i = 1; i < d.Drawn.Length; i++) Assert.True(FromEye(d.Drawn[i]) < FromEye(d.Drawn[i - 1]) + 0.01f);
        Assert.Equal(d.Drawn.Length, d.Drawn.Select(p => (p.Seed, p.Size)).Distinct().Count());
    }

    [Fact]
    public void Survive_a_body_with_every_part_in_one_place()
    {
        var shape = new AvatarShape();
        Array.Fill(shape.Strengths, 1);
        var hair = new AvatarHair();
        var petals = new AvatarPetals();
        var drawn = new Petal[petals.Count];
        for (int i = 0; i < 10; i++) { hair.Update(shape, 0, Dt); petals.Update(shape, hair, default, PetalWish.Full, Dt); }
        petals.CopyTo(drawn);
        Assert.All(drawn, p => Assert.True(float.IsFinite(p.Place.LengthSquared()) && float.IsFinite(p.Normal.LengthSquared())));
    }
}
