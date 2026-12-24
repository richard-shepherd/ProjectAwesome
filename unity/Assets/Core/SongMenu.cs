using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// Choosing a song by movement. Palms together in front of the chest, held still for a moment, opens it: a ring closes
    /// between the hands meanwhile. The songs then stand in front of the person, who points at one and keeps pointing until
    /// its ring is full. Putting both hands down, or together again, closes it and nothing changes.
    /// </summary>
    public sealed class SongMenu
    {
        // To be tuned by trying it. Lengths are in shoulder widths, and angles in degrees.
        public const float HoldSeconds = 1.1f, ChooseSeconds = 1.3f;
        private const float Together = 0.55f, Apart = 0.85f, Highest = 0.1f, Lowest = -1.0f, Aside = 0.45f, PassedBy = 0.12f, StillWithin = 0.07f;
        private const float FadeSeconds = 0.35f, PutDownSeconds = 1.6f, ForgottenSeconds = 14, SureReach = 0.5f, ForgetSeconds = 0.45f, Tall = 24;
        private const int MostInRow = 5;

        private readonly BodyPose _pose;
        private readonly Shoulders _shoulders;
        private float _held, _down, _idle;
        private bool _mustPart, _known;
        private Vector2 _middle;
        private readonly float[] _filled;
        private int _chosen = -1;

        public SongMenu(BodyPose pose, int songs)
        {
            _pose = pose;
            _shoulders = new Shoulders(pose);
            _filled = new float[songs];
        }

        public int Count => _filled.Length;
        public bool Open { get; private set; }
        /// <summary>How much of it shows, 0 to 1.</summary>
        public float Shown { get; private set; }
        /// <summary>How nearly the held palms have opened it, 0 to 1.</summary>
        public float Opening => Open ? 0 : Math.Clamp((_held - 0.2f) / (HoldSeconds - 0.2f), 0, 1);
        /// <summary>The song being pointed at, or -1.</summary>
        public int Pointed { get; private set; } = -1;
        /// <summary>How full the ring of a song is, 0 to 1.</summary>
        public float Filled(int song) => _filled[song];
        /// <summary>Where each hand points while it is open, or zero.</summary>
        public Vector3 Left { get; private set; }
        public Vector3 Right { get; private set; }

        /// <summary>Where a song stands: degrees to the right of straight ahead, and up from the eye.</summary>
        public Vector2 Place(int song)
        {
            int rows = (Count + MostInRow - 1) / MostInRow, row = song / MostInRow, first = row * MostInRow, here = Math.Min(MostInRow, Count - first);
            return new Vector2((song - first - (here - 1) / 2f) * Wide(here), (rows - 1) * 0.5f * Tall - row * Tall);
        }

        /// <summary>Degrees from one song to the next in a row.</summary>
        private static float Wide(int inRow) => inRow <= 3 ? 31 : inRow == 4 ? 27 : 22;

        public void Toggle()
        {
            if (Open) Close(); else Show();
        }

        private void Show()
        {
            Open = true;
            _held = _down = _idle = 0;
            _mustPart = true;
            _chosen = -1;
            Array.Clear(_filled, 0, _filled.Length);
        }

        private void Close()
        {
            Open = false;
            _held = 0;
            _mustPart = true;
            Pointed = -1;
        }

        /// <summary>Follows the hands. Returns the song that has just been chosen, or -1.</summary>
        /// <param name="byHand">Whether the hands are in control, and not the mouse.</param>
        public int Update(in BodyInput body, bool byHand, float dt)
        {
            if (dt <= 0) return -1;
            bool together = Palms(dt);
            if (!together) { if (Parted()) _mustPart = false; }
            _held = together && !_mustPart ? _held + dt : Math.Max(0, _held - 3 * dt);
            if (_held >= HoldSeconds) { if (Open) Close(); else Show(); }
            Shown = Math.Clamp(Shown + (Open ? dt : -dt) / FadeSeconds, 0, 1);
            if (!Open) { Left = Right = Vector3.Zero; Pointed = -1; return -1; }

            // With the mouse, nothing has to be parted first.
            bool ready = !byHand || !_mustPart;
            Left = Reaching(body.Left);
            Right = Reaching(body.Right);
            bool none = Left == Vector3.Zero && Right == Vector3.Zero;
            _down = none ? _down + dt : 0;
            // The higher hand chooses, so the other one can rest anywhere.
            var hand = Right == Vector3.Zero || Left != Vector3.Zero && Left.Y > Right.Y ? Left : Right;
            Pointed = ready && hand != Vector3.Zero ? Nearest(hand) : -1;
            _idle = Pointed >= 0 ? 0 : _idle + dt;
            for (int i = 0; i < Count; i++) _filled[i] = Math.Clamp(_filled[i] + (i == Pointed ? dt / ChooseSeconds : -dt / ForgetSeconds), 0, 1);
            if (_down > PutDownSeconds || _idle > ForgottenSeconds) { Close(); return -1; }
            if (Pointed < 0 || _filled[Pointed] < 1) return -1;
            _chosen = Pointed;
            Close();
            return _chosen;
        }

        private static Vector3 Reaching(in HandPoint hand) => hand.Sure > 0.5f && hand.Reach >= SureReach ? hand.Pointing : Vector3.Zero;

        private int Nearest(Vector3 d)
        {
            const float degrees = 180 / MathF.PI;
            var at = new Vector2(MathF.Atan2(d.X, d.Z), MathF.Asin(Math.Clamp(d.Y, -1, 1))) * degrees;
            int best = -1;
            float least = 1;
            for (int i = 0; i < Count; i++)
            {
                var off = at - Place(i);
                int row = i / MostInRow, inRow = Math.Min(MostInRow, Count - row * MostInRow);
                // A little easier to stay on a song than to move to another.
                float size = i == Pointed ? 0.62f : 0.46f, tall = Count > MostInRow ? size * Tall : 26;
                float far = Math.Max(Math.Abs(off.X) / (size * Wide(inRow)), Math.Abs(off.Y) / tall);
                if (far < least) { least = far; best = i; }
            }
            return best;
        }

        /// <summary>Whether the palms are together in front of the chest, and still.</summary>
        private bool Palms(float dt)
        {
            _shoulders.Read(dt);
            bool seen = _shoulders.Seen && Math.Min(_pose[BodyPart.LeftWrist].Confidence, _pose[BodyPart.RightWrist].Confidence) >= Shoulders.SureToKeep;
            if (!seen) { _known = false; return false; }
            Vector2 left = _shoulders.From(BodyPart.LeftWrist), right = _shoulders.From(BodyPart.RightWrist), middle = (left + right) / 2;
            // How far they have got from where they were a moment ago.
            float moved = _known ? Vector2.Distance(middle, _middle) : 0;
            _middle += (middle - _middle) * (_known ? Maths.Follow(dt, 0.08f) : 1);
            _known = true;
            // The arms are crossed, which means something else, once the wrists have passed each other.
            return Vector2.Distance(left, right) < Together && left.X < right.X + PassedBy && middle.Y < Highest && middle.Y > Lowest
                && Math.Abs(middle.X) < Aside && moved < StillWithin;
        }

        private bool Parted() => _shoulders.Seen && Vector2.Distance(_shoulders.From(BodyPart.LeftWrist), _shoulders.From(BodyPart.RightWrist)) > Apart;
    }
}
