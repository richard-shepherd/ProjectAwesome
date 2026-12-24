using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;

namespace ProjectAwesome.Core
{
    /// <summary>
    /// A performance: how someone's body moved during a stretch of a song. No pictures are kept, only the points of the
    /// body. It is stored as plain text, one line for each moment, so that it does not depend on Unity.
    /// </summary>
    public sealed class Recording
    {
        private const string Mark = "ProjectAwesome movement 1";
        private readonly List<(float time, BodyPose pose)> _moments = new List<(float, BodyPose)>();
        private int _at;

        /// <summary>Where in the song it began, in seconds.</summary>
        public float SongTime { get; }
        public int Count => _moments.Count;
        public float Seconds => Count > 0 ? _moments[Count - 1].time : 0;

        public Recording(float songTime) { SongTime = songTime; }

        /// <param name="time">Seconds since it began, never less than the one before.</param>
        public void Add(float time, BodyPose pose)
        {
            if (Count > 0 && time < Seconds) throw new ArgumentException("Moments must be in time order.");
            var copy = new BodyPose();
            copy.CopyFrom(pose);
            _moments.Add((time, copy));
        }

        /// <summary>Fills in how the body was at this time. False once it is over.</summary>
        public bool Play(float time, BodyPose into)
        {
            if (Count == 0 || time > Seconds) return false;
            if (_at >= Count || _moments[_at].time > time) _at = 0;
            while (_at + 1 < Count && _moments[_at + 1].time <= time) _at++;
            into.CopyFrom(_moments[_at].pose);
            return true;
        }

        public void Save(TextWriter to)
        {
            var c = CultureInfo.InvariantCulture;
            to.WriteLine(Mark);
            to.WriteLine(SongTime.ToString("0.###", c));
            var line = new StringBuilder();
            foreach (var (time, pose) in _moments)
            {
                line.Clear().Append(time.ToString("0.###", c)).Append(' ').Append(pose.Found ? 1 : 0).Append(' ').Append(pose.Aspect.ToString("0.####", c));
                foreach (var p in pose.Points)
                    foreach (float v in new[] { p.Picture.X, p.Picture.Y, p.Metres.X, p.Metres.Y, p.Metres.Z, p.Confidence })
                        line.Append(' ').Append(v.ToString("0.####", c));
                to.WriteLine(line);
            }
        }

        public static Recording Load(TextReader from)
        {
            if (from.ReadLine() != Mark) throw new FormatException("This is not a movement recording.");
            var c = CultureInfo.InvariantCulture;
            var all = new Recording(float.Parse(from.ReadLine() ?? "", c));
            var pose = new BodyPose();
            for (string line = from.ReadLine(); line != null; line = from.ReadLine())
            {
                var words = line.Split(' ');
                if (words.Length != 3 + 6 * BodyPose.PartCount) throw new FormatException("The recording is damaged.");
                float Number(int i) => float.Parse(words[i], c);
                pose.Found = words[1] == "1";
                pose.Aspect = Number(2);
                for (int i = 0; i < BodyPose.PartCount; i++)
                {
                    int k = 3 + 6 * i;
                    pose.Points[i] = new BodyPoint { Picture = new Vector2(Number(k), Number(k + 1)), Metres = new Vector3(Number(k + 2), Number(k + 3), Number(k + 4)), Confidence = Number(k + 5) };
                }
                all.Add(Number(0), pose);
            }
            return all;
        }
    }
}
