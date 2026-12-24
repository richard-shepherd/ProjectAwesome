using System.Numerics;
using ProjectAwesome.Core;
using Xunit;

public class FireAndRecordingTests
{
    private const float Dt = 1 / 60f;

    private static AvatarShape Body(bool crossed, float sure = 1)
    {
        var s = new AvatarShape();
        void Put(Joint j, float x, float y) { s.Places[(int)j] = new Vector2(x, y); s.Strengths[(int)j] = 1; }
        foreach (Joint j in Enum.GetValues<Joint>()) Put(j, 0, 0.9f);
        Put(Joint.Head, 0, 1.65f);
        Put(Joint.LeftShoulder, -0.18f, 1.42f); Put(Joint.RightShoulder, 0.18f, 1.42f); Put(Joint.LeftHip, -0.12f, 0.9f); Put(Joint.RightHip, 0.12f, 0.9f);
        Put(Joint.LeftWrist, crossed ? 0.15f : -0.4f, 1.2f); Put(Joint.RightWrist, crossed ? -0.15f : 0.4f, 1.2f);
        Put(Joint.LeftFoot, -0.15f, 0.05f); Put(Joint.RightFoot, 0.15f, 0.05f);
        s.Strengths[(int)Joint.LeftWrist] = sure;
        return s;
    }

    private static void Run(AvatarFire fire, AvatarShape body, float seconds) { for (float t = 0; t < seconds; t += Dt) fire.Update(body, Dt); }
    private static float Heat(AvatarFire f, Joint j) => f.History[f.Newest * AvatarShape.JointCount + (int)j].Z;

    [Fact]
    public void Holding_crossed_arms_builds_up_and_then_lights_it_and_again_puts_it_out()
    {
        var fire = new AvatarFire();
        Run(fire, Body(false), 1);
        Assert.False(fire.Visible);
        Run(fire, Body(true), 0.6f);
        Assert.False(fire.Alight);
        Assert.True(Heat(fire, Joint.LeftWrist) > 0.05f && Heat(fire, Joint.LeftFoot) == 0, "only a hint at the chest");
        Run(fire, Body(true), 0.4f);
        Assert.True(fire.Alight);
        // Held for longer, it stays lit.
        Run(fire, Body(true), 3);
        Assert.True(fire.Alight && Heat(fire, Joint.LeftFoot) > 0.9f);
        Run(fire, Body(false), 0.5f);
        Run(fire, Body(true), 1);
        Assert.False(fire.Alight);
        Run(fire, Body(false), 7);
        Assert.False(fire.Visible);
    }

    /// <summary>From the webcam's points to the flames, for someone standing, whose picture arrives 15 times a second.</summary>
    [Theory]
    [InlineData(0.10f, 0.45f)]
    [InlineData(0.13f, 0.45f)]
    [InlineData(0.13f, 0.30f)]
    public void Crossing_the_arms_in_front_of_the_webcam_lights_it_in_about_a_second(float width, float past)
    {
        var pose = new BodyPose { Found = true, Aspect = 16 / 9f };
        void Put(BodyPart part, float x, float y) => pose.Points[(int)part] = new BodyPoint { Picture = new Vector2((0.89f + x * width) / pose.Aspect, 0.62f + y * width), Confidence = 0.9f };
        void Stand(bool crossed)
        {
            for (int i = 0; i < BodyPose.PartCount; i++) Put((BodyPart)i, 0, 0.65f);
            Put(BodyPart.LeftShoulder, -0.5f, 0); Put(BodyPart.RightShoulder, 0.5f, 0); Put(BodyPart.LeftHip, -0.32f, -1.4f); Put(BodyPart.RightHip, 0.32f, -1.4f);
            Put(BodyPart.LeftWrist, crossed ? past : -0.65f, crossed ? -0.5f : -1.5f); Put(BodyPart.RightWrist, crossed ? -past : 0.65f, crossed ? -0.6f : -1.5f);
        }
        var body = new AvatarBody(pose, 6);
        var fire = new AvatarFire();
        float Until(bool crossed, Func<bool> done, float most)
        {
            Stand(crossed);
            float t = 0;
            while (t < most && !done()) { body.Update(Dt); fire.Update(body[0], Dt); t += Dt; }
            return t;
        }
        Until(false, () => false, 3);
        float hint = Until(true, () => Heat(fire, Joint.LeftWrist) > 0.05f, 5), lit = hint + Until(true, () => fire.Alight, 5);
        Assert.True(hint < 0.6f && lit < 1.1f, $"a hint after {hint} s and alight after {lit} s, wrists at {body[0].Places[(int)Joint.LeftWrist]} and {body[0].Places[(int)Joint.RightWrist]}, hips at {body[0].Places[(int)Joint.LeftHip]}");
    }

    [Fact]
    public void Arms_that_only_pass_each_other_or_cannot_be_seen_light_nothing()
    {
        var fire = new AvatarFire();
        for (int i = 0; i < 10; i++) { Run(fire, Body(true), 0.3f); Run(fire, Body(false), 0.3f); }
        Run(fire, Body(true, 0.3f), 3);
        Assert.False(fire.Alight);
    }

    [Fact]
    public void It_spreads_from_the_chest_to_the_feet()
    {
        var fire = new AvatarFire();
        fire.Toggle();
        Run(fire, Body(false), 0.35f);
        Assert.True(Heat(fire, Joint.LeftShoulder) > 0.6f && Heat(fire, Joint.LeftFoot) < 0.1f);
        Run(fire, Body(false), 1);
        Assert.True(Heat(fire, Joint.LeftFoot) > 0.8f);
    }

    [Fact]
    public void A_recording_survives_being_saved_and_plays_back_what_happened()
    {
        var made = new Recording(222.35f);
        var pose = new BodyPose { Found = true, Aspect = 16 / 9f };
        for (int i = 0; i < 90; i++)
        {
            for (int p = 0; p < BodyPose.PartCount; p++)
                pose.Points[p] = new BodyPoint { Picture = new Vector2(i / 90f, p / 33f), Metres = new Vector3(-i, p, 0.5f), Confidence = 0.75f };
            made.Add(i / 30f, pose);
        }
        var text = new StringWriter();
        made.Save(text);
        var read = Recording.Load(new StringReader(text.ToString()));
        Assert.Equal(222.35f, read.SongTime, 3);
        Assert.Equal(90, read.Count);
        var now = new BodyPose();
        foreach (float at in new[] { 0f, 1.01f, 2.5f, 0.5f })
        {
            Assert.True(read.Play(at, now));
            Assert.True(now.Found);
            Assert.Equal(MathF.Floor(at * 30 + 0.001f) / 90, now[BodyPart.Nose].Picture.X, 3);
        }
        Assert.False(read.Play(4, now));
        Assert.Throws<FormatException>(() => Recording.Load(new StringReader("something else")));
    }
}
