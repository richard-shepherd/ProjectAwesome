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

        public static Settings Load() => Read<Settings>("settings.json");
        public Track LoadTrack() => Read<Track>("tracks/" + track + ".json");

        private static T Read<T>(string name) =>
            JsonUtility.FromJson<T>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, name)));
    }
}
