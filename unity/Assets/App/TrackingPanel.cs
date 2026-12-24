using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>Shows what the webcam tracking sees: a stick figure, over the mirrored picture if wanted.</summary>
    public sealed class TrackingPanel : MonoBehaviour
    {
        private enum Show { Picture, FigureOnly, Nothing }

        private const float HeightOfScreen = 0.55f, Sure = 0.5f;
        private static readonly Color Left = new Color(0.3f, 0.8f, 1), Right = new Color(1, 0.6f, 0.2f), Middle = Color.white;

        private Show _show;

        public Webcam Webcam { get; set; }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.C)) _show = (Show)(((int)_show + 1) % 3);
        }

        private void OnGUI()
        {
            if (_show == Show.Nothing || Event.current.type != EventType.Repaint) return;
            float scale = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            var picture = Webcam.Picture;
            float aspect = picture != null ? (float)picture.width / picture.height : 16 / 9f;
            float height = Screen.height / scale * HeightOfScreen, width = height * aspect;
            var area = new Rect(Screen.width / scale - width - 16, Screen.height / scale - height - 40, width, height);

            if (_show == Show.Picture && picture != null)
            {
                GUI.color = new Color(0.6f, 0.6f, 0.6f);
                GUI.DrawTextureWithTexCoords(area, picture, new Rect(1, 0, -1, 1));
                GUI.color = Color.white;
            }
            if (Webcam.Pose.Found) DrawFigure(area);
            GUI.Label(new Rect(area.x, area.yMax + 2, width, 24),
                $"{Webcam.Status}   {Webcam.PicturesPerSecond:0} pictures and {Webcam.ResultsPerSecond:0} poses a second, " +
                $"{Webcam.WorkMs:0} ms each, {Webcam.DelayMs:0} ms delay{(Webcam.Pose.Found ? "" : "   Nobody found")}");
        }

        private void DrawFigure(Rect area)
        {
            foreach (var (from, to) in BodyPose.Bones)
            {
                var a = Webcam.Pose[from];
                var b = Webcam.Pose[to];
                // Thin and faint where the tracker is only guessing.
                bool sure = Mathf.Min(a.Confidence, b.Confidence) >= Sure;
                var color = SideColor(from, to);
                color.a = sure ? 1 : 0.3f;
                Line(Place(area, a), Place(area, b), sure ? 5 : 2, color);
            }
        }

        private static Color SideColor(BodyPart from, BodyPart to)
        {
            bool left = from.ToString().StartsWith("Left") && !to.ToString().StartsWith("Right");
            bool right = from.ToString().StartsWith("Right") && !to.ToString().StartsWith("Left");
            return left ? Left : right || to == BodyPart.RightEar ? Right : Middle;
        }

        private static Vector2 Place(Rect area, in BodyPoint p) =>
            new Vector2(area.x + p.Picture.X * area.width, area.yMax - p.Picture.Y * area.height);

        private static void Line(Vector2 a, Vector2 b, float thickness, Color color)
        {
            var before = GUI.matrix;
            var d = b - a;
            // Turned about its start, inside the scaling that is already in force.
            GUI.matrix = before * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one);
            float r = thickness / 2;
            GUI.DrawTexture(new Rect(-r, -r, d.magnitude + thickness, thickness), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, r);
            GUI.matrix = before;
        }
    }
}
