using System.Numerics;
using ProjectAwesome.Core;
using Xunit;

public class WindTests
{
    private const float Dt = 1 / 60f;
    private static readonly MusicState Music = new() { Intensity = 0.9f };

    private static Vector3 Pointing(float angle, float up = 0) =>
        new(MathF.Sin(angle) * MathF.Cos(up), MathF.Sin(up), MathF.Cos(angle) * MathF.Cos(up));
    private static BodyInput RightHand(float angle, float up = 0) =>
        new() { Pointing = Pointing(angle, up), Right = new HandPoint { Pointing = Pointing(angle, up), Sure = 1 } };

    /// <summary>A figure straight ahead, the petals it turns into, and the air.</summary>
    private sealed class Scene
    {
        public readonly AirField Air = new();
        public readonly LoosePetals Loose = new();
        public readonly List<FigureLine> Figures = new() { new FigureLine() };
        public float Share;

        public Scene()
        {
            var s = new SpirographState { Direction = Vector3.UnitZ, Right = Vector3.UnitX, Size = 0.8f, Loops = 5, Openness = 0.6f };
            Figures[0].Set(s, new Room(4, 4, 2.4f, 1.6f), Music);
        }

        public void Run(float seconds, Func<float, BodyInput>? hands = null, float dt = Dt, Action? each = null, float shareEachSecond = 0)
        {
            for (float t = 0; t < seconds; t += dt)
            {
                Share = Math.Clamp(Share + shareEachSecond * dt, 0, 1);
                Air.Update(hands?.Invoke(t) ?? default, Share, dt);
                Loose.Update(Figures, Share, Air, 0.3f, dt);
                each?.Invoke();
            }
        }

        public IEnumerable<Petal> Seen => Loose.Petals.Where(p => p.Show > 0.05f);
        /// <summary>Where each petal is, measured from the person's feet.</summary>
        public Dictionary<(float, float), Vector3> Places => Loose.Petals.Where(p => p.Show > 0.9f).ToDictionary(p => (p.Seed, p.Size), FromPerson);
    }

    private static Vector3 FromPerson(Petal p) => p.Place + new Vector3(0, 0, AvatarPetals.EyeDistance);
    private static float Angle(Vector3 p) => MathF.Atan2(p.X, p.Z);

    [Fact]
    public void The_figure_is_whole_at_first_and_gone_at_the_end()
    {
        var light = new float[Spirograph.LinePoints];
        LoosePetals.FillLight(0, light);
        Assert.All(light, l => Assert.Equal(1, l));
        LoosePetals.FillLight(0.5f, light);
        Assert.InRange(light.Average(), 0.35f, 0.65f);
        LoosePetals.FillLight(1, light);
        Assert.All(light, l => Assert.Equal(0, l));
        var s = new Scene();
        s.Run(1);
        Assert.False(s.Loose.Visible);
    }

    [Fact]
    public void Petals_blossom_on_the_line_before_they_come_loose()
    {
        var s = new Scene();
        var line = Enumerable.Range(0, 3).SelectMany(c => Enumerable.Range(0, 900).Select(i => s.Figures[0].At(c, i / 900f))).ToArray();
        // All of it at once, so that everything is seen in the first moment.
        s.Share = 0.999f;
        s.Run(0.02f, shareEachSecond: 1);
        Assert.True(s.Seen.Count() > 1000);
        Assert.All(s.Seen.Take(200), p => Assert.True(line.Min(q => Vector3.Distance(q, FromPerson(p))) < 0.02f));
        s.Run(3, shareEachSecond: 1);
        Assert.Equal(LoosePetals.Count, s.Seen.Count());
        s.Run(6);
        Assert.True(s.Seen.Count(p => line.Min(q => Vector3.Distance(q, FromPerson(p))) > 0.2f) > LoosePetals.Count / 2, "they spread out into the room");
    }

    [Fact]
    public void A_sweep_carries_petals_with_it_and_goes_on_afterwards()
    {
        var s = new Scene();
        s.Run(8, shareEachSecond: 1);
        var before = s.Places;
        s.Run(0.5f, t => RightHand(-0.6f + 2.4f * t));
        float Moved() => before.Where(b => MathF.Abs(Angle(b.Value)) < 0.5f && MathF.Abs(b.Value.Y - 1.6f) < 0.3f).Average(b => Angle(s.Places[b.Key]) - Angle(b.Value));
        float atOnce = Moved();
        s.Run(0.7f, _ => RightHand(0.6f));
        Assert.True(atOnce > 0.08f, $"moved {atOnce} at once");
        Assert.True(Moved() > atOnce + 0.08f, $"moved {atOnce} at once and {Moved()} later");
    }

    [Fact]
    public void A_small_easy_sweep_is_enough()
    {
        var s = new Scene();
        s.Run(8, shareEachSecond: 1);
        var before = s.Places;
        // Half a shoulder width in half a second: moving only the forearm.
        s.Run(0.5f, t => RightHand(-0.17f + 0.35f * Maths.Smooth(2 * t)));
        s.Run(1.5f, _ => RightHand(0.18f));
        float moved = before.Where(b => MathF.Abs(Angle(b.Value)) < 0.25f && MathF.Abs(b.Value.Y - 1.6f) < 0.3f)
            .Average(b => (Angle(s.Places[b.Key]) - Angle(b.Value)) * AirField.Radius);
        Assert.True(moved > 0.95f, $"moved only {moved} m");
    }

    [Fact]
    public void Circling_makes_a_whirlpool()
    {
        var s = new Scene { Share = 1 };
        s.Run(3, t => RightHand(0.22f * MathF.Cos(4 * t), 0.22f * MathF.Sin(4 * t)));
        // Anticlockwise, as the hand went: right below the middle, up to its right, and so on.
        const float d = 0.17f, h = 0.45f;
        Assert.True(s.Air.At(0, 1.6f - h).X > 0.1f && s.Air.At(0, 1.6f + h).X < -0.1f);
        Assert.True(s.Air.At(d, 1.6f).Y > 0.1f && s.Air.At(-d, 1.6f).Y < -0.1f);
    }

    [Fact]
    public void Still_hands_and_jumps_make_no_wind_and_air_comes_to_rest()
    {
        var s = new Scene { Share = 1 };
        s.Run(1, _ => RightHand(0.3f));
        Assert.False(s.Air.Moving);
        s.Run(1, t => RightHand(t < 0.5f ? -0.7f : 0.7f));
        Assert.False(s.Air.Moving);
        s.Run(0.5f, t => RightHand(2 * t));
        Assert.True(s.Air.Moving);
        s.Run(15);
        Assert.False(s.Air.Moving);
    }

    [Fact]
    public void Hands_make_no_wind_while_the_figure_is_whole()
    {
        var s = new Scene();
        s.Run(1, t => RightHand(t));
        Assert.False(s.Air.Moving);
    }

    [Fact]
    public void Working_beside_the_frame_gives_the_same_petals()
    {
        Scene one = new(), other = new();
        one.Run(2, shareEachSecond: 1);
        for (float t = 0; t < 2; t += Dt)
        {
            other.Share = Math.Clamp(other.Share + Dt, 0, 1);
            other.Loose.Begin(other.Figures, other.Share, other.Air, 0.3f, Dt);
            other.Loose.Finish();
        }
        Assert.True(one.Seen.Count() > 1000);
        Assert.Equal(one.Loose.Petals.Select(p => p.Place), other.Loose.Petals.Select(p => p.Place));
    }

    [Fact]
    public void They_blow_away_when_the_light_returns()
    {
        var s = new Scene();
        s.Run(6, shareEachSecond: 1);
        s.Run(2, shareEachSecond: -1);
        Assert.True(s.Seen.Average(p => FromPerson(p).X) > 0.7f, "to the right, as the avatar's do");
        s.Run(7);
        Assert.False(s.Loose.Visible);
    }

    [Theory]
    [InlineData(1 / 15f)]
    [InlineData(1 / 60f)]
    [InlineData(1 / 200f)]
    public void Never_jump_or_leave_the_room_however_wild_the_hands(float dt)
    {
        var s = new Scene();
        var last = new Dictionary<float, Vector3>();
        void Look()
        {
            foreach (var p in s.Loose.Petals)
            {
                if (p.Show <= 0.05f) { last.Remove(p.Seed); continue; }
                var at = FromPerson(p);
                float r = MathF.Sqrt(at.X * at.X + at.Z * at.Z);
                bool fine = r is > 1.2f and < 4.6f && at.Y is > -0.6f and < 4 && MathF.Abs(p.Normal.Length() - 1) < 0.01f;
                if (last.TryGetValue(p.Seed, out var before)) fine &= Vector3.Distance(before, at) < 9 * dt + 0.02f;
                if (!fine) Assert.Fail($"from {before} to {at}");
                last[p.Seed] = at;
            }
        }
        BodyInput Wild(float t) => RightHand(0.8f * MathF.Sin(9 * t), 0.5f * MathF.Sin(7 * t));
        s.Run(5, Wild, dt, Look, 1);
        s.Run(0.4f, Wild, dt, Look, -1); // changing their mind half way
        s.Run(1.5f, Wild, dt, Look, 1);
        s.Run(6, Wild, dt, Look, -1);
    }
}
