using System;
using System.Collections;
using System.IO;
using ProjectAwesome.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace ProjectAwesome.App
{
    /// <summary>Plays the track, and says what the music is doing at each moment.</summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        private Track _track;
        private TrackTimeline _timeline;
        private AudioSource _source;
        private readonly SmoothClock _clock = new SmoothClock();
        private bool _playing;

        public string Title => _track.title;
        /// <summary>Added to the time used for visuals, to line them up with what is heard.</summary>
        public float VisualOffset { get; set; }
        /// <summary>From 0 for silence to 1, for fading between songs.</summary>
        public float Volume { set { if (_source != null) _source.volume = value; } }
        public string Status { get; private set; } = "Loading music...";
        public bool Paused => _source.clip != null && !_playing;

        public void Load(Track track, string folder)
        {
            var timeline = new TrackTimeline(track);
            _track = track;
            _timeline = timeline;
            StopAllCoroutines();
            if (_source == null) _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0;
            _source.Stop();
            if (_source.clip != null) Destroy(_source.clip);
            _source.clip = null;
            _playing = false;
            Status = "Loading music...";
            _clock.Reset(track.startAt);
            StartCoroutine(LoadClip(Path.Combine(folder, track.file)));
        }

        private IEnumerator LoadClip(string path)
        {
            if (!File.Exists(path))
            {
                Status = "Music file not found: " + path;
                Debug.LogError(Status);
                yield break;
            }
            using (var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, AudioType.MPEG))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Status = "Could not load the music: " + request.error;
                    Debug.LogError(Status);
                    yield break;
                }
                _source.clip = DownloadHandlerAudioClip.GetContent(request);
            }
            Status = null;
            Seek(_track.startAt);
            _source.Play();
            _playing = true;
        }

        public MusicState Tick(float dt)
        {
            if (_source.clip != null && _playing)
            {
                float at = _source.timeSamples / (float)_source.clip.frequency;
                if (at >= _track.endAt || !_source.isPlaying)
                {
                    Seek(_track.startAt);
                    if (!_source.isPlaying) _source.Play();
                    at = _track.startAt;
                }
                _clock.Update(at, dt, true);
            }
            return _timeline.At(_clock.Time + VisualOffset);
        }

        public void TogglePause()
        {
            if (_source.clip == null) return;
            _playing = !_playing;
            if (_playing) _source.UnPause(); else _source.Pause();
        }

        public void Skip(float seconds)
        {
            if (_source.clip != null) Seek(_clock.Time + seconds);
        }

        /// <summary>Goes to a time in the song, and plays from there.</summary>
        public void Go(float time)
        {
            if (_source.clip == null) return;
            Seek(time);
            if (!_playing) TogglePause();
        }

        /// <summary>Where the song has got to, in seconds.</summary>
        public float Time => _clock.Time;

        private void Seek(float time)
        {
            time = Mathf.Clamp(time, _track.startAt, Mathf.Min(_track.endAt, _source.clip.length) - 0.5f);
            _source.timeSamples = (int)(time * _source.clip.frequency);
            _clock.Reset(time);
        }
    }
}
