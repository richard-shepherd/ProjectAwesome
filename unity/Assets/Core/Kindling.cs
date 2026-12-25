using System;
using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>One glowing spark. The layout is shared with its shader.</summary>
    public struct Coal
    {
        /// <summary>In metres, from the middle of the floor.</summary>
        public Vector3 Place;
        /// <summary>From 0 for dark to about 1.5 for nearly white.</summary>
        public float Heat;
        public Vector3 Tail;
        public float Size;
    }

    /// <summary>
    /// What leads up to the avatar catching fire. Sparks leave the walls all round the room, and are drawn in to the
    /// avatar in a whirl that the hands can whip round. They settle on it as glowing coals, from the feet up, and when
    /// it catches fire they all fly off at once. The music says when it begins, and when the fire comes.
    /// </summary>
    public sealed class Kindling
    {
        // To be tuned by trying it. Metres, seconds and radians, and shares of the whole build-up.
        public const int Count = 3600;
        private const float FirstLanding = 0.44f, LastLanding = 0.99f, Flight = 0.44f, ByHeight = 0.5f, Tallest = 1.65f;
        private const float Thrown = 1.3f, ThrownSeconds = 0.45f, Turns = 5.5f;
        private const float WhirlPerMetre = 1.1f, FastestWhirl = 6, WhirlSeconds = 0.9f;
        private const float TailSeconds = 0.035f, LongestTail = 0.45f, Jump = 1.5f;
        private const float Near = 0.5f, Clear = 1.3f; // from the eye, where sparks fade out

        // As in Fire.shader: from and to, half the width, and the share of the sparks up to here.
        private static readonly (Joint From, Joint To, float Width, float UpTo)[] Bones =
        {
            (Joint.Head, Joint.Head, 0.095f, 0.11f), (Joint.LeftShoulder, Joint.RightShoulder, 0.06f, 0.18f), (Joint.LeftShoulder, Joint.LeftHip, 0.07f, 0.26f), (Joint.RightShoulder, Joint.RightHip, 0.07f, 0.34f),
            (Joint.LeftShoulder, Joint.RightHip, 0.08f, 0.39f), (Joint.RightShoulder, Joint.LeftHip, 0.08f, 0.44f), (Joint.LeftHip, Joint.RightHip, 0.06f, 0.48f),
            (Joint.LeftShoulder, Joint.LeftElbow, 0.04f, 0.54f), (Joint.RightShoulder, Joint.RightElbow, 0.04f, 0.60f), (Joint.LeftElbow, Joint.LeftWrist, 0.034f, 0.65f), (Joint.RightElbow, Joint.RightWrist, 0.034f, 0.70f),
            (Joint.LeftWrist, Joint.LeftHand, 0.03f, 0.725f), (Joint.RightWrist, Joint.RightHand, 0.03f, 0.75f), (Joint.LeftHip, Joint.LeftKnee, 0.06f, 0.81f), (Joint.RightHip, Joint.RightKnee, 0.06f, 0.87f),
            (Joint.LeftKnee, Joint.LeftAnkle, 0.042f, 0.92f), (Joint.RightKnee, Joint.RightAnkle, 0.042f, 0.97f), (Joint.LeftAnkle, Joint.LeftFoot, 0.03f, 0.985f), (Joint.RightAnkle, Joint.RightFoot, 0.03f, 1)
        };

        private struct Spark
        {
            public int Bone;
            public float Along, Aside, Round;  // where on the body it belongs
            public Vector3 Start, Out;         // where it leaves the wall, and which way it is thrown at first
            public float Lands, Size, Seed;
            public Vector3 Speed;              // once it has been let go
            public float Life;
        }

        private readonly Spark[] _sparks = new Spark[Count];
        private readonly Random _random = new Random(31);
        private readonly float _eye;
        private float _whirl, _turned, _sinceFire;
        private bool _gathering, _flying;

        public readonly Coal[] Coals = new Coal[Count];
        public bool Visible { get; private set; }
        /// <summary>How much of the body glows with sparks that have landed, 0 to 1. It soon falls to 0 when the fire comes.</summary>
        public float Share { get; private set; }

        /// <param name="eye">How high the person's eyes are.</param>
        public Kindling(float eye)
        {
            _eye = eye;
            for (int i = 0; i < Count; i++)
            {
                float a = Next();
                int bone = 0;
                while (bone < Bones.Length - 1 && a > Bones[bone].UpTo) bone++;
                float angle = 2 * MathF.PI * Next(), far = 2.3f + 2.4f * Next();
                var start = new Vector3(MathF.Cos(angle) * far, 0.1f + 3.3f * Next(), MathF.Sin(angle) * far);
                _sparks[i] = new Spark
                {
                    Bone = bone, Along = Next(), Aside = 2 * Next() - 1, Round = MathF.Sqrt(Next()), Start = start,
                    Out = Vector3.Normalize(start - new Vector3(0, eye, 0)) * (Thrown * (0.3f + Next())), Lands = Next(), Size = 0.0055f + 0.007f * Next() * Next(), Seed = Next()
                };
            }
        }

        /// <param name="dt">In real time, because it belongs to the avatar and goes on while the room is frozen.</param>
        public void Update(WallHands hands, AvatarShape body, in MusicState music, float dt)
        {
            if (dt <= 0) return;
            float across = (hands.Left.Known ? hands.Left.Speed.X : 0) + (hands.Right.Known ? hands.Right.Speed.X : 0);
            _whirl += (Math.Clamp(across * WhirlPerMetre, -FastestWhirl, FastestWhirl) - _whirl) * Maths.Follow(dt, Math.Abs(across) > 1 ? 0.12f : WhirlSeconds);

            if (music.FireIn is float left && left > 0) Gather(body, music, left, dt);
            else
            {
                // Only what was gathering can fly off, and not after a jump to somewhere else in the song.
                if (_gathering && music.FireIn is float late && late > -0.5f) LetGo(body);
                _gathering = false;
                Share *= MathF.Exp(-dt / 0.2f);
                if (_flying) Fly(dt); else Visible = false;
            }
        }

        private void Gather(AvatarShape body, in MusicState music, float left, float dt)
        {
            if (!_gathering) _turned = 0;
            bool fresh = !_gathering;
            _gathering = Visible = true;
            _flying = false;
            _turned += _whirl * dt;
            float all = music.FireOver, now = Math.Clamp(1 - left / all, 0, 1), since = now * all;
            float shown = body.Strengths[(int)Joint.LeftShoulder], landed = 0;
            float middle = Middle(body);
            // Thrown off the walls at first, and slowing down.
            float thrown = 1 - MathF.Exp(-since / ThrownSeconds), appear = Math.Min(1, since / 0.12f);
            var eye = new Vector3(0, _eye, 0);
            for (int i = 0; i < Count; i++)
            {
                ref var s = ref _sparks[i];
                var home = Home(body, s, out float strength);
                float lands = Maths.Lerp(FirstLanding, LastLanding, Maths.Lerp(s.Lands, Math.Clamp(home.Y / Tallest, 0, 1), ByHeight));
                float t = Math.Clamp((now - lands + Flight) / Flight, 0, 1), near = t * t;
                Vector3 place;
                float heat, size = s.Size;
                if (t >= 1)
                {
                    landed++;
                    place = home;
                    // They flicker, and glow hotter towards the moment of the fire and on each beat.
                    size *= 1 + 1.3f * now * now * now;
                    heat = strength * (0.35f + 1.15f * now * now * now + 0.3f * music.Pulse) * (0.75f + 0.25f * MathF.Sin(since * (7 + 9 * s.Seed) + 40 * s.Seed));
                }
                else
                {
                    var from = s.Start + s.Out * thrown;
                    float x = from.X - middle, z = from.Z - AvatarPetals.EyeDistance;
                    float radius = MathF.Sqrt(x * x + z * z) * (1 - near), angle = MathF.Atan2(z, x) + Turns * near + _turned;
                    float settle = Maths.Smooth(near);
                    place = new Vector3(Maths.Lerp(middle, home.X, settle) + radius * MathF.Cos(angle), Maths.Lerp(from.Y, home.Y, settle), AvatarPetals.EyeDistance + radius * MathF.Sin(angle));
                    heat = appear * Maths.Lerp(0.5f, 1.15f, near) * (0.85f + 0.3f * music.Pulse) * Maths.Lerp(1, strength, settle);
                }
                heat *= shown * Maths.Smooth((Vector3.Distance(place, eye) - Near) / (Clear - Near));
                var moved = place - Coals[i].Place;
                if (fresh || t >= 1 || moved.Length() > Jump) moved = Vector3.Zero;
                Set(ref Coals[i], place, moved / dt, heat, size);
            }
            Share = shown * landed / Count;
        }

        /// <summary>The fire has come, and they fly off in every direction, some of them past the person.</summary>
        private void LetGo(AvatarShape body)
        {
            _flying = true;
            _sinceFire = 0;
            var chest = new Vector3(Middle(body), 1.15f, AvatarPetals.EyeDistance);
            for (int i = 0; i < Count; i++)
            {
                ref var s = ref _sparks[i];
                var away = Coals[i].Place - chest + new Vector3(0, 0, 1.1f * (2 * Next() - 1.25f));
                float length = away.Length();
                away = length > 0.05f ? away / length : Vector3.UnitY;
                s.Speed = away * (1.8f + 5.5f * Next() * Next()) + new Vector3(0, 0.9f, 0);
                s.Life = 0.45f + 1.1f * Next() * Next();
            }
        }

        private void Fly(float dt)
        {
            _sinceFire += dt;
            _flying = false;
            var eye = new Vector3(0, _eye, 0);
            for (int i = 0; i < Count; i++)
            {
                ref var s = ref _sparks[i];
                float left = 1 - _sinceFire / s.Life;
                if (left <= 0) { Coals[i].Heat = 0; continue; }
                _flying = true;
                s.Speed *= MathF.Exp(-1.6f * dt);
                var place = Coals[i].Place + s.Speed * dt;
                float clear = Maths.Smooth((Vector3.Distance(place, eye) - Near) / (Clear - Near));
                Set(ref Coals[i], place, s.Speed, 1.4f * left * clear, s.Size);
            }
            Visible = _flying;
        }

        private static void Set(ref Coal coal, Vector3 place, Vector3 speed, float heat, float size)
        {
            var tail = speed * TailSeconds;
            float length = tail.Length();
            if (length > LongestTail) tail *= LongestTail / length;
            coal = new Coal { Place = place, Tail = place - tail, Heat = heat, Size = size };
        }

        private static float Middle(AvatarShape body) => (body.Places[(int)Joint.LeftShoulder].X + body.Places[(int)Joint.RightShoulder].X) / 2;

        /// <summary>Where on the body it belongs now, so that what has landed goes with every movement.</summary>
        private static Vector3 Home(AvatarShape body, in Spark s, out float strength)
        {
            var bone = Bones[s.Bone];
            Vector2 from = body.Places[(int)bone.From], to = body.Places[(int)bone.To], at;
            strength = Maths.Lerp(body.Strengths[(int)bone.From], body.Strengths[(int)bone.To], s.Along);
            if (s.Bone == 0)
            {
                float round = 2 * MathF.PI * s.Along;
                at = from + new Vector2(MathF.Cos(round), 1.25f * MathF.Sin(round)) * (bone.Width * s.Round);
            }
            else
            {
                var along = to - from;
                float length = along.Length();
                var side = length > 1e-3f ? new Vector2(along.Y, -along.X) / length : Vector2.UnitY;
                at = from + along * s.Along + side * (bone.Width * s.Aside);
            }
            return new Vector3(at, AvatarPetals.EyeDistance);
        }

        private float Next() => (float)_random.NextDouble();
    }
}
