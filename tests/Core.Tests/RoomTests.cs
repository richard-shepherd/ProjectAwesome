using System.Numerics;
using ProjectAwesome.Core;
using Xunit;

public class RoomTests
{
    private readonly Room _room = new(4, 5, 2.4f, 1.6f);

    private static void Near(Vector3 a, Vector3 b, float tolerance = 1e-4f) =>
        Assert.True(Vector3.Distance(a, b) < tolerance, $"{a} is not close to {b}");

    [Fact]
    public void Neighbouring_surfaces_share_their_edges()
    {
        SurfaceFrame F(Surface s) => _room.Frame(s);
        foreach (var v in new[] { 0f, 0.3f, 1f })
        {
            Near(F(Surface.Left).Point(1, v), F(Surface.Front).Point(0, v));
            Near(F(Surface.Front).Point(1, v), F(Surface.Right).Point(0, v));
            Near(F(Surface.Right).Point(1, v), F(Surface.Back).Point(0, v));
            Near(F(Surface.Back).Point(1, v), F(Surface.Left).Point(0, v));
            Near(F(Surface.Ceiling).Point(v, 0), F(Surface.Front).Point(v, 1));
            Near(F(Surface.Ceiling).Point(1, v), F(Surface.Right).Point(v, 1));
        }
    }

    [Fact]
    public void Pictures_are_not_mirrored()
    {
        // In Unity's axes, right = up x forward for a camera looking out through the surface.
        foreach (var s in Room.Surfaces)
        {
            var f = _room.Frame(s);
            Near(Vector3.Cross(f.Up, f.Outward), f.Right);
        }
    }

    [Fact]
    public void Pointing_finds_the_point_that_was_pointed_at()
    {
        foreach (var s in Room.Surfaces)
            foreach (var (u, v) in new[] { (0.5f, 0.5f), (0.1f, 0.9f), (0.8f, 0.2f) })
            {
                Assert.True(_room.TryHit(_room.Frame(s).Point(u, v) - _room.Eye, out var hit));
                Assert.Equal(s, hit.Surface);
                Assert.Equal(u, hit.U, 3);
                Assert.Equal(v, hit.V, 3);
            }
        Assert.False(_room.TryHit(-Vector3.UnitY, out _));
    }

    [Fact]
    public void Every_direction_above_the_floor_hits_a_surface()
    {
        for (float yaw = 0; yaw < 6.28f; yaw += 0.05f)
            for (float pitch = -0.4f; pitch < 1.57f; pitch += 0.05f)
            {
                var d = new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch));
                Assert.True(_room.TryHit(d, out _), $"gap at yaw {yaw}, pitch {pitch}");
            }
    }

    [Fact]
    public void Camera_view_matches_the_surface()
    {
        foreach (var s in Room.Surfaces)
        {
            var f = _room.Frame(s);
            var e = _room.ViewExtents(s);
            var d = f.Point(0.3f, 0.7f) - _room.Eye;
            float depth = Vector3.Dot(d, f.Outward);
            Assert.Equal(0.3f, (Vector3.Dot(d, f.Right) / depth - e.left) / (e.right - e.left), 3);
            Assert.Equal(0.7f, (Vector3.Dot(d, f.Up) / depth - e.bottom) / (e.top - e.bottom), 3);
        }
    }

    [Fact]
    public void Flat_layout_points_at_the_same_place_as_the_room()
    {
        var layout = new FlatLayout(_room, 0.1f);
        foreach (var s in Room.Surfaces)
        {
            var r = layout.Rect(s);
            Assert.True(r.x >= 0 && r.y >= 0 && r.x + r.width <= layout.Width + 1e-4f && r.y + r.height <= layout.Height + 1e-4f);
            Assert.True(layout.TryDirection(r.x + 0.25f * r.width, r.y + 0.6f * r.height, out var d));
            Assert.True(_room.TryHit(d, out var hit));
            Assert.Equal((s, 0.25f, 0.6f), (hit.Surface, MathF.Round(hit.U, 3), MathF.Round(hit.V, 3)));
        }
        Assert.False(layout.TryDirection(0.1f, layout.Height - 0.1f, out _));
    }
}
