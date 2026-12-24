using System;
using System.IO;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>Read from StreamingAssets/settings.json, so it can be changed without touching code.</summary>
    [Serializable]
    public sealed class Settings
    {
        public string musicFolder;
        public string track;
        public float roomWidth = 4, roomDepth = 4, roomHeight = 2.4f, eyeHeight = 1.6f;
        public int pixelsPerMetre = 360;
        /// <summary>All or part of the webcam's name.</summary>
        public string camera;
        public int cameraWidth = 1280, cameraHeight = 720, cameraRate = 30;
        /// <summary>lite, full or heavy: each is slower and more accurate than the one before.</summary>
        public string poseModel = "full";

        public static Settings Load() => Read<Settings>("settings.json");
        public Track LoadTrack() => LoadTrack(track);
        public static Track LoadTrack(string name) => Read<Track>("tracks/" + name + ".json");

        /// <summary>Every track there is an analysis for, in the order of their file names.</summary>
        public static string[] Tracks()
        {
            var all = Array.ConvertAll(Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "tracks"), "*.json"), Path.GetFileNameWithoutExtension);
            Array.Sort(all, StringComparer.Ordinal);
            return all;
        }

        /// <summary>The track after this one.</summary>
        public string NextTrack()
        {
            var all = Tracks();
            return all[(Array.IndexOf(all, track) + 1) % all.Length];
        }

        public byte[] LoadPoseModel() =>
            File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath, "models", "pose_landmarker_" + poseModel + ".bytes"));

        private static T Read<T>(string name) =>
            JsonUtility.FromJson<T>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, name)));
    }
}
