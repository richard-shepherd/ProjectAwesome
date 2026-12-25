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
        private RoomEffects _room;
        private Performance _performance;
        private Webcam _webcam;
        private MusicState _state;
        private bool _help = true;
        private float _frameTime = 1 / 60f;
        private string _failure;
        private bool _heldPetals;
        private Settings _settings;
        private Room _shape;
        private string[] _songs;
        private SongMenu _menu;
        private SongMenuView _menuView;
        /// <summary>The song that has been chosen, while the one before it fades out.</summary>
        private string _chosen;
        private float _curtain;
        private const float FadeOutSeconds = 0.8f, FadeInSeconds = 1.4f;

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
                var settings = _settings = Settings.Load();
                var room = _shape = new Room(settings.roomWidth, settings.roomDepth, settings.roomHeight, settings.eyeHeight);
                _view = gameObject.AddComponent<RoomView>();
                _view.Build(room, settings.pixelsPerMetre);
                _lasers = new LaserEffect(room);
                _music = gameObject.AddComponent<MusicPlayer>();
                var track = settings.LoadTrack();
                _music.Load(track, settings.musicFolder);
                _room = new RoomEffects(room, track);
                _webcam = gameObject.AddComponent<Webcam>();
                _webcam.Begin(settings);
                gameObject.AddComponent<TrackingPanel>().Webcam = _webcam;
                _avatar = new AvatarEffect(_webcam.Pose, _lasers.Petals, _lasers.Air);
                _songs = Settings.Tracks();
                _menu = new SongMenu(_webcam.Pose, _songs.Length);
                _menuView = new SongMenuView(room, _menu, System.Array.ConvertAll(_songs, Settings.LoadTrack), transform);
                _performance = new Performance(_webcam.Pose, _music, settings.track);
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
            _webcam.Held = _performance.Playing;
            _performance.Tick(dt);
            FadeBetweenSongs(dt);
            _state = _music.Tick(dt);
            if (_room.Plan.Free)
            {
                // The avatar stays as it was, except when the person changes it.
                _state.Petals = _state.PetalGoal = _heldPetals ? 1 : 0;
                _state.PetalAir = 0.1f;
                _state.BurstIn = _state.FireIn = null;
            }
            var body = _body.Read(dt);
            int picked = _menu.Update(body, _body.ByHand, dt);
            if (picked >= 0 && _songs[picked] != _settings.track) _chosen = _songs[picked];
            // While the hands choose a song, they do nothing else.
            if (_menu.Open) body.Left = body.Right = default;
            // The flowers bend in the wind of a sweep, but painting should not blow them about.
            _lasers.Tick(body, _state, _avatar.Change.Wish, _avatar.Formed, _room.Figure, 0.5f * _room.Plan.Paint.Level, dt);
            float kindled = _room.Kindled; // from the frame before, because the sparks fly off as it catches fire
            _room.Tick(body, _state, _lasers.Air, _avatar, dt);
            _avatar.Kindled = _room.Kindled;
            _avatar.Fire.Follow(_room.Plan.Fire.Goal > 0, kindled > 0.5f);
            _avatar.Tick(_state, _room.Plan.Dancers.Level, dt);
            var places = _avatar.Shape.Places;
            var palms = (places[(int)ProjectAwesome.Core.Joint.LeftHand] + places[(int)ProjectAwesome.Core.Joint.RightHand]) / 2;
            _menuView.Tick(System.Array.IndexOf(_songs, _settings.track), palms, _curtain, _state, dt);
        }

        private void OnDestroy()
        {
            _performance?.Save();
            _lasers?.Dispose();
            _avatar?.Dispose();
            _room?.Dispose();
            _menuView?.Dispose();
        }

        /// <summary>A song chosen from the menu comes in through darkness and silence.</summary>
        private void FadeBetweenSongs(float dt)
        {
            if (_chosen != null)
            {
                _curtain = Mathf.Min(1, _curtain + dt / FadeOutSeconds);
                if (_curtain >= 1) { ChangeTo(_chosen); _chosen = null; }
            }
            else if (_curtain > 0 && _music.Status == null) _curtain = Mathf.Max(0, _curtain - dt / FadeInSeconds);
            _music.Volume = 1 - _curtain;
        }

        private string Control()
        {
            if (!_body.ByHand) return "mouse";
            return _hands.Hands == 2 ? "both hands" : _hands.Hands == 1 ? "one hand" : "hands out of sight";
        }

        private string InTheRoom()
        {
            string list = "";
            void Add(Feature f, string name) { if (f.On) list += (list == "" ? "" : ", ") + name; }
            Add(_room.Plan.Paint, "painting");
            Add(_room.Plan.Fireworks, "fireworks");
            Add(_room.Plan.Beams, "beams");
            Add(_room.Plan.Stars, "stars");
            Add(_room.Plan.Flies, "fireflies");
            Add(_room.Plan.Dancers, "dancers");
            Add(_room.Plan.Lightning, "lightning");
            Add(_room.Plan.Cracks, "cracks");
            Add(_room.Plan.Flames, "flames");
            Add(_room.Plan.Embers, "embers");
            Add(_room.Plan.Wings, "wings");
            Add(_room.Plan.Sea, "the sea");
            Add(_room.Plan.Fish, "fish");
            Add(_room.Plan.Gulls, "gulls");
            Add(_room.Plan.Surf, "a wave to ride");
            Add(_room.Plan.Motes, "drifting sand");
            return $"{(list == "" ? "nothing more" : list)}    {_room.Flowers} flowers";
        }

        private void Keys()
        {
            FullScreen();
            if (Input.GetKeyDown(KeyCode.Tab)) _view.ToggleFlat();
            if (Input.GetKeyDown(KeyCode.Space)) _lasers.Hang();
            if (Input.GetKeyDown(KeyCode.Backspace)) { _lasers.Clear(); _room.Clear(); }
            if (Input.GetKeyDown(KeyCode.F)) _room.Plan.Paint.Toggle();
            if (Input.GetKeyDown(KeyCode.K)) _room.Plan.Fireworks.Toggle();
            if (Input.GetKeyDown(KeyCode.E)) _room.Erupt();
            if (Input.GetKeyDown(KeyCode.B)) _room.Plan.Beams.Toggle();
            if (Input.GetKeyDown(KeyCode.V)) _room.Plan.Stars.Toggle();
            if (Input.GetKeyDown(KeyCode.D)) _room.Plan.Dancers.Toggle();
            if (Input.GetKeyDown(KeyCode.L)) _room.Plan.Flies.Toggle();
            if (Input.GetKeyDown(KeyCode.J)) _room.Plan.Lightning.Toggle();
            if (Input.GetKeyDown(KeyCode.T)) _room.Plan.Cracks.Toggle();
            if (Input.GetKeyDown(KeyCode.Q)) _room.Shatter();
            if (Input.GetKeyDown(KeyCode.I)) _room.Plan.Flames.Toggle();
            if (Input.GetKeyDown(KeyCode.O)) _room.Plan.Embers.Toggle();
            if (Input.GetKeyDown(KeyCode.W)) _room.Plan.Wings.Toggle();
            if (Input.GetKeyDown(KeyCode.N)) NextSong();
            if (Input.GetKeyDown(KeyCode.Return)) _menu.Toggle();
            if (Input.GetKeyDown(KeyCode.Alpha1)) _room.Plan.Sea.Toggle();
            if (Input.GetKeyDown(KeyCode.Alpha2)) { NeedSea(); Dive(); }
            if (Input.GetKeyDown(KeyCode.Alpha3)) { NeedSea(); _room.Plan.Surf.Toggle(); }
            if (Input.GetKeyDown(KeyCode.Alpha4)) _room.Plan.Fish.Toggle();
            if (Input.GetKeyDown(KeyCode.Alpha5)) _room.Plan.Gulls.Toggle();
            if (Input.GetKeyDown(KeyCode.Alpha6)) _room.Plan.Motes.Toggle();
            if (Input.GetKeyDown(KeyCode.Alpha7)) _avatar.Matter.Next();
            if (Input.GetKeyDown(KeyCode.Alpha8)) { NeedSea(); _room.Wave(_avatar); }
            if (Input.GetKeyDown(KeyCode.A)) _avatar.Wanted = !_avatar.Wanted;
            if (Input.GetKeyDown(KeyCode.S)) _avatar.Change.Swap();
            if (Input.GetKeyDown(KeyCode.X)) _avatar.Fire.Toggle();
            if (Input.GetKeyDown(KeyCode.M)) SwitchMode();
            if (Input.GetKeyDown(KeyCode.R)) _performance.Record();
            if (Input.GetKeyDown(KeyCode.Y) && _performance.Play()) { _lasers.Clear(); _room.Clear(); }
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

        private void NeedSea() { if (!_room.Plan.Sea.On) _room.Plan.Sea.Toggle(); }

        /// <summary>Under the water, or back up until it is chest high.</summary>
        private void Dive() => _room.Plan.Tide.Choose(_room.Plan.Tide.Goal > Tide.MiddleTide ? 0.4f : 1);

        private void NextSong()
        {
            string next = _settings.NextTrack();
            if (next != _settings.track) ChangeTo(next);
        }

        private void ChangeTo(string song)
        {
            try
            {
                _settings.track = song;
                var track = _settings.LoadTrack();
                var room = new RoomEffects(_shape, track);
                room.Plan.Free = _room.Plan.Free;
                _performance.Save();
                _music.Load(track, _settings.musicFolder);
                _room.Dispose();
                _room = room;
                _lasers.Clear();
                _performance = new Performance(_webcam.Pose, _music, _settings.track);
            }
            catch (System.Exception e)
            {
                _failure = $"{_settings.track}: {e.Message}";
                Debug.LogException(e);
            }
        }

        /// <summary>Between the music leading, and the person choosing everything.</summary>
        private void SwitchMode()
        {
            _heldPetals = _avatar.Change.Petals;
            _room.Plan.Free = !_room.Plan.Free;
        }

        /// <summary>Only in the built app. In the editor, Unity decides.</summary>
        private static void FullScreen()
        {
            if (Application.isEditor) return;
            bool leave = Input.GetKeyDown(KeyCode.Escape);
            if (leave && !Screen.fullScreen) { Application.Quit(); return; }
            if (!leave && !Input.GetKeyDown(KeyCode.F11)) return;
            if (Screen.fullScreen) Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if (_failure != null) { GUI.Label(new Rect(16, 16, 900, 80), "Could not start: " + _failure); return; }
            if (_music.Status != null) GUI.Label(new Rect(16, 16, 900, 40), _music.Status);
            if (_performance.Status != null) GUI.Label(new Rect(16, 16, 900, 40), _performance.Status);
            if (!_help) return;
            GUI.color = new Color(1, 1, 1, 0.6f);
            var s = _lasers.Live;
            GUI.Label(new Rect(16, 40, 640, 800),
                "Hands: the figure follows, and quick movement opens it up\n" +
                "Hands apart or together: size\n" +
                "Turn them like a steering wheel: spin, and more or fewer loops\n" +
                "Once the figure has turned to petals: each hand, or the mouse, is wind\n" +
                "Painting: sweep low to plant flowers, and sweep up to make them climb\n" +
                "Fireworks: throw a hand up quickly\n" +
                "Lightning: hold it between your hands, and sweep one down quickly to strike\n" +
                "The sea: raise your hands to lift the water, sweep to send waves round the room, and lean to steer the board\n" +
                "Cracks: sweep over the walls    Flames: raise your hands, or sweep to the side\n\n" +
                "Mouse: the figure follows    Wheel: size\n" +
                "Hold left: sideways for spin, up or down for loops\n" +
                "Space: leave a copy hanging    Backspace: clear them, and the flowers\n" +
                "Hold right: look around    Home: face front\n" +
                "Tab: room or flat view    G: wall guides\n" +
                "Left / Right: skip 10 s    P: pause\n" +
                "[ and ]: visuals later or earlier\n" +
                "A: avatar on or off\n" +
                "X, or cross your arms and hold them: set it on fire, or put it out\n" +
                "S: switch it between light and petals, until the music next does\n" +
                "F: painting    K: fireworks    B: beams    V: stars    L: fireflies    D: dancers\n" +
                "    (on or off, until the music next changes them)\n" +
                "E: turn the flowers into fireworks\n" +
                "J: lightning    T: cracks    I: flames    O: embers    W: wings    Q: shatter the walls\n" +
                "1: the sea    2: dive or surface    3: a wave to ride    4: fish    5: gulls    6: drifting sand    8: a great wave\n" +
                "7: the avatar in light, sand or water\n" +
                "N: next song\n" +
                "To choose one: palms together in front of your chest until the ring closes, or Enter. Then point at it, and wait\n" +
                "M: let the music lead, or be free to do everything at any time\n" +
                "R: record your movements    Y: play the latest back, in time with the song\n" +
                "C: webcam picture, stick figure only, or neither\n" +
                (Application.isEditor ? "" : "F11: full screen or a window    Esc: leave full screen, then quit\n") +
                "H: hide this\n\n" +
                $"{_music.Title}: {_state.Section?.name}  {(int)_state.Time / 60}:{(int)_state.Time % 60:00}{(_music.Paused ? "  (paused)" : "")}\n" +
                $"Visual offset {_music.VisualOffset * 1000:0} ms    {1 / _frameTime:0} frames per second\n" +
                $"Control: {Control()}\n" +
                $"Avatar: {(_avatar.Change.Petals ? "petals" : _avatar.Matter.Name ?? "light")}, {(_avatar.Change.ByHand || _avatar.Matter.ByHand ? "chosen by you" : "chosen by the music")}\n" +
                $"In the room: {InTheRoom()}\n" +
                (_room.Plan.Free ? "Free: hands low to paint, up to shape the lasers, thrown up for fireworks\n" : "The music leads\n") +
                $"Loops {s.Loops:0.0}  size {s.Size:0.00} m  spin {s.Spin:0.0}  energy {s.Energy:0.00}");
        }
    }
}
