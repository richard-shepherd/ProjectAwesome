using System.Text.Json;
using ProjectAwesome.Core;
using Xunit;

public class MusicTests
{
    private static Track Load() => JsonSerializer.Deserialize<Track>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "tracks", "i-feel-love.json")),
        new JsonSerializerOptions { IncludeFields = true })!;

    [Fact]
    public void Beats_land_where_they_were_measured()
    {
        // Measured from the recording: near the start, and the last one found.
        var t = new TrackTimeline(Load());
        foreach (var time in new[] { 23.348f, 24.311f, 357.55f, 358.03f })
        {
            double beat = t.At(time).Beat;
            Assert.True(Math.Abs(beat - Math.Round(beat)) < 0.06, $"{time} s is beat {beat}");
        }
    }

    [Fact]
    public void Pulse_is_strongest_on_the_beat()
    {
        var track = Load();
        var t = new TrackTimeline(track);
        float period = 60 / track.bpm, on = track.beatAt + 100 * period + 0.001f;
        Assert.True(t.At(on).Pulse > 0.95f);
        Assert.True(t.At(on + period / 2).Pulse < 0.2f);
    }

    [Fact]
    public void Sections_follow_the_timeline_and_blend()
    {
        var t = new TrackTimeline(Load());
        Assert.Equal("Verse 1", t.At(60).Section.name);
        Assert.Equal("Instrumental", t.At(230).Section.name);
        Assert.Equal("Ending", t.At(400).Section.name);
        float last = t.At(12).Intensity;
        for (float s = 12; s < 360; s += 0.02f)
        {
            float now = t.At(s).Intensity;
            Assert.InRange(now, 0, 1);
            Assert.True(Math.Abs(now - last) < 0.03f, $"jump at {s}");
            last = now;
        }
    }

    [Fact]
    public void Petals_come_and_go_where_they_were_agreed()
    {
        var t = new TrackTimeline(Load());
        foreach (float light in new[] { 12f, 60, 90, 120, 160, 210, 240, 335, 358 }) Assert.Equal(0, t.At(light).Petals);
        foreach (float petals in new[] { 94.6f, 110, 171.3f, 190, 300.8f, 320 }) Assert.Equal(1, t.At(petals).Petals);
        // One slow gathering through the third verse, and otherwise at the person's pace.
        Assert.InRange(t.At(276).Petals, 0.4f, 0.6f);
        Assert.Equal(1, t.At(276).PetalGoal);
        Assert.Equal(0, t.At(40).PetalAir);
        Assert.InRange(t.At(70).PetalAir, 0.01f, 0.1f);
        Assert.True(t.At(92.5f).PetalAir > t.At(80).PetalAir);
        Assert.Equal(0, t.At(355).PetalAir);
    }

    [Fact]
    public void A_track_needs_no_petals()
    {
        var track = Load();
        track.petals = null;
        Assert.Equal(0, new TrackTimeline(track).At(100).Petals);
    }

    [Fact]
    public void Clock_is_smooth_between_steps_and_follows_seeks()
    {
        var clock = new SmoothClock();
        clock.Reset(10);
        const float dt = 1 / 60f, block = 0.0213f;
        float last = 10;
        for (int i = 1; i < 6000; i++)
        {
            float truth = 10 + i * dt, reported = 10 + MathF.Floor((truth - 10) / block) * block;
            float now = clock.Update(reported, dt, true);
            Assert.InRange(now - last, dt * 0.9f, dt * 1.1f);
            Assert.True(Math.Abs(now - truth) < 0.03f);
            last = now;
        }
        Assert.Equal(200, clock.Update(200, dt, true), 3);
        Assert.Equal(200, clock.Update(201, dt, false), 3);
    }

    [Fact]
    public void Hue_takes_the_short_way_round()
    {
        Assert.Equal(0.0f, Maths.LerpHue(0.9f, 0.1f, 0.5f) % 1, 3);
        Assert.Equal(0.95f, Maths.LerpHue(0.05f, 0.85f, 0.5f), 3);
    }

    [Fact]
    public void Avatar_never_takes_the_colour_of_the_figure()
    {
        var t = new TrackTimeline(Load());
        var last = t.At(0);
        for (float s = 0; s < 372; s += 0.02f)
        {
            var now = t.At(s);
            // The figure's own colour wanders by up to 0.08 either way, on top of the music's.
            Assert.True(Apart(now.AvatarHue, now.Hue) - 0.08f > 0.15f, $"too close at {s}");
            Assert.True(Apart(now.AvatarAccentHue, now.Hue) - 0.08f > 0.1f, $"second colour too close at {s}");
            Assert.True(Apart(now.AvatarHue, last.AvatarHue) < 0.02f, $"jump at {s}");
            last = now;
        }
    }

    private static float Apart(float a, float b) => MathF.Abs(a - b - MathF.Round(a - b));
}
