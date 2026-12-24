using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>Starts everything when Play is pressed, in any scene, and handles the keyboard.</summary>
    public sealed class App : MonoBehaviour
    {
        private RoomView _view;
        private MusicPlayer _music;
        private HandBody _hands;
        private HandsOrMouse _body;
        private LaserEffect _lasers;
        private AvatarEffect _avatar;
        private Webcam _webcam;
        private MusicState _state;
        private bool _help = true;
        private float _frameTime = 1 / 60f;
        private string _failure;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            // The scene's own camera and sound listener would get in the way of ours.
            foreach (var cam in Camera.allCameras) cam.gameObject.SetActive(false);
            new GameObject("Project Awesome").AddComponent<App>();
        }

        private void Awake()
        {
            gameObject.AddComponent<AudioListener>();
            QualitySettings.vSyncCount = 1;
            try
            {
                var settings = Settings.Load();
                var room = new Room(settings.roomWidth, settings.roomDepth, settings.roomHeight, settings.eyeHeight);
                _view = gameObject.AddComponent<RoomView>();
                _view.Build(room, settings.pixelsPerMetre);
                _lasers = new LaserEffect(room);
                _music = gameObject.AddComponent<MusicPlayer>();
                _music.Load(settings.LoadTrack(), settings.musicFolder);
                _webcam = gameObject.AddComponent<Webcam>();
                _webcam.Begin(settings);
                gameObject.AddComponent<TrackingPanel>().Webcam = _webcam;
                _avatar = new AvatarEffect(_webcam.Pose, _lasers.Petals, _lasers.Air);
                _hands = new HandBody(_webcam.Pose);
                _body = new HandsOrMouse(_hands, new MouseBody(_view), () => MouseBody.InUse);
            }
            catch (System.Exception e)
            {
                _failure = e.Message;
                Debug.LogException(e);
            }
        }

        private void Update()
        {
            if (_failure != null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _frameTime = Mathf.Lerp(_frameTime, Time.unscaledDeltaTime, 0.05f);
            Keys();
            _state = _music.Tick(dt);
            _lasers.Tick(_body.Read(dt), _state, _avatar.Change.Wish, _avatar.Formed, dt);
            _avatar.Tick(_state, dt);
        }

        private void OnDestroy()
        {
            _lasers?.Dispose();
            _avatar?.Dispose();
        }

        private string Control()
        {
            if (!_body.ByHand) return "mouse";
            return _hands.Hands == 2 ? "both hands" : _hands.Hands == 1 ? "one hand" : "hands out of sight";
        }

        private void Keys()
        {
            if (Input.GetKeyDown(KeyCode.Tab)) _view.ToggleFlat();
            if (Input.GetKeyDown(KeyCode.Space)) _lasers.Hang();
            if (Input.GetKeyDown(KeyCode.Backspace)) _lasers.Clear();
            if (Input.GetKeyDown(KeyCode.A)) _avatar.Wanted = !_avatar.Wanted;
            if (Input.GetKeyDown(KeyCode.S)) _avatar.Change.Swap();
            if (Input.GetKeyDown(KeyCode.P)) _music.TogglePause();
            if (Input.GetKeyDown(KeyCode.LeftArrow)) _music.Skip(-10);
            if (Input.GetKeyDown(KeyCode.RightArrow)) _music.Skip(10);
            if (Input.GetKeyDown(KeyCode.LeftBracket)) _music.VisualOffset -= 0.01f;
            if (Input.GetKeyDown(KeyCode.RightBracket)) _music.VisualOffset += 0.01f;
            if (Input.GetKeyDown(KeyCode.G)) _view.ToggleGuides();
            if (Input.GetKeyDown(KeyCode.H)) _help = !_help;
            if (Input.GetKeyDown(KeyCode.Home)) _view.LookAhead();
            if (Input.GetMouseButton(1)) _view.Look(Input.GetAxisRaw("Mouse X") * 3, -Input.GetAxisRaw("Mouse Y") * 3);
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if (_failure != null) { GUI.Label(new Rect(16, 16, 900, 80), "Could not start: " + _failure); return; }
            if (_music.Status != null) GUI.Label(new Rect(16, 16, 900, 40), _music.Status);
            if (!_help) return;
            GUI.color = new Color(1, 1, 1, 0.6f);
            var s = _lasers.Live;
            GUI.Label(new Rect(16, 40, 420, 400),
                "Hands: the figure follows, and quick movement opens it up\n" +
                "Hands apart or together: size\n" +
                "Turn them like a steering wheel: spin, and more or fewer loops\n" +
                "Once the figure has turned to petals: each hand, or the mouse, is wind\n\n" +
                "Mouse: the figure follows    Wheel: size\n" +
                "Hold left: sideways for spin, up or down for loops\n" +
                "Space: leave a copy hanging    Backspace: clear them\n" +
                "Hold right: look around    Home: face front\n" +
                "Tab: room or flat view    G: wall guides\n" +
                "Left / Right: skip 10 s    P: pause\n" +
                "[ and ]: visuals later or earlier\n" +
                "A: avatar on or off\n" +
                "S: switch it between light and petals, until the music next does\n" +
                "C: webcam picture, stick figure only, or neither\n" +
                "H: hide this\n\n" +
                $"{_state.Section?.name}  {(int)_state.Time / 60}:{(int)_state.Time % 60:00}{(_music.Paused ? "  (paused)" : "")}\n" +
                $"Visual offset {_music.VisualOffset * 1000:0} ms    {1 / _frameTime:0} frames per second\n" +
                $"Control: {Control()}\n" +
                $"Avatar: {(_avatar.Change.Petals ? "petals" : "light")}, {(_avatar.Change.ByHand ? "chosen by you" : "chosen by the music")}\n" +
                $"Loops {s.Loops:0.0}  size {s.Size:0.00} m  spin {s.Spin:0.0}  energy {s.Energy:0.00}");
        }
    }
}
