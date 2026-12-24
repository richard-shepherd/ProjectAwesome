using System;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// Watches the webcam named in the settings and keeps the latest body pose found in its pictures. Another camera
    /// fills in while that one is missing. Cameras can be plugged in and unplugged while it runs.
    /// </summary>
    public sealed class Webcam : MonoBehaviour
    {
        private const float LookEverySeconds = 3, QuietSeconds = 8;

        private Settings _settings;
        private WebCamTexture _camera;
        private PoseTracker _tracker;
        private Color32[] _pixels;
        private long _resultNumber;
        private double _lastPicture, _lastLook, _lastResult, _opened;
        private float _pictureGap, _resultGap;

        /// <summary>As the tracker gave it, without any smoothing of ours.</summary>
        public BodyPose Pose { get; } = new BodyPose();
        /// <summary>While a recording fills in the pose, what the webcam sees is left out.</summary>
        public bool Held { get; set; }
        private readonly BodyPose _unused = new BodyPose();
        public Texture Picture => HasPicture ? _camera : null;
        public string Status { get; private set; } = "Starting the webcam";
        public float PicturesPerSecond => _pictureGap > 0 ? 1 / _pictureGap : 0;
        public float ResultsPerSecond => _resultGap > 0 ? 1 / _resultGap : 0;
        /// <summary>Averages, in milliseconds: time spent on each picture, and time from its arrival to being used.</summary>
        public float WorkMs { get; private set; }
        public float DelayMs { get; private set; }

        // Unity reports a 16 by 16 picture until the first real one arrives.
        private bool HasPicture => _camera != null && _camera.width > 16;

        public void Begin(Settings settings)
        {
            _settings = settings;
            try { _tracker = new PoseTracker(settings.LoadPoseModel()); }
            catch (Exception e)
            {
                Status = "No body tracking: " + e.Message;
                Debug.LogException(e);
                return;
            }
            Look();
        }

        private void Update()
        {
            if (_tracker == null) return;
            if (_tracker.Failure != null) { Status = "Body tracking stopped: " + _tracker.Failure; return; }
            double now = PoseTracker.Now;
            if (HasPicture && _camera.didUpdateThisFrame)
            {
                Average(ref _pictureGap, (float)(now - _lastPicture));
                _lastPicture = now;
                int size = _camera.width * _camera.height;
                if (_pixels == null || _pixels.Length != size) _pixels = new Color32[size];
                _camera.GetPixels32(_pixels);
                _tracker.Submit(_pixels, _camera.width, _camera.height, now);
                Status = $"{_camera.deviceName}, {_camera.width} x {_camera.height}";
            }
            if (_tracker.TryGet(Held ? _unused : Pose, ref _resultNumber, out float work))
            {
                Average(ref _resultGap, (float)(now - _lastResult));
                _lastResult = now;
                WorkMs = Mathf.Lerp(WorkMs, work, 0.05f);
                DelayMs = Mathf.Lerp(DelayMs, (float)(now - (Held ? _unused : Pose).Time) * 1000, 0.05f);
            }
            if (now - _lastLook > LookEverySeconds) Look();
        }

        /// <summary>Switches camera if the one we want has appeared, or the one in use has gone quiet.</summary>
        private void Look()
        {
            double now = _lastLook = PoseTracker.Now;
            // A camera can take some seconds to start, so it is given time before being tried again.
            bool quiet = _camera == null || now - Math.Max(_lastPicture, _opened) > QuietSeconds;
            if (quiet && !Held) Pose.Found = false;
            else if (IsWanted(_camera.deviceName)) return;

            var names = Array.ConvertAll(WebCamTexture.devices, d => d.name);
            int choice = CameraChoice.Choose(names, _settings.camera);
            if (choice < 0) { Close(); Status = "No webcam found"; return; }
            if (!quiet && _camera.deviceName == names[choice]) return;
            Close();
            Status = "Waiting for " + names[choice];
            _camera = new WebCamTexture(names[choice], _settings.cameraWidth, _settings.cameraHeight, _settings.cameraRate);
            _camera.Play();
            _opened = now;
        }

        private bool IsWanted(string name) =>
            !string.IsNullOrEmpty(_settings.camera) && name.IndexOf(_settings.camera, StringComparison.OrdinalIgnoreCase) >= 0;

        private static void Average(ref float average, float value)
        {
            if (value < 1) average = average <= 0 ? value : Mathf.Lerp(average, value, 0.05f);
        }

        private void Close()
        {
            if (_camera == null) return;
            _camera.Stop();
            Destroy(_camera);
            _camera = null;
        }

        private void OnDestroy()
        {
            Close();
            _tracker?.Dispose();
        }
    }
}
