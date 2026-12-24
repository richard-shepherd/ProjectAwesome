using System.Numerics;
using ProjectAwesome.Core;
using Xunit;

public class SpirographTests
{
    private const float Dt = 1 / 60f;
    private static readonly MusicState Music = new() { Intensity = 0.5f, Hue = 0.6f, Pulse = 0.5f };

    private static Vector3 Toward(float yaw, float pitch = 0) =>
        new(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch));

    private static Vector3[] Line(in SpirographState s)
    {
        var line = new Vector3[Spirograph.LinePoints];
        Spirograph.FillLine(s, line);
        return line;
    }

    private static Vector3[] InRoom(in SpirographState s, Room room)
    {
        var place = new FigurePlacement(s, room, 1, 1, s.Angle);
        return Array.ConvertAll(Line(s), place.Place);
    }

    private static SpirographState Run(SpirographController c, float seconds, Func<float, BodyInput> body, float dt = Dt)
    {
        int steps = (int)MathF.Round(seconds / dt);
        for (int i = 1; i <= steps; i++) c.Update(body(i * dt), Music, dt);
        return c.State;
    }

    [Fact]
    public void Curve_is_closed_and_bounded_for_any_number_of_loops()
    {
        for (float loops = 2; loops <= 14; loops += 0.13f)
        {
            var line = Line(new SpirographState { Loops = loops, Openness = 0.8f, Drift = 1 });
            // No gap anywhere, including from the last point back to the first.
            for (int i = 0; i < line.Length; i++) Assert.True(Vector3.Distance(line[i], line[(i + 1) % line.Length]) < 0.05f);
            foreach (var p in line) Assert.True(p.Length() < 1.1f);
        }
    }

    [Fact]
    public void Shape_changes_gradually_with_loops()
    {
        for (float loops = 2; loops < 14; loops += 0.01f)
        {
            var a = new SpirographState { Loops = loops, Openness = 0.7f };
            var b = a; b.Loops += 0.01f;
            foreach (var (p, q) in Line(a).Zip(Line(b))) Assert.True(Vector3.Distance(p, q) < 0.03f);
        }
    }

    [Fact]
    public void Figure_follows_pointing_quickly()
    {
        var c = new SpirographController();
        Run(c, 0.5f, _ => new BodyInput { Pointing = Toward(0) });
        var s = Run(c, 0.2f, _ => new BodyInput { Pointing = Toward(1) });
        Assert.True(Vector3.Dot(s.Direction, Toward(1)) > 0.995f);
    }

    [Fact]
    public void Holding_reshapes_without_moving_the_figure()
    {
        var c = new SpirographController();
        var before = Run(c, 0.5f, _ => new BodyInput { Pointing = Toward(0) });
        var after = Run(c, 0.5f, t => new BodyInput { Pointing = Toward(0, 0.6f * t), Holding = true });
        Assert.Equal(before.Direction, after.Direction);
        Assert.True(after.Loops > before.Loops + 1.5f);
        var spun = Run(new SpirographController(), 0.5f, t => new BodyInput { Pointing = Toward(t), Holding = true });
        Assert.True(spun.Spin < -1);
    }

    [Fact]
    public void Quick_movement_has_more_energy_than_slow()
    {
        var slow = Run(new SpirographController(), 0.5f, t => new BodyInput { Pointing = Toward(0.2f * t) });
        var fast = Run(new SpirographController(), 0.5f, t => new BodyInput { Pointing = Toward(3 * t) });
        Assert.True(fast.Energy > 0.8f && slow.Energy < 0.15f, $"{slow.Energy} {fast.Energy}");
        Assert.True(fast.Openness > slow.Openness);
    }

    [Fact]
    public void Movement_feels_the_same_at_any_frame_rate()
    {
        BodyInput Body(float t) => new() { Pointing = Toward(MathF.Sin(2 * t), 0.3f * MathF.Sin(3 * t)), Holding = t > 1, Spread = 0.5f };
        var a = Run(new SpirographController(), 2, Body, 1 / 30f);
        var b = Run(new SpirographController(), 2, Body, 1 / 120f);
        Assert.Equal(a.Loops, b.Loops, 0.3f);
        Assert.Equal(a.Spin, b.Spin, 0.4f);
        Assert.Equal(a.Size, b.Size, 0.02f);
    }

    [Fact]
    public void Figure_is_sound_wherever_the_person_points()
    {
        var room = new Room(4, 4, 2.4f, 1.6f);
        for (float yaw = 0; yaw < 6.3f; yaw += 0.7f)
            foreach (var pitch in new[] { -0.5f, 0, 1, 1.5f, MathF.PI / 2 })
            {
                var s = new SpirographState { Direction = Toward(yaw, pitch), Size = 1, Loops = 5.5f, Openness = 0.7f };
                foreach (var p in InRoom(s, room))
                {
                    Assert.True(float.IsFinite(p.X + p.Y + p.Z));
                    Assert.True(Vector3.Distance(p, room.Eye + s.Direction * 2) < 1.2f);
                }
            }
    }

    [Fact]
    public void Sweeping_over_the_ceiling_does_not_make_the_figure_jump()
    {
        var room = new Room(4, 4, 2.4f, 1.6f);
        var c = new SpirographController();
        c.Update(new BodyInput { Pointing = Toward(0.3f), Spread = 0.6f }, Music, Dt);
        for (float pitch = 0; pitch < MathF.PI; pitch += 0.01f)
        {
            var before = InRoom(c.State, room);
            c.Update(new BodyInput { Pointing = Toward(0.3f, pitch), Spread = 0.6f }, Music, Dt);
            float most = before.Zip(InRoom(c.State, room), Vector3.Distance).Max();
            Assert.True(most < 0.06f, $"moved {most} m at pitch {pitch}");
        }
    }
}
