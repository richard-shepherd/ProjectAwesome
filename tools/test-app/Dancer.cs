using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// A made-up person for testing without the webcam. It follows a list of steps, saves pictures and quits. Only the
    /// copy that build.sh makes contains it, never the real app. The steps are described in README.md.
    /// </summary>
    [DefaultExecutionOrder(-100)] // so that the pose is ready before App uses it
    public sealed class Dancer : MonoBehaviour
    {
        private App _app;
        private MusicPlayer _music;
        private BodyPose _pose;
        private string _folder, _dance = "still";
        private float _since;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin() => new GameObject("Dancer").AddComponent<Dancer>();

        private void Awake()
        {
            AudioListener.volume = 0;
            Application.runInBackground = true;
            Application.logMessageReceived += (message, stack, type) => { if (type == LogType.Exception) Application.Quit(2); };
        }

        private IEnumerator Start()
        {
            _folder = Argument("-out");
            string[] steps = File.ReadAllLines(Argument("-steps"));
            while (FindAnyObjectByType<Webcam>() == null) yield return null;
            _app = FindAnyObjectByType<App>();
            _music = FindAnyObjectByType<MusicPlayer>();
            _pose = FindAnyObjectByType<Webcam>().Pose;
            FindAnyObjectByType<TrackingPanel>().enabled = false;
            while (_music.Status != null) yield return null;

            foreach (string line in steps)
            {
                string[] p = line.Split('#')[0].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 0) continue;
                switch (p[0])
                {
                    case "at": _music.Go(Number(p, 1)); yield return null; break;
                    case "until": while (_music.Time < Number(p, 1)) yield return null; break;
                    case "ready": yield return null; while (_music.Status != null) yield return null; break;
                    case "song": typeof(App).GetMethod("ChangeTo", Hidden).Invoke(_app, new object[] { p[1] }); yield return null; while (_music.Status != null) yield return null; break;
                    case "wait": yield return new WaitForSeconds(Number(p, 1)); break;
                    case "dance": _dance = p[1]; _since = Time.time; break;
                    case "press": Press(p[1]); break;
                    case "look": FindAnyObjectByType<RoomView>().Look(Number(p, 1), p.Length > 2 ? Number(p, 2) : 0); break;
                    case "ahead": FindAnyObjectByType<RoomView>().LookAhead(); break;
                    case "zoom": Zoom(Number(p, 1), p.Length > 2 ? Number(p, 2) : 10); break;
                    case "shot": yield return new WaitForEndOfFrame(); Save(p[1]); break;
                    case "fps": yield return Measure(Number(p, 1), p[2]); break;
                    default: throw new ArgumentException($"Unknown step: {line}");
                }
            }
            Application.Quit(0);
        }

        /// <summary>Does what a key does in the app.</summary>
        private void Press(string what)
        {
            var room = Private<RoomEffects>("_room");
            var avatar = Private<AvatarEffect>("_avatar");
            var performance = Private<Performance>("_performance");
            switch (what)
            {
                case "paint": room.Plan.Paint.Toggle(); break;
                case "fireworks": room.Plan.Fireworks.Toggle(); break;
                case "beams": room.Plan.Beams.Toggle(); break;
                case "stars": room.Plan.Stars.Toggle(); break;
                case "flies": room.Plan.Flies.Toggle(); break;
                case "dancers": room.Plan.Dancers.Toggle(); break;
                case "erupt": room.Erupt(); break;
                case "avatar": avatar.Wanted = !avatar.Wanted; break;
                case "petals": avatar.Change.Swap(); break;
                case "fire": avatar.Fire.Toggle(); break;
                case "lightning": room.Plan.Lightning.Toggle(); break;
                case "cracks": room.Plan.Cracks.Toggle(); break;
                case "flames": room.Plan.Flames.Toggle(); break;
                case "embers": room.Plan.Embers.Toggle(); break;
                case "wings": room.Plan.Wings.Toggle(); break;
                case "menu": Private<SongMenu>("_menu").Toggle(); break;
                case "sea": room.Plan.Sea.Toggle(); break;
                case "dive": typeof(App).GetMethod("Dive", Hidden).Invoke(_app, null); break;
                case "surf": room.Plan.Surf.Toggle(); break;
                case "fish": room.Plan.Fish.Toggle(); break;
                case "gulls": room.Plan.Gulls.Toggle(); break;
                case "motes": room.Plan.Motes.Toggle(); break;
                case "matter": avatar.Matter.Next(); break;
                case "wave": room.Wave(avatar); break;
                case "shatter": room.Shatter(); break;
                case "song": typeof(App).GetMethod("NextSong", Hidden).Invoke(_app, null); break;
                case "record": performance.Record(); break;
                case "play": if (!performance.Play()) throw new InvalidOperationException("Nothing to play back"); break;
                case "flat": FindAnyObjectByType<RoomView>().ToggleFlat(); break;
                case "free": typeof(App).GetMethod("SwitchMode", Hidden).Invoke(_app, null); break;
                case "help": Field("_help").SetValue(_app, !Private<bool>("_help")); break;
                default: throw new ArgumentException($"Nothing to press called {what}");
            }
        }

        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private static FieldInfo Field(string name) => typeof(App).GetField(name, Hidden) ?? throw new MissingFieldException("App", name);
        private T Private<T>(string name) => (T)Field(name).GetValue(_app);

        private static string Argument(string name)
        {
            string[] all = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(all, name);
            return i >= 0 && i + 1 < all.Length ? all[i + 1] : throw new ArgumentException($"{name} is missing");
        }

        private static float Number(string[] parts, int i) => float.Parse(parts[i], CultureInfo.InvariantCulture);

        private static void Zoom(float degrees, float down)
        {
            foreach (var camera in Camera.allCameras)
            {
                if (camera.name != "Monitor") continue;
                camera.fieldOfView = degrees;
                camera.transform.rotation = Quaternion.Euler(down, 0, 0);
            }
        }

        /// <summary>Saves the raw picture, because the project has no PNG module. png.py turns it into a PNG file.</summary>
        private void Save(string name)
        {
            var picture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            File.WriteAllBytes(Path.Combine(_folder, $"{name}_{Screen.width}x{Screen.height}.raw"), picture.GetRawTextureData());
            Destroy(picture);
        }

        private IEnumerator Measure(float seconds, string name)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return new WaitForSeconds(0.5f);
            int first = Time.frameCount;
            float start = Time.realtimeSinceStartup, worst = 0;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                yield return null;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            }
            float average = (Time.frameCount - first) / (Time.realtimeSinceStartup - start);
            File.AppendAllText(Path.Combine(_folder, "fps.txt"), FormattableString.Invariant($"  {name}: {average:0} frames per second, worst frame {worst * 1000:0} ms\n"));
            QualitySettings.vSyncCount = 1;
        }

        private void Update()
        {
            if (_pose == null) return;
            var app = Private<Performance>("_performance");
            if (app != null && app.Playing) return; // the recording moves the body instead
            _pose.Found = _dance != "gone";
            _pose.Aspect = 16 / 9f;

            // Places are in shoulder widths from the point between the shoulders. The left hand is on the left of the picture.
            float t = Time.time - _since, sway = 0.12f * Mathf.Sin(2 * t);
            Vector2 left = new Vector2(-0.65f, -1.5f), right = new Vector2(0.65f, -1.5f);
            switch (_dance)
            {
                case "gone": break;
                case "still": sway = 0; break;
                case "sway":
                    left = new Vector2(-1.2f + 0.3f * Mathf.Sin(2 * t), -0.6f + 0.4f * Mathf.Cos(2 * t));
                    right = new Vector2(1.2f + 0.3f * Mathf.Sin(2 * t), -0.6f - 0.4f * Mathf.Cos(2 * t));
                    break;
                case "low": // sweeping along the foot of the wall
                    left = new Vector2(-Mathf.Lerp(0.3f, 1.9f, Smooth(Mathf.PingPong(t / 2.6f, 1))), -1.2f);
                    right = new Vector2(Mathf.Lerp(-0.4f, 1.9f, Smooth(Mathf.PingPong(t / 2.2f, 1))), -1.2f);
                    break;
                case "lift": // both hands up again and again, moving outwards
                {
                    float cycle = t % 1.8f, x = 0.4f + 1.3f * Mathf.PingPong(t / 5, 1);
                    float y = cycle > 1.1f ? Mathf.Lerp(1.3f, -1.1f, (cycle - 1.1f) / 0.7f) : Mathf.Lerp(-1.1f, 1.3f, Smooth(cycle / 0.9f));
                    left = new Vector2(-x, y);
                    right = new Vector2(x, y);
                    break;
                }
                case "throw": // one hand after the other, quickly up and slowly down
                {
                    float cycle = t % 1.3f, x = 0.5f + 1.1f * Mathf.Abs(Mathf.Sin(t * 0.7f));
                    float y = cycle < 0.3f ? Mathf.Lerp(-1.1f, 1, Smooth(cycle / 0.3f)) : Mathf.Lerp(1, -1.1f, cycle - 0.3f);
                    if ((int)(t / 1.3f) % 2 == 0) right = new Vector2(x, y); else left = new Vector2(-x, y);
                    break;
                }
                case "hold": // one hand held out calmly
                    sway = 0;
                    right = new Vector2(1.1f, -0.1f);
                    break;
                case "cross": // arms crossed
                    sway = 0;
                    left = new Vector2(0.45f, -0.5f);
                    right = new Vector2(-0.45f, -0.6f);
                    break;
                case "wide": // turning a big wheel
                {
                    float turn = 0.8f * Mathf.Sin(t);
                    left = new Vector2(-1.7f * Mathf.Cos(turn), -0.2f - 1.2f * Mathf.Sin(turn));
                    right = new Vector2(1.7f * Mathf.Cos(turn), -0.2f + 1.2f * Mathf.Sin(turn));
                    break;
                }
                case "palms": // palms together in front of the chest
                    sway = 0;
                    left = new Vector2(-0.12f, -0.45f);
                    right = new Vector2(0.12f, -0.45f);
                    break;
                case "point": // the right hand held out to the side, and the left one down
                    sway = 0;
                    right = new Vector2(0.8f, -0.4f);
                    break;
                case "lean": // from side to side, with the arms out, as on a surfboard
                {
                    sway = 0.45f * Mathf.Sin(1.3f * t);
                    left = new Vector2(-1.4f, -0.3f - 0.7f * Mathf.Sin(1.3f * t));
                    right = new Vector2(1.4f, -0.3f + 0.7f * Mathf.Sin(1.3f * t));
                    break;
                }
                case "close": // hands near each other, moving from side to side
                    left = new Vector2(-0.4f + 0.5f * Mathf.Sin(t), -0.2f);
                    right = new Vector2(0.4f + 0.5f * Mathf.Sin(t), -0.2f);
                    break;
                default: throw new ArgumentException($"Unknown dance: {_dance}");
            }
            Stand(sway, left, right);
        }

        private static float Smooth(float x) => Mathf.SmoothStep(0, 1, x);

        private void Stand(float sway, Vector2 left, Vector2 right)
        {
            for (int i = 0; i < _pose.Points.Length; i++) Put((BodyPart)i, sway, 0.65f); // the rest of the face
            Put(BodyPart.Nose, sway * 1.4f, 0.62f);
            Put(BodyPart.LeftEar, sway * 1.3f - 0.2f, 0.68f);
            Put(BodyPart.RightEar, sway * 1.3f + 0.2f, 0.68f);
            Put(BodyPart.LeftShoulder, sway - 0.5f, 0);
            Put(BodyPart.RightShoulder, sway + 0.5f, 0);
            Put(BodyPart.LeftElbow, (sway - 0.5f + left.x) / 2 - 0.15f, left.y / 2);
            Put(BodyPart.RightElbow, (sway + 0.5f + right.x) / 2 + 0.15f, right.y / 2);
            Put(BodyPart.LeftWrist, left.x + sway, left.y);
            Put(BodyPart.RightWrist, right.x + sway, right.y);
            Put(BodyPart.LeftIndex, left.x * 1.1f + sway, left.y * 1.1f);
            Put(BodyPart.RightIndex, right.x * 1.1f + sway, right.y * 1.1f);
            Put(BodyPart.LeftHip, -0.32f + sway * 0.5f, -1.4f);
            Put(BodyPart.RightHip, 0.32f + sway * 0.5f, -1.4f);
            Put(BodyPart.LeftKnee, -0.35f, -2.5f);
            Put(BodyPart.RightKnee, 0.35f, -2.5f);
            Put(BodyPart.LeftAnkle, -0.36f, -3.6f);
            Put(BodyPart.RightAnkle, 0.36f, -3.6f);
            Put(BodyPart.LeftFoot, -0.5f, -3.7f);
            Put(BodyPart.RightFoot, 0.5f, -3.7f);
        }

        private void Put(BodyPart part, float x, float y)
        {
            const float width = 0.13f; // of the shoulders, as a share of the picture's height
            _pose.Points[(int)part] = new BodyPoint
            {
                Picture = new System.Numerics.Vector2(0.5f + x * width / _pose.Aspect, 0.62f + y * width),
                Confidence = 1
            };
        }
    }
}
