using System.Numerics;
using ProjectAwesome.Core;
using Xunit;

public class SongMenuTests
{
    private const float Dt = 1 / 60f;
    // In shoulder widths from between the shoulders: to the right, and up.
    private static readonly Vector2 Left = new(-0.12f, -0.45f), Right = new(0.12f, -0.45f), Down = new(0.6f, -2.2f), DownLeft = new(-0.6f, -2.2f);

    private sealed class Chooser
    {
        public readonly BodyPose Pose = new() { Found = true, Aspect = 16 / 9f };
        public readonly SongMenu Menu;
        public readonly List<int> Chosen = new();
        public Chooser(int songs = 3) { Menu = new SongMenu(Pose, songs); }

        private void Put(BodyPart part, Vector2 widths)
        {
            var p = new Vector2(0.9f, 0.6f) + widths * 0.2f;
            Pose.Points[(int)part] = new BodyPoint { Picture = new Vector2(p.X / Pose.Aspect, p.Y), Confidence = 1 };
        }

        /// <summary>A new pose 15 times a second, as with the real webcam, which trembles a little.</summary>
        public void Hands(float seconds, Func<float, (Vector2, Vector2)> hands, BodyInput body = default, bool byHand = true)
        {
            var random = new Random(5);
            for (int i = 0; i < seconds / Dt; i++)
            {
                if (i % 4 == 0)
                {
                    Vector2 Tremble() => new((float)random.NextDouble() * 0.04f - 0.02f, (float)random.NextDouble() * 0.04f - 0.02f);
                    var (l, r) = hands(i * Dt);
                    Put(BodyPart.LeftShoulder, new(-0.5f, 0)); Put(BodyPart.RightShoulder, new(0.5f, 0));
                    Put(BodyPart.LeftWrist, l + Tremble()); Put(BodyPart.RightWrist, r + Tremble());
                }
                int song = Menu.Update(body, byHand, Dt);
                if (song >= 0) Chosen.Add(song);
            }
        }

        public void Palms(float seconds) => Hands(seconds, _ => (Left, Right));
        public void Rest(float seconds) => Hands(seconds, _ => (DownLeft, Down));
        public void Point(float seconds, Vector2 degrees, float reach = 1)
            => Hands(seconds, _ => (DownLeft, new(1.2f, 0)), new BodyInput { Pointing = Vector3.UnitZ, Right = new HandPoint { Pointing = Way(degrees), Brush = Way(degrees), Sure = 1, Reach = reach } });
    }

    private static Vector3 Way(Vector2 degrees)
    {
        var (yaw, pitch) = (degrees.X * MathF.PI / 180, degrees.Y * MathF.PI / 180);
        return new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch));
    }

    [Fact]
    public void Palms_held_together_open_it_and_pointing_chooses()
    {
        for (int song = 0; song < 3; song++)
        {
            var c = new Chooser();
            c.Rest(0.5f);
            c.Palms(0.7f);
            Assert.True(!c.Menu.Open && c.Menu.Opening > 0.2f);
            c.Palms(0.7f);
            Assert.True(c.Menu.Open);
            c.Point(1, c.Menu.Place(song));
            Assert.Empty(c.Chosen);
            Assert.Equal(song, c.Menu.Pointed);
            c.Point(0.6f, c.Menu.Place(song));
            Assert.Equal(new[] { song }, c.Chosen);
            Assert.False(c.Menu.Open);
        }
    }

    [Fact]
    public void Dancing_does_not_open_it()
    {
        var dances = new Dictionary<string, Func<float, (Vector2, Vector2)>>
        {
            ["clapping"] = t => { float x = 0.1f + 0.6f * MathF.Abs(MathF.Sin(6 * t)); return (new(-x, -0.4f), new(x, -0.4f)); },
            ["crossed arms"] = _ => (new(0.3f, -0.5f), new(-0.3f, -0.5f)),
            ["clasped low"] = _ => (new(-0.1f, -1.5f), new(0.1f, -1.5f)),
            ["clasped overhead"] = _ => (new(-0.1f, 1.2f), new(0.1f, 1.2f)),
            ["clasped and swaying"] = t => { float x = 0.4f * MathF.Sin(4 * t); return (new(x - 0.1f, -0.4f), new(x + 0.1f, -0.4f)); },
            ["arms out"] = _ => (new(-1.5f, 0), new(1.5f, 0)),
        };
        foreach (var (name, dance) in dances)
        {
            var c = new Chooser();
            c.Rest(0.3f);
            for (int i = 0; i < 8 && !c.Menu.Open; i++) c.Hands(1, dance);
            Assert.False(c.Menu.Open, name);
        }
    }

    [Fact]
    public void It_closes_when_the_hands_are_put_down_or_together_again_and_nothing_is_chosen()
    {
        var c = new Chooser();
        c.Rest(0.3f);
        c.Palms(1.5f);
        c.Rest(1);
        Assert.True(c.Menu.Open);
        c.Rest(1);
        Assert.False(c.Menu.Open);
        c.Palms(1.5f);
        Assert.True(c.Menu.Open);
        c.Point(0.5f, new(0, 60));
        c.Palms(1.5f);
        Assert.False(c.Menu.Open);
        Assert.Empty(c.Chosen);
    }

    [Fact]
    public void Keeping_the_palms_together_does_not_open_and_close_it_again()
    {
        var c = new Chooser();
        c.Rest(0.3f);
        c.Palms(1.4f);
        Assert.True(c.Menu.Open);
        c.Hands(1.2f, _ => (Left, Right), new BodyInput { Pointing = Vector3.UnitZ, Right = new HandPoint { Pointing = Vector3.UnitZ, Sure = 1, Reach = 1 } });
        Assert.True(c.Menu.Open);
        Assert.Empty(c.Chosen);
    }

    [Fact]
    public void A_wandering_hand_chooses_nothing()
    {
        var c = new Chooser();
        c.Menu.Toggle();
        c.Hands(0.1f, _ => (DownLeft, Down));
        for (int i = 0; i < 12; i++) c.Point(0.5f, c.Menu.Place(i % 3));
        Assert.Empty(c.Chosen);
        Assert.True(c.Menu.Open);
    }

    [Fact]
    public void The_mouse_can_choose_after_the_key_opens_it()
    {
        var c = new Chooser();
        c.Menu.Toggle();
        var way = Way(c.Menu.Place(2));
        c.Hands(1.6f, _ => (Left, Right), new BodyInput { Pointing = way, Right = new HandPoint { Pointing = way, Sure = 1, Reach = 1 } }, byHand: false);
        Assert.Equal(new[] { 2 }, c.Chosen);
    }

    [Theory, InlineData(1), InlineData(2), InlineData(3), InlineData(4), InlineData(5), InlineData(7), InlineData(10)]
    public void Any_number_of_songs_can_each_be_pointed_at(int songs)
    {
        for (int i = 0; i < songs; i++)
        {
            var c = new Chooser(songs);
            c.Menu.Toggle();
            c.Hands(0.1f, _ => (DownLeft, Down));
            var place = c.Menu.Place(i);
            Assert.True(Math.Abs(place.X) <= 45 && Math.Abs(place.Y) <= 20, "too far to the side to see from in front");
            c.Point(1.6f, place + new Vector2(4, -4));
            Assert.Equal(new[] { i }, c.Chosen);
        }
    }
}
