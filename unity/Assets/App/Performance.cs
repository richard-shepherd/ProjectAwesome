using System;
using System.IO;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// Records how the person moves, and plays it back in time with the song, so that they can watch their own
    /// performance. Recordings are kept in the user's own application data, outside the project.
    /// </summary>
    internal sealed class Performance
    {
        private const float Gap = 1 / 60f, LongestSeconds = 600;

        private readonly BodyPose _pose;
        private readonly MusicPlayer _music;
        private Recording _recording, _playing;
        private float _time, _lastAdded;
        private string _message;

        public Performance(BodyPose pose, MusicPlayer music, string track) { _pose = pose; _music = music; _track = track; }

        private const string FirstTrack = "i-feel-love";
        private readonly string _track;

        /// <summary>Whether a recording belongs to this track. Its name ends with it, except for the earliest ones.</summary>
        private bool IsMine(string file)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            return name.Length > DateFormat.Length ? name.EndsWith(" " + _track, StringComparison.Ordinal) : _track == FirstTrack;
        }
        private const string DateFormat = "yyyy-MM-dd HH-mm-ss";

        public bool Playing => _playing != null;
        public string Status => _recording != null ? $"Recording, {_time:0} s (R to stop)" : _playing != null ? $"Playing back, {_time:0} of {_playing.Seconds:0} s (Y to stop)" : _message;

        private static string Folder => Path.Combine(Application.persistentDataPath, "recordings");

        public void Record()
        {
            if (_recording != null) { Save(); return; }
            _playing = null;
            _recording = new Recording(_music.Time);
            _time = 0;
            _lastAdded = -1;
        }

        /// <summary>Starts or stops the latest recording. True if it started.</summary>
        public bool Play()
        {
            if (_recording != null) Save();
            if (_playing != null) { Stop(); return false; }
            try
            {
                var files = Directory.Exists(Folder) ? Array.FindAll(Directory.GetFiles(Folder, "*.txt"), IsMine) : Array.Empty<string>();
                if (files.Length == 0) { _message = "Nothing has been recorded with this song yet (R to record)"; return false; }
                Array.Sort(files, StringComparer.Ordinal); // named by date
                using (var from = new StreamReader(files[files.Length - 1])) _playing = Recording.Load(from);
            }
            catch (Exception e) when (e is IOException || e is FormatException || e is UnauthorizedAccessException)
            {
                _message = "Could not play the recording: " + e.Message;
                return false;
            }
            _message = null;
            _time = 0;
            _music.Go(_playing.SongTime);
            return true;
        }

        public void Tick(float dt)
        {
            if (_music.Paused) return;
            _time += dt;
            if (_recording != null)
            {
                if (_time - _lastAdded >= Gap) { _recording.Add(_time, _pose); _lastAdded = _time; }
                if (_time > LongestSeconds) Save();
            }
            else if (_playing != null && !_playing.Play(_time, _pose)) Stop();
        }

        private void Stop()
        {
            _playing = null;
            _pose.Found = false;
        }

        public void Save()
        {
            var done = _recording;
            _recording = null;
            if (done == null || done.Count == 0) return;
            try
            {
                Directory.CreateDirectory(Folder);
                using (var to = new StreamWriter(Path.Combine(Folder, DateTime.Now.ToString(DateFormat) + " " + _track + ".txt"))) done.Save(to);
                _message = $"Recorded {done.Seconds:0} s (Y to play it back)";
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { _message = "Could not save the recording: " + e.Message; }
        }
    }
}
