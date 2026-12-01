using System.Collections.Generic;
using UnityEngine;

namespace RhythmRogue.Map
{
    /// <summary>
    /// One path between two nodes, drawn as pixel dots along the track into its own small
    /// texture. Visited paths are solid, reachable paths are dashes that march toward the next
    /// node on the beat, and locked paths are faint dots. Every dot gets a one-pixel dark shadow
    /// below it so it reads on any floor. The dots stop short of the nodes so they never run
    /// under a pad or the altar.
    /// </summary>
    public class SpiralPathView : MonoBehaviour
    {
        public enum State { Locked, Reachable, Visited }

        private const int PathOrder = 20;
        private const int DashSteps = 4;
        private const float NodeGap = 11f;
        private const float EntranceGap = 4f;

        /// <summary>The node the path starts at, or null for the path from the entrance.</summary>
        public MapNode From { get; private set; }

        /// <summary>The node the path leads to.</summary>
        public MapNode To { get; private set; }

        /// <summary>Every pixel from the start node to the end node. The player hops along these.</summary>
        public IReadOnlyList<Vector2Int> Pixels => _pixels;

        private readonly List<Vector2Int> _dots = new();
        private List<Vector2Int> _pixels;
        private MapPixelArt.Palette _palette;
        private Texture2D _texture;
        private Sprite _sprite;
        private Color32[] _buffer;
        private int _minX, _maxY, _width;
        private State _state;
        private int _drawnMarch = int.MinValue;

        /// <summary>Build the texture for a path. <paramref name="pixels"/> runs from the start pixel to the end pixel.</summary>
        public void Init(MapNode from, MapNode to, List<Vector2Int> pixels, MapPixelArt.Palette palette)
        {
            From = from;
            To = to;
            _pixels = pixels;
            _palette = palette;
            name = from == null ? $"Path_Entrance_{to.Id}" : $"Path_{from.Id}_{to.Id}";

            Vector2Int start = pixels[0];
            Vector2Int end = pixels[pixels.Count - 1];
            bool toBoss = to.Type == NodeType.Boss;
            foreach (var p in pixels)
            {
                if (Near(p, start, from == null ? EntranceGap : NodeGap)) continue;
                if (toBoss ? InAltar(p) : Near(p, end, NodeGap)) continue;
                _dots.Add(p);
            }
            if (_dots.Count == 0) return;

            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (var p in _dots)
            {
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
            }
            maxY += 1; // room for the shadow row

            _minX = minX;
            _maxY = maxY;
            _width = maxX - minX + 1;
            int height = maxY - minY + 1;

            _texture = new Texture2D(_width, height, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
            };
            _buffer = new Color32[_width * height];
            _sprite = Sprite.Create(_texture, new Rect(0, 0, _width, height), Vector2.zero, SpiralLayout.PixelsPerUnit, 0, SpriteMeshType.FullRect);

            var sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = _sprite;
            sr.sortingOrder = PathOrder;
            transform.localPosition = SpiralLayout.PixelToWorld(new Vector2Int(minX, maxY));
        }

        /// <summary>Show a state and redraw.</summary>
        public void SetState(State state)
        {
            _state = state;
            Redraw(CurrentMarch());
        }

        private void Update()
        {
            if (_state != State.Reachable || _texture == null) return;
            int march = CurrentMarch();
            if (march != _drawnMarch) Redraw(march);
        }

        private static int CurrentMarch() => (int)(MapBeat.Beats * DashSteps % 100000.0);

        private void Redraw(int march)
        {
            if (_texture == null) return;
            _drawnMarch = march;
            System.Array.Clear(_buffer, 0, _buffer.Length);

            Color32 color = _state switch
            {
                State.Visited => _palette.RustOrange,
                State.Reachable => _palette.AmberOrange,
                _ => _palette.BgLight,
            };

            // Shadows first, so a dot never ends up under its neighbour's shadow.
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < _dots.Count; i++)
                {
                    if (!IsDot(i, march)) continue;
                    Vector2Int p = _dots[i];
                    if (pass == 0) Set(p.x, p.y + 1, _palette.BgDeep);
                    else Set(p.x, p.y, color);
                }
            }

            _texture.SetPixels32(_buffer);
            _texture.Apply(false);
        }

        private bool IsDot(int index, int march) => _state switch
        {
            State.Visited => true,
            State.Reachable => ((index - march) % DashSteps + DashSteps) % DashSteps < 2,
            _ => index % DashSteps == 0,
        };

        private void Set(int x, int y, Color32 color)
        {
            int tx = x - _minX, ty = _maxY - y;
            int i = ty * _width + tx;
            if (tx >= 0 && tx < _width && i >= 0 && i < _buffer.Length) _buffer[i] = color;
        }

        private static bool Near(Vector2Int p, Vector2Int q, float radius) =>
            Mathf.Sqrt((p.x - q.x) * (p.x - q.x) + 4f * (p.y - q.y) * (p.y - q.y)) < radius;

        private static bool InAltar(Vector2Int p)
        {
            float dx = (p.x - SpiralLayout.BossPixel.x) / 26f, dy = (p.y - SpiralLayout.BossPixel.y) / 11f;
            return dx * dx + dy * dy < 1f;
        }

        private void OnDestroy()
        {
            if (_sprite != null) Destroy(_sprite);
            if (_texture != null) Destroy(_texture);
        }
    }
}
