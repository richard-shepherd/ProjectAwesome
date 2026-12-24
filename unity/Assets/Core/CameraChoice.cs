using System;

namespace ProjectAwesome.Core
{
    public static class CameraChoice
    {
        /// <summary>
        /// Which camera to use: the one asked for, or else any that is not built in, or else the first. The name need
        /// only be part of the camera's name. Returns -1 if there are none.
        /// </summary>
        public static int Choose(string[] cameras, string wanted)
        {
            int found = string.IsNullOrEmpty(wanted) ? -1 : Array.FindIndex(cameras, c => c.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0);
            if (found >= 0) return found;
            int external = Array.FindIndex(cameras, c => c.IndexOf("Integrated", StringComparison.OrdinalIgnoreCase) < 0);
            return external >= 0 ? external : cameras.Length > 0 ? 0 : -1;
        }
    }
}
