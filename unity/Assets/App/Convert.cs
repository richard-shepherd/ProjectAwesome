namespace ProjectAwesome.App
{
    /// <summary>Between the core's vectors and Unity's. Both use the same axes.</summary>
    internal static class Convert
    {
        public static UnityEngine.Vector3 ToUnity(this System.Numerics.Vector3 v) => new UnityEngine.Vector3(v.X, v.Y, v.Z);
        public static System.Numerics.Vector3 ToCore(this UnityEngine.Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);
    }
}
