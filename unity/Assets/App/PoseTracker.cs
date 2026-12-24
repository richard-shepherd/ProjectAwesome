using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Mediapipe;
using Mediapipe.Tasks.Core;
using Mediapipe.Tasks.Vision.Core;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// Finds a person's body in pictures, using MediaPipe. It works on its own thread, so drawing never waits for it.
    /// If pictures arrive faster than it can work, it skips to the newest.
    /// </summary>
    public sealed class PoseTracker : IDisposable
    {
        private static readonly ImageFrame.Deleter KeepPixels = Keep;

        private readonly object _lock = new object();
        private readonly AutoResetEvent _wake = new AutoResetEvent(false);
        private readonly Thread _thread;
        private readonly BodyPose _latest = new BodyPose();
        private byte[] _model;
        private Color32[] _waiting;
        private int _width, _height;
        private double _waitingTime;
        private bool _hasWaiting;
        private long _resultNumber;
        private float _workMs;
        private string _failure;
        private volatile bool _stop;

        public PoseTracker(byte[] model)
        {
            _model = model;
            _thread = new Thread(Work) { IsBackground = true, Name = "Pose tracking" };
            _thread.Start();
        }

        /// <summary>The clock that pictures and results are timed by, in seconds.</summary>
        public static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

        /// <summary>Set if tracking has had to stop.</summary>
        public string Failure { get { lock (_lock) return _failure; } }

        /// <summary>Hands over a picture, bottom row first as Unity has it. The array is copied.</summary>
        public void Submit(Color32[] pixels, int width, int height, double time)
        {
            lock (_lock)
            {
                if (_waiting == null || _waiting.Length != width * height) _waiting = new Color32[width * height];
                Array.Copy(pixels, _waiting, width * height);
                _width = width; _height = height; _waitingTime = time;
                _hasWaiting = true;
            }
            _wake.Set();
        }

        /// <summary>Copies out the newest result and the time spent on it, if there has been one since the given number.</summary>
        public bool TryGet(BodyPose pose, ref long number, out float workMs)
        {
            lock (_lock)
            {
                workMs = _workMs;
                if (_resultNumber == number) return false;
                number = _resultNumber;
                pose.CopyFrom(_latest);
                return true;
            }
        }

        public void Dispose()
        {
            _stop = true;
            _wake.Set();
            // The tracker must be gone before Unity reloads our code.
            if (_thread.Join(5000)) _wake.Dispose();
        }

        private void Work()
        {
            try
            {
                var options = new PoseLandmarkerOptions(new BaseOptions(modelAssetBuffer: _model), RunningMode.VIDEO);
                using var landmarker = PoseLandmarker.CreateFromOptions(options);
                _model = null;
                Track(landmarker);
            }
            catch (Exception e)
            {
                lock (_lock) _failure = e.Message;
                UnityEngine.Debug.LogException(e);
            }
        }

        private void Track(PoseLandmarker landmarker)
        {
            var result = PoseLandmarkerResult.Alloc(1);
            var pose = new BodyPose();
            Color32[] picture = null;
            var pin = default(GCHandle);
            long lastStamp = -1;
            double start = Now;
            try
            {
                while (true)
                {
                    _wake.WaitOne();
                    if (_stop) return;
                    int width, height;
                    lock (_lock)
                    {
                        if (!_hasWaiting) continue;
                        _hasWaiting = false;
                        width = _width; height = _height;
                        pose.Time = _waitingTime;
                        pose.Aspect = (float)width / height;
                        if (picture == null || picture.Length != width * height)
                        {
                            if (pin.IsAllocated) pin.Free();
                            picture = new Color32[width * height];
                            pin = GCHandle.Alloc(picture, GCHandleType.Pinned);
                        }
                        // MediaPipe wants the top row first.
                        for (int y = 0; y < height; y++) Array.Copy(_waiting, y * width, picture, (height - 1 - y) * width, width);
                    }

                    double began = Now;
                    // Times must always increase, or MediaPipe refuses the picture.
                    lastStamp = Math.Max(lastStamp + 1, (long)((pose.Time - start) * 1000));
                    using (var image = new Image(ImageFormat.Types.Format.Srgba, width, height, width * 4, pin.AddrOfPinnedObject(), KeepPixels))
                        pose.Found = landmarker.TryDetectForVideo(image, lastStamp, null, ref result) && Fill(pose, result);
                    double ended = Now;

                    lock (_lock)
                    {
                        _latest.CopyFrom(pose);
                        _workMs = (float)((ended - began) * 1000);
                        _resultNumber++;
                    }
                }
            }
            finally { if (pin.IsAllocated) pin.Free(); }
        }

        private static bool Fill(BodyPose pose, in PoseLandmarkerResult result)
        {
            if (result.poseLandmarks == null || result.poseLandmarks.Count == 0) return false;
            var picture = result.poseLandmarks[0].landmarks;
            var metres = result.poseWorldLandmarks[0].landmarks;
            for (int i = 0; i < BodyPose.PartCount; i++)
                pose.SetFromMediaPipe(i, new System.Numerics.Vector2(picture[i].x, picture[i].y),
                    new System.Numerics.Vector3(metres[i].x, metres[i].y, metres[i].z), picture[i].visibility ?? 0);
            return true;
        }

        // We keep the picture's memory ourselves, so there is nothing to do when MediaPipe has finished with it.
        [AOT.MonoPInvokeCallback(typeof(ImageFrame.Deleter))]
        private static void Keep(IntPtr pixels) { }
    }
}
