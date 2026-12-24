using System;
using System.Collections.Generic;
using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>
    /// Shows the menu of songs on the walls: the room darkens, and each song is a disc with a small living picture and its
    /// title. Also the ring that closes between the palms as it opens, and the curtain while one song gives way to another.
    /// </summary>
    public sealed class SongMenuView : IDisposable
    {
        private struct Disc
        {
            public Vector3 Place; public float Size;
            public Vector3 Colour; public float Show;
            public float Kind, Filled, Chosen, Emblem;
        }

        private const float Away = 1.95f, Size = 0.30f, RingSize = 0.20f, HandSize = 0.10f, Veil = 0.78f, PalmsAway = 1.9f;
        private static readonly string[] Emblems = { "flower", "flame", "wave" };
        private static readonly Vector3[] Colours = { new Vector3(1, 0.45f, 0.65f), new Vector3(1, 0.42f, 0.10f), new Vector3(0.25f, 0.9f, 0.95f) };

        private readonly Room _room;
        private readonly SongMenu _menu;
        private readonly int[] _emblems;
        private readonly string[] _names;
        private readonly TextMesh[] _titles;
        private readonly Disc[] _discs;
        private readonly ListDrawing<Disc> _draw;
        private float _time, _ring;

        public SongMenuView(Room room, SongMenu menu, IReadOnlyList<Track> songs, Transform parent)
        {
            _room = room;
            _menu = menu;
            _emblems = new int[songs.Count];
            _names = new string[songs.Count];
            _titles = new TextMesh[songs.Count];
            _discs = new Disc[songs.Count + 4];
            _draw = new ListDrawing<Disc>("Menu", "_Discs", _discs.Length, 48, 30);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < songs.Count; i++)
            {
                _emblems[i] = Math.Max(0, Array.IndexOf(Emblems, songs[i].emblem));
                var title = new GameObject("Title of " + songs[i].title) { layer = RoomView.WorldLayer }.AddComponent<TextMesh>();
                title.transform.SetParent(parent, false);
                title.font = font;
                title.fontSize = 72;
                title.characterSize = 0.0135f;
                title.anchor = TextAnchor.UpperCenter;
                title.alignment = TextAlignment.Center;
                title.text = _names[i] = songs[i].title;
                var looks = title.GetComponent<MeshRenderer>();
                looks.material = new Material(font.material) { renderQueue = 3250 };
                var way = Way(menu.Place(i));
                title.transform.SetPositionAndRotation(room.Eye.ToUnity() + way * Away + Vector3.down * (Size * 1.12f), Quaternion.LookRotation(new Vector3(way.x, 0, way.z)));
                title.gameObject.SetActive(false);
                _titles[i] = title;
            }
        }

        public void Dispose() => _draw.Dispose();

        private static Vector3 Way(System.Numerics.Vector2 degrees) => Quaternion.Euler(-degrees.Y, degrees.X, 0) * Vector3.forward;

        /// <param name="playing">Which of the songs is playing.</param>
        /// <param name="palms">Between the avatar's hands, in metres on its plane.</param>
        /// <param name="curtain">How dark everything is while the song changes, 0 to 1.</param>
        public void Tick(int playing, System.Numerics.Vector2 palms, float curtain, in MusicState music, float dt)
        {
            _time += dt;
            float shown = Mathf.SmoothStep(0, 1, _menu.Shown);
            for (int i = 0; i < _titles.Length; i++) if (_titles[i].gameObject.activeSelf != shown > 0) _titles[i].gameObject.SetActive(shown > 0);
            // The ring flares outwards as the menu opens.
            _ring = _menu.Opening > 0 ? _menu.Opening : Mathf.Max(0, _ring - 3 * dt);
            if (shown <= 0 && _ring <= 0 && curtain <= 0) return;

            int count = 0;
            _discs[count++] = new Disc { Kind = 0, Show = Mathf.Max(Veil * shown, Mathf.SmoothStep(0, 1, curtain)) };
            var eye = _room.Eye.ToUnity();
            if (_ring > 0)
                _discs[count++] = new Disc
                {
                    Kind = 2, Place = eye + (new Vector3(palms.X, palms.Y, AvatarPetals.EyeDistance) - eye) * (PalmsAway / AvatarPetals.EyeDistance),
                    Size = RingSize * (_menu.Opening > 0 ? 1 : 1 + 2.5f * (1 - _ring)), Colour = new Vector3(1, 0.86f, 0.6f), Show = Mathf.Min(1, 3 * _ring), Filled = _menu.Opening > 0 ? _ring : 1
                };
            for (int i = 0; i < _titles.Length && shown > 0; i++)
            {
                bool pointed = i == _menu.Pointed;
                float full = _menu.Filled(i);
                _discs[count++] = new Disc
                {
                    Kind = 1, Place = eye + Way(_menu.Place(i)) * Away, Size = Size * (0.8f + 0.2f * shown + 0.10f * Mathf.SmoothStep(0, 1, full)), Colour = Colours[_emblems[i]],
                    Show = shown, Filled = full, Chosen = pointed ? 1 : i == playing ? 0.35f : 0, Emblem = _emblems[i]
                };
                float bright = pointed ? 1 : 0.62f;
                _titles[i].color = new Color(bright, bright, bright, shown);
                _titles[i].text = _names[i] + (i == playing ? "\n<size=40>playing now</size>" : "");
            }
            Hand(_menu.Left);
            Hand(_menu.Right);
            var block = _draw.Block;
            block.SetVector("_Half", new Vector4(_room.Width / 2, _room.Depth / 2, _room.Height));
            block.SetVector("_Eye", eye);
            block.SetFloat("_Time2", _time);
            block.SetFloat("_Pulse", music.Pulse);
            _draw.Draw(_discs, count);

            void Hand(System.Numerics.Vector3 way)
            {
                if (way == System.Numerics.Vector3.Zero || shown <= 0) return;
                _discs[count++] = new Disc { Kind = 3, Place = eye + way.ToUnity() * (0.97f * Away), Size = HandSize, Colour = new Vector3(1, 0.95f, 0.85f), Show = shown };
            }
        }
    }
}
