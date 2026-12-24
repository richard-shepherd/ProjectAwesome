using System.Numerics;
using ProjectAwesome.Core;
using Xunit;

public class AvatarTests
{
    private const float Dt = 1 / 60f;

    /// <summary>Someone standing with their arms out to the sides, or sitting with only their upper half in sight.</summary>
    private sealed class Person
    {
        public readonly BodyPose Pose = new() { Found = true, Aspect = 16 / 9f };
        public readonly AvatarBody Avatar;
        public float Width = 0.12f;
        public Vector2 Centre = new(8 / 9f, 0.7f);
        public bool Sitting;
        /// <summary>In shoulder widths.</summary>
        public float RightHandLift;

        public Person() { Avatar = new AvatarBody(Pose, 4); }

        public AvatarShape Run(float seconds)
        {
            for (int i = 0; i < seconds / Dt; i++) { Stand(); Avatar.Update(Dt); }
            return Avatar[0];
        }

        private void Stand()
        {
            Put(BodyPart.Nose, 0, 0.6f); Put(BodyPart.LeftEar, -0.2f, 0.65f); Put(BodyPart.RightEar, 0.2f, 0.65f);
            Both(BodyPart.LeftShoulder, 0.5f, 0); Both(BodyPart.LeftElbow, 1.2f, 0); Both(BodyPart.LeftWrist, 1.9f, 0); Both(BodyPart.LeftIndex, 2.1f, 0);
            Put(BodyPart.RightWrist, 1.9f, RightHandLift); Put(BodyPart.RightIndex, 2.1f, RightHandLift);
            float legs = Sitting ? 0.1f : 1;
            Both(BodyPart.LeftHip, 0.3f, -1.4f, legs); Both(BodyPart.LeftKnee, 0.3f, -2.5f, legs);
            Both(BodyPart.LeftAnkle, 0.3f, -3.6f, legs); Both(BodyPart.LeftFoot, 0.4f, -3.7f, legs);
        }

        private void Both(BodyPart left, float x, float y, float confidence = 1)
        {
            Put(left, -x, y, confidence); Put(left + 1, x, y, confidence);
        }

        private void Put(BodyPart part, float x, float y, float confidence = 1)
        {
            var p = Centre + new Vector2(x, y) * Width;
            Pose.Points[(int)part] = new BodyPoint { Picture = new Vector2(p.X / Pose.Aspect, p.Y), Confidence = confidence };
        }
    }

    private static Vector2 At(AvatarShape s, Joint j) => s.Places[(int)j];
    private static float Strength(AvatarShape s, Joint j) => s.Strengths[(int)j];

    [Fact]
    public void Stands_life_sized_on_the_floor_like_a_mirror_image()
    {
        var s = new Person().Run(2);
        Assert.True(At(s, Joint.LeftHand).X < -0.6f && At(s, Joint.RightHand).X > 0.6f);
        Assert.InRange(At(s, Joint.Head).Y, 1.5f, 1.8f);
        Assert.InRange(At(s, Joint.LeftFoot).Y, -0.1f, 0.15f);
        Assert.All(s.Strengths, x => Assert.Equal(1, x, 3));
    }

    [Fact]
    public void Is_the_same_size_at_any_distance()
    {
        var near = new Person().Run(1);
        var far = new Person { Width = 0.07f }.Run(1);
        for (int i = 0; i < AvatarShape.JointCount; i++) Assert.True(Vector2.Distance(near.Places[i], far.Places[i]) < 0.01f);
    }

    [Fact]
    public void Moves_with_the_person()
    {
        var p = new Person();
        p.Run(1);
        p.Centre += new Vector2(0.12f, -0.06f); // a step to the right, with the knees bent
        var s = p.Run(0.5f);
        Assert.InRange(At(s, Joint.Head).X, 0.3f, 0.45f);
        Assert.InRange(At(s, Joint.Head).Y, 1.4f, 1.55f);
    }

    [Fact]
    public void Legs_out_of_sight_fade_and_hang_down_instead_of_being_guessed()
    {
        var p = new Person { Sitting = true };
        var s = p.Run(2);
        Assert.Equal(0, Strength(s, Joint.LeftHip));
        Assert.Equal(0, Strength(s, Joint.RightFoot));
        Assert.Equal(1, Strength(s, Joint.LeftHand), 3);
        Assert.True(At(s, Joint.LeftHip).Y < At(s, Joint.LeftShoulder).Y - 0.4f);
        p.Sitting = false;
        Assert.Equal(1, Strength(p.Run(1), Joint.RightFoot), 3);
    }

    [Fact]
    public void Parts_outside_the_picture_do_not_count_as_seen()
    {
        var p = new Person { Centre = new(0.15f, 0.7f) };
        var s = p.Run(1);
        Assert.Equal(0, Strength(s, Joint.LeftHand));
        Assert.Equal(1, Strength(s, Joint.RightHand), 3);
    }

    [Fact]
    public void Nothing_jumps_when_legs_come_and_go()
    {
        var p = new Person();
        p.Run(2);
        for (int round = 0; round < 6; round++)
        {
            p.Sitting = !p.Sitting;
            for (int i = 0; i < 40; i++)
            {
                var before = (Vector2[])p.Avatar[0].Places.Clone();
                var strengths = (float[])p.Avatar[0].Strengths.Clone();
                p.Run(Dt);
                for (int j = 0; j < before.Length; j++)
                {
                    Assert.True(Vector2.Distance(before[j], p.Avatar[0].Places[j]) < 0.05f);
                    Assert.True(MathF.Abs(strengths[j] - p.Avatar[0].Strengths[j]) < 0.1f);
                }
            }
        }
    }

    [Fact]
    public void Fades_when_nobody_is_there_or_it_is_not_wanted()
    {
        var p = new Person();
        Assert.True(p.Run(2).Visible);
        p.Avatar.Wanted = false;
        p.Run(0.3f);
        Assert.True(p.Avatar[0].Visible);
        p.Run(2);
        for (int i = 0; i < p.Avatar.Count; i++) Assert.False(p.Avatar[i].Visible);
        p.Avatar.Wanted = true;
        Assert.True(p.Run(2).Visible);
        p.Pose.Found = false;
        Assert.False(p.Run(3).Visible);
    }

    [Fact]
    public void Trail_lags_behind_and_then_catches_up()
    {
        var p = new Person();
        p.Run(2);
        p.Centre.X += 0.1f;
        p.Run(0.1f);
        for (int i = 1; i < p.Avatar.Count; i++) Assert.True(At(p.Avatar[i], Joint.Head).X < At(p.Avatar[i - 1], Joint.Head).X);
        p.Run(2);
        Assert.True(Vector2.Distance(At(p.Avatar[3], Joint.Head), At(p.Avatar[0], Joint.Head)) < 0.01f);
    }

    private static float Energy(AvatarShape s, Joint j) => s.Energies[(int)j];

    [Fact]
    public void Only_the_part_that_moves_comes_alive_and_it_calms_down_again()
    {
        var p = new Person();
        Assert.All(p.Run(2).Energies, e => Assert.Equal(0, e, 3));
        for (int i = 0; i < 40; i++) { p.RightHandLift = 1.2f * MathF.Sin(i * 0.2f); p.Run(Dt); }
        Assert.True(Energy(p.Avatar[0], Joint.RightHand) > 0.5f);
        Assert.Equal(0, Energy(p.Avatar[0], Joint.LeftHand), 3);
        Assert.True(Energy(p.Run(4), Joint.RightHand) < 0.02f);
    }

    [Fact]
    public void Wobble_in_the_tracking_does_not_count_as_moving()
    {
        var p = new Person();
        p.Run(1);
        var random = new Random(1);
        for (int i = 0; i < 300; i++)
        {
            if (i % 4 == 0) p.RightHandLift = 0.03f * (random.NextSingle() - 0.5f); // about 1 cm, 15 times a second
            p.Run(Dt);
            Assert.True(Energy(p.Avatar[0], Joint.RightHand) < 0.05f);
        }
    }

    [Fact]
    public void Coming_into_sight_does_not_count_as_moving()
    {
        var p = new Person { Sitting = true };
        p.Run(2);
        p.Sitting = false;
        for (int i = 0; i < 60; i++) Assert.True(Energy(p.Run(Dt), Joint.RightFoot) < 0.15f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Lines_are_smooth_and_marked_at_their_ends(bool sitting)
    {
        var p = new Person { Sitting = sitting };
        var streamers = new AvatarStreamers();
        for (int i = 0; i < 120; i++) { p.RightHandLift = MathF.Sin(i * 0.15f); p.Run(Dt); streamers.Update(p.Avatar[0], Dt); }
        var hair = new AvatarHair();
        hair.Update(p.Avatar[0], 1, Dt);
        var lines = new AvatarLines();
        lines.FillBody(p.Avatar[0], hair, streamers, new AvatarMood { Energy = 0.5f, Pulse = 1, Flow = 1 });
        Assert.Equal(AvatarLines.MaxPoints, lines.Count);
        Check(lines, 64);
        lines.FillEcho(p.Avatar[1], default);
        Assert.InRange(lines.Count, 1, AvatarLines.MaxPoints);
        Check(lines, 7);
        lines.FillGlow(p.Avatar[0], default);
        Check(lines, 4);
    }

    private static void Check(AvatarLines lines, int expected)
    {
        int ends = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            var light = lines.Light[i];
            Assert.InRange(light.Y, 0, 1);
            if (light.X < 0) { ends++; Assert.InRange(light.X, -4, -1); }
            else
            {
                Assert.InRange(light.X, 0, 3);
                if (light.X > 0.001f) Assert.True(Vector3.Distance(lines.Points[i], lines.Points[i + 1]) < 0.1f, $"gap of {Vector3.Distance(lines.Points[i], lines.Points[i + 1])} at {i} of {lines.Count}, strength {light.X}");
            }
        }
        Assert.Equal(expected, ends);
        Assert.True(lines.Light[lines.Count - 1].X < 0);
    }

    [Fact]
    public void Ribbons_stream_from_a_moving_hand_and_are_gone_when_it_is_still()
    {
        var p = new Person();
        var streamers = new AvatarStreamers();
        var hair = new AvatarHair();
        var lines = new AvatarLines();
        float Brightest()
        {
            // The hands' ribbons come after everything else but the feet's, and all are the same length.
            lines.FillBody(p.Avatar[0], hair, streamers, default);
            return lines.Light.Skip(lines.Count - 12 * AvatarStreamers.Length).Max(l => l.X < 0 ? -1 - l.X : l.X);
        }
        void Run(int frames, bool moving)
        {
            for (int i = 0; i < frames; i++)
            {
                if (moving) p.RightHandLift = 1.2f * MathF.Sin(i * 0.2f);
                p.Run(Dt);
                streamers.Update(p.Avatar[0], Dt);
            }
        }
        Run(60, false);
        Assert.Equal(0, Brightest(), 3);
        Run(60, true);
        Assert.True(Brightest() > 0.4f);
        Run(300, false);
        Assert.True(Brightest() < 0.02f);
    }

    [Fact]
    public void Lines_survive_a_body_with_every_part_in_one_place()
    {
        var lines = new AvatarLines();
        lines.FillBody(new AvatarShape(), new AvatarHair(), new AvatarStreamers(), default);
        Assert.All(lines.Points, p => Assert.True(float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z)));
    }
}
