using System.Numerics;
using ProjectAwesome.Core;
using Xunit;

public class ChangeTests
{
    private const float Dt = 1 / 60f;

    /// <summary>Someone standing still, whose avatar changes between light and petals.</summary>
    private sealed class Stander
    {
        public readonly AvatarShape Shape = new();
        public readonly AvatarHair Hair = new();
        public readonly AvatarPetals Petals = new();
        public readonly AvatarChange Change = new();
        public readonly Petal[] Drawn;
        public MusicState Music;
        public float Energy;

        public Stander()
        {
            Drawn = new Petal[Petals.Count];
            Array.Fill(Shape.Strengths, 1);
            Shape.Places[(int)Joint.Head] = new Vector2(0, 1.66f);
            Both(Joint.LeftShoulder, 0.185f, 1.42f); Both(Joint.LeftElbow, 0.24f, 1.12f); Both(Joint.LeftWrist, 0.25f, 0.86f); Both(Joint.LeftHand, 0.25f, 0.77f);
            Both(Joint.LeftHip, 0.11f, 0.9f); Both(Joint.LeftKnee, 0.12f, 0.5f); Both(Joint.LeftAnkle, 0.12f, 0.09f); Both(Joint.LeftFoot, 0.16f, 0.04f);
        }

        private void Both(Joint left, float x, float y) { Shape.Places[(int)left] = new Vector2(-x, y); Shape.Places[(int)left + 1] = new Vector2(x, y); }

        public void Want(float petals, float air = 0) { Music.Petals = Music.PetalGoal = petals; Music.PetalAir = air; }

        public void Run(float seconds, float dt = Dt, Action? each = null)
        {
            for (float t = 0; t < seconds; t += dt)
            {
                Change.Update(Music, Energy, dt);
                Hair.Update(Shape, 0, dt);
                Petals.Update(Shape, Hair, new AvatarMood { Energy = Energy }, Change.Wish, dt);
                each?.Invoke();
            }
        }

        public float Covered => Enum.GetValues<Joint>().Average(Petals.Cover);
        public IEnumerable<Petal> Seen { get { Petals.CopyTo(Drawn); return Drawn.Where(p => p.Show > 0.05f); } }
    }

    private static Vector2 FromPerson(Petal p) => new(p.Place.X, p.Place.Z + AvatarPetals.EyeDistance);

    [Fact]
    public void Nothing_is_drawn_while_there_is_only_light()
    {
        var s = new Stander();
        s.Run(1);
        Assert.False(s.Petals.Visible);
        Assert.All(Enum.GetValues<Joint>(), j => Assert.Equal(1, s.Petals.Light(j)));
    }

    [Fact]
    public void Petals_gather_from_the_head_down_and_replace_the_light()
    {
        var s = new Stander();
        s.Run(1);
        s.Want(1);
        bool headFirst = false;
        s.Run(10, each: () => headFirst |= s.Petals.Cover(Joint.Head) > 0.8f && s.Petals.Cover(Joint.LeftFoot) < 0.2f);
        Assert.True(headFirst);
        Assert.All(Enum.GetValues<Joint>(), j => { Assert.InRange(s.Petals.Cover(j), 0.99f, 1.01f); Assert.Equal(0, s.Petals.Light(j), 3); });
        Assert.Equal(0, s.Petals.InTheAir);
    }

    [Fact]
    public void Petals_are_swept_round_the_room_and_leave_the_light_behind()
    {
        var s = new Stander();
        s.Want(1);
        s.Run(10);
        s.Want(0);
        int onSideWall = 0;
        s.Run(6, each: () => onSideWall = Math.Max(onSideWall, s.Seen.Count(p => p.Place.X > p.Place.Z + AvatarPetals.EyeDistance)));
        Assert.True(onSideWall > 100, $"only {onSideWall} reached the wall to the right");
        s.Run(8);
        Assert.False(s.Petals.Visible);
        Assert.All(Enum.GetValues<Joint>(), j => Assert.Equal(1, s.Petals.Light(j)));
    }

    [Fact]
    public async Task Lively_people_burst_and_calm_ones_dissolve()
    {
        static (float seconds, float away) Leave(float energy)
        {
            var s = new Stander();
            s.Want(1);
            s.Run(10);
            s.Want(0);
            s.Energy = energy;
            float seconds = 0;
            s.Run(1, each: () => { if (s.Covered > 0.1f) seconds += Dt; });
            float away = s.Seen.Average(p => Vector3.Distance(p.Place, new Vector3(0, 1, 0)));
            s.Run(6, each: () => { if (s.Covered > 0.1f) seconds += Dt; });
            return (seconds, away);
        }
        var both = await Task.WhenAll(Task.Run(() => Leave(0)), Task.Run(() => Leave(1)));
        var (calm, lively) = (both[0], both[1]);
        Assert.InRange(calm.seconds, 3, 6);
        Assert.InRange(lively.seconds, 0.3f, 1.6f);
        Assert.True(lively.away > calm.away + 0.4f, $"{lively.away} m against {calm.away} m");
    }

    // Each frame rate runs beside the others, because this looks at every petal in every frame.
    [Fact]
    public async Task Never_jump_in_view_or_come_too_near_the_person() =>
        await Task.WhenAll(new[] { 1 / 15f, 1 / 60f, 1 / 200f }.Select(dt => Task.Run(() => MoveSmoothly(dt))));

    private static void MoveSmoothly(float dt)
    {
        var s = new Stander { Energy = 1 };
        var before = new Dictionary<(float, float), (Vector3 place, int frame)>();
        int frame = 0;
        void Look()
        {
            frame++;
            foreach (var p in s.Seen)
            {
                var key = (p.Seed, p.Size);
                bool fine = FromPerson(p).Length() > 1.4f && p.Normal.Length() is > 0.9f and < 1.1f && p.Along.Length() is > 0.8f and < 1.1f && p.Place.Y is > -1 and < 5;
                if (before.TryGetValue(key, out var last) && last.frame == frame - 1) fine &= Vector3.Distance(last.place, p.Place) < 9 * dt + 0.02f;
                if (!fine) Assert.Fail($"at {frame * dt} s, {dt} s a frame: from {last.place} to {p.Place}, show {p.Show}, loose {p.Loose}, normal {p.Normal}, along {p.Along}");
                before[key] = (p.Place, frame);
            }
        }
        s.Want(0, air: 0.3f); s.Run(4, dt, Look);
        s.Want(1, air: 0.3f); s.Run(2, dt, Look);
        s.Change.Swap(); s.Run(1, dt, Look); // changing their mind half way
        s.Change.Swap(); s.Run(3, dt, Look);
        s.Want(0, air: 0.04f); s.Run(4, dt, Look);
    }

    [Fact]
    public void A_person_who_arrives_later_finds_the_petals_in_place()
    {
        var s = new Stander();
        Array.Fill(s.Shape.Strengths, 0);
        s.Want(1);
        s.Run(6);
        Assert.False(s.Petals.Visible);
        Array.Fill(s.Shape.Strengths, 1);
        s.Run(Dt);
        Assert.Equal(1, s.Covered, 2);
        Assert.All(s.Seen.Where(p => p.Loose < 1), p => Assert.InRange(p.Place.X, -0.6f, 0.6f));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void The_figure_bursts_on_a_beat_just_after_the_avatar_has_formed(float energy)
    {
        const float beatsASecond = 125 / 60f;
        var s = new Stander { Energy = energy };
        var figure = new FigureBreak();
        float time = 0, formed = 0, began = 0, over = 0;
        double beat = 0;
        void Step()
        {
            time += Dt;
            s.Music.Beat = time * beatsASecond;
            figure.Update(s.Change.Wish, s.Petals.Formed, s.Music, Dt);
            if (formed == 0 && s.Petals.Formed >= 0.98f) formed = time;
            if (began == 0 && figure.Share > 0) { began = time; beat = s.Music.Beat; }
            if (over == 0 && figure.Share >= 1) over = time;
        }
        s.Run(1, each: Step);
        s.Want(1);
        s.Run(12, each: Step);
        Assert.InRange(began - formed, 0.1f, 0.75f);
        Assert.InRange(beat - Math.Floor(beat), 0, 0.05);
        Assert.InRange(over - began, 0.1f, 0.25f); // rapidly
        // From the start of the change, in all.
        Assert.InRange(began - 1, energy > 0 ? 1.5f : 4, energy > 0 ? 5 : 9.5f);
        s.Want(0);
        s.Run(8, each: Step);
        Assert.Equal(0, figure.Share);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.5f)]
    [InlineData(1)]
    public void The_avatar_is_whole_in_time_for_a_burst_the_music_asks_for(float energy)
    {
        const float notice = 5.55f; // as for the choruses of "I Feel Love"
        var s = new Stander { Energy = energy };
        var figure = new FigureBreak();
        float formed = 0, began = 0, over = 0, left = notice;
        void Step()
        {
            left -= Dt;
            s.Music.BurstIn = left;
            figure.Update(s.Change.Wish, s.Petals.Formed, s.Music, Dt);
            if (formed == 0 && s.Petals.Formed >= 0.98f) formed = left;
            if (began == 0 && figure.Share > 0) began = left;
            if (over == 0 && figure.Share >= 1) over = left;
        }
        s.Music.BurstIn = left;
        s.Want(1);
        s.Run(8, each: Step);
        Assert.InRange(began, -0.03f, 0.001f);
        Assert.InRange(began - over, 0.1f, 0.25f);
        Assert.True(formed > 0.1f, $"formed {formed} s before the burst");
    }

    [Fact]
    public void The_figure_stays_whole_if_they_change_their_mind_before_the_avatar_has_formed()
    {
        var s = new Stander();
        var figure = new FigureBreak();
        void Step() { figure.Update(s.Change.Wish, s.Petals.Formed, s.Music, Dt); Assert.Equal(0, figure.Share); }
        s.Want(1);
        s.Run(3, each: Step);
        s.Want(0);
        s.Run(6, each: Step);
    }

    [Fact]
    public void The_person_can_change_it_until_the_music_next_does()
    {
        var change = new AvatarChange();
        var music = new MusicState();
        void Run(float seconds) { for (float t = 0; t < seconds; t += Dt) change.Update(music, 0, Dt); }
        Run(1);
        change.Swap(); Run(6);
        Assert.True(change.ByHand && change.Petals);
        Assert.Equal(1, change.Wish.Body);
        change.Swap(); Run(6);
        Assert.False(change.Petals);
        Assert.Equal(0, change.Wish.Body);
        music.Petals = music.PetalGoal = 1; Run(6);
        Assert.True(!change.ByHand && change.Petals);
        Assert.Equal(1, change.Wish.Body);
        change.Swap(); Run(6);
        Assert.Equal(0, change.Wish.Body);
        music.Petals = music.PetalGoal = 0; Run(1);
        Assert.False(change.ByHand);
    }
}
