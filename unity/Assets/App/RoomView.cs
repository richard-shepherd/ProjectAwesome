using System.Collections.Generic;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// Films the 3D world through each wall and the ceiling, then shows the five pictures on the monitor:
    /// either on the walls of a simulated room, or unfolded flat.
    /// </summary>
    public sealed class RoomView : MonoBehaviour
    {
        public const int WorldLayer = 8;
        private const int RoomLayer = 9, FlatLayer = 10;

        private Room _room;
        private FlatLayout _layout;
        private Camera _monitor;
        private float _yaw, _pitch;
        private readonly List<Material> _materials = new List<Material>();
        private bool _guides = true;

        public bool Flat { get; private set; }

        public void Build(Room room, int pixelsPerMetre)
        {
            _room = room;
            _layout = new FlatLayout(room, 0.08f);
            var shader = Resources.Load<Shader>("SurfaceDisplay");
            foreach (var surface in Room.Surfaces)
            {
                var frame = room.Frame(surface);
                var picture = new RenderTexture(Mathf.RoundToInt(frame.Width * pixelsPerMetre), Mathf.RoundToInt(frame.Height * pixelsPerMetre), 0, RenderTextureFormat.ARGBHalf)
                {
                    name = surface.ToString(), filterMode = FilterMode.Trilinear, useMipMap = true, autoGenerateMips = true, anisoLevel = 8
                };
                AddSurfaceCamera(surface, frame, picture);

                var material = new Material(shader) { mainTexture = picture };
                material.SetVector("_Metres", new Vector4(frame.Width, frame.Height));
                _materials.Add(material);
                AddQuad(surface + " in room", RoomLayer, material, frame.Point(0, 0).ToUnity(), frame.Point(1, 0).ToUnity(), frame.Point(0, 1).ToUnity(), frame.Point(1, 1).ToUnity());
                var r = _layout.Rect(surface);
                AddQuad(surface + " flat", FlatLayer, material, new Vector3(r.x, r.y), new Vector3(r.x + r.width, r.y), new Vector3(r.x, r.y + r.height), new Vector3(r.x + r.width, r.y + r.height));
            }

            _monitor = new GameObject("Monitor").AddComponent<Camera>();
            _monitor.transform.SetParent(transform, false);
            _monitor.clearFlags = CameraClearFlags.SolidColor;
            _monitor.backgroundColor = Color.black;
            _monitor.nearClipPlane = 0.05f;
            _monitor.farClipPlane = 50;
            _monitor.depth = 10;
            ApplyGuides();
            ApplyView();
        }

        public void ToggleFlat() { Flat = !Flat; ApplyView(); }
        public void ToggleGuides() { _guides = !_guides; ApplyGuides(); }

        public void Look(float yaw, float pitch)
        {
            if (Flat) return;
            _yaw = Mathf.Repeat(_yaw + yaw, 360);
            _pitch = Mathf.Clamp(_pitch + pitch, -85, 40);
            ApplyView();
        }

        public void LookAhead() { _yaw = 0; _pitch = 0; ApplyView(); }

        /// <summary>The direction from the eye to whatever is under a point on the monitor.</summary>
        public bool TryPointing(Vector3 screen, out Vector3 direction)
        {
            if (!Flat)
            {
                direction = _monitor.ScreenPointToRay(screen).direction;
                return true;
            }
            FitFlat();
            var p = _monitor.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 1));
            bool found = _layout.TryDirection(p.x, p.y, out var d);
            direction = d.ToUnity();
            return found;
        }

        private void LateUpdate()
        {
            if (Flat) FitFlat();
        }

        private void ApplyGuides()
        {
            foreach (var m in _materials) m.SetFloat("_Guides", _guides ? 1 : 0);
        }

        private void ApplyView()
        {
            // The flat view shrinks the pictures, so it needs their smaller copies (mipmaps). In the room those only
            // blur the lines, and make them jagged where a surface is seen at a slant.
            foreach (var m in _materials) m.mainTexture.mipMapBias = Flat ? 0 : -8;
            _monitor.orthographic = Flat;
            _monitor.cullingMask = 1 << (Flat ? FlatLayer : RoomLayer);
            if (Flat) { FitFlat(); return; }
            _monitor.fieldOfView = 75;
            _monitor.transform.SetPositionAndRotation(_room.Eye.ToUnity(), Quaternion.Euler(_pitch, _yaw, 0));
        }

        private void FitFlat()
        {
            _monitor.transform.SetPositionAndRotation(new Vector3(_layout.Width / 2, _layout.Height / 2, -10), Quaternion.identity);
            _monitor.orthographicSize = 0.52f * Mathf.Max(_layout.Height, _layout.Width / _monitor.aspect);
        }

        private void AddSurfaceCamera(Surface surface, SurfaceFrame frame, RenderTexture picture)
        {
            var cam = new GameObject(surface + " camera").AddComponent<Camera>();
            cam.transform.SetParent(transform, false);
            cam.transform.SetPositionAndRotation(_room.Eye.ToUnity(), Quaternion.LookRotation(frame.Outward.ToUnity(), frame.Up.ToUnity()));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 1 << WorldLayer;
            cam.allowMSAA = false;
            cam.targetTexture = picture;
            const float near = 0.05f, far = 100;
            cam.nearClipPlane = near;
            cam.farClipPlane = far;
            var e = _room.ViewExtents(surface);
            cam.projectionMatrix = Matrix4x4.Frustum(e.left * near, e.right * near, e.bottom * near, e.top * near, near, far);
        }

        private void AddQuad(string label, int layer, Material material, Vector3 bottomLeft, Vector3 bottomRight, Vector3 topLeft, Vector3 topRight)
        {
            var mesh = new Mesh
            {
                name = label,
                vertices = new[] { bottomLeft, bottomRight, topLeft, topRight },
                uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) },
                triangles = new[] { 0, 2, 1, 1, 2, 3 }
            };
            var quad = new GameObject(label) { layer = layer };
            quad.transform.SetParent(transform, false);
            quad.AddComponent<MeshFilter>().sharedMesh = mesh;
            quad.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
