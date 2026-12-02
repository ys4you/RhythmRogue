using UnityEngine;

namespace RhythmRogue.Map
{
    /// <summary>
    /// One node on the spiral map: a pad on the floor, the node icon, a candle that lights up once
    /// the node is cleared, the candle's light on the floor, and corner brackets for hover and
    /// selection. Sprites come from the MapTheme or MapPixelArt; this class only switches them
    /// for the node's state and adds the beat motion (reachable icons bob, candles flicker, the
    /// candle light pulses). The boss node has no pad or icon, since the altar is its picture.
    /// </summary>
    public class SpiralNodeView : MonoBehaviour
    {
        /// <summary>What the node shows. Current is the cleared node the player stands on.</summary>
        public enum State { Locked, Reachable, Visited, Current }

        private const float IgniteSeconds = 0.36f;
        private const int GlowOrder = 10;
        private const int PadOrder = 30;
        private const int DepthOrder = 100;
        private const int BracketOrder = 900;

        public MapNode Node { get; private set; }
        public Vector2Int Pixel { get; private set; }
        public State NodeState { get; private set; }
        public bool IsBoss => Node != null && Node.Type == NodeType.Boss;

        /// <summary>The pixel the camera and pointer aim at: the middle of the icon, or of the altar.</summary>
        public Vector2Int AimPixel => Pixel + new Vector2Int(0, IsBoss ? -12 : -6);

        /// <summary>How far from <see cref="AimPixel"/> the pointer still picks this node, in pixels.</summary>
        public float PickRadius => IsBoss ? 30f : 12f;

        private MapPixelArt _art;
        private MapTheme _theme;
        private SpriteRenderer _glow, _pad, _icon, _candle, _brackets;
        private float _igniteStart = -1f;

        /// <summary>Create the node's sprites. Call once, right after adding the component.</summary>
        public void Init(MapNode node, Vector2Int pixel, MapPixelArt art, MapTheme theme)
        {
            Node = node;
            Pixel = pixel;
            _art = art;
            _theme = theme;
            name = $"Node_{node.Id}_{node.Type}";
            transform.localPosition = SpiralLayout.PixelToWorld(pixel);

            int depth = DepthOrder + pixel.y;
            if (!IsBoss)
            {
                _glow = AddRenderer("Glow", GlowOrder, Vector2Int.zero);
                _pad = AddRenderer("Pad", PadOrder, Vector2Int.zero);
                _icon = AddRenderer("Icon", depth, Vector2Int.zero);
                _candle = AddRenderer("Candle", depth, new Vector2Int(9, 0));
            }

            _brackets = AddRenderer("Brackets", BracketOrder, Vector2Int.zero);
            _brackets.sprite = IsBoss ? art.Brackets(30, -40, 14) : art.Brackets(10, -17, 3);
            _brackets.enabled = false;
        }

        /// <summary>Show a state. With <paramref name="ignite"/>, the candle lights up with a short animation.</summary>
        public void SetState(State state, bool ignite)
        {
            NodeState = state;
            if (IsBoss) return;

            var iconState = state switch
            {
                State.Reachable => MapPixelArt.IconState.Reachable,
                State.Locked => MapPixelArt.IconState.Locked,
                _ => MapPixelArt.IconState.Visited,
            };
            _icon.sprite = IconSprite(iconState);
            _icon.enabled = state != State.Current;
            _pad.sprite = _art.Pad(state);

            bool lit = state == State.Visited || state == State.Current;
            _candle.enabled = lit;
            _glow.enabled = lit && !ignite;
            _igniteStart = lit && ignite ? Time.unscaledTime : -1f;
            UpdateMotion();
        }

        /// <summary>Show hover (gold brackets) or selection (white brackets).</summary>
        public void SetHighlight(bool hovered, bool selected)
        {
            _brackets.enabled = hovered || selected;
            _brackets.color = selected ? (Color)_art.Colors.OffWhite : (Color)_art.Colors.WarmGold;
        }

        private void Update() => UpdateMotion();

        private void UpdateMotion()
        {
            if (IsBoss || _icon == null) return;

            bool onBeat = MapBeat.OnBeat;
            float bob = NodeState == State.Reachable && onBeat ? 1f / SpiralLayout.PixelsPerUnit : 0f;
            _icon.transform.localPosition = new Vector3(0f, bob, 0f);

            if (!_candle.enabled) return;
            Sprite[] frames = _art.CandleFrames;

            if (_igniteStart >= 0f)
            {
                float t = (Time.unscaledTime - _igniteStart) / IgniteSeconds;
                if (t < 1f)
                {
                    _candle.sprite = frames[1 + Mathf.Min(2, (int)(t * 3f))];
                    _glow.enabled = t > 0.66f;
                    _glow.sprite = _art.Glow(false, Pixel.x & 1, Pixel.y & 1);
                    return;
                }
                _igniteStart = -1f;
                _glow.enabled = true;
            }

            long halfBeats = (long)(MapBeat.Beats * 2.0);
            _candle.sprite = frames[halfBeats % 2 == 0 ? 3 : 4];
            _glow.sprite = _art.Glow(onBeat, Pixel.x & 1, Pixel.y & 1);
        }

        private Sprite IconSprite(MapPixelArt.IconState state)
        {
            Sprite drawn = _theme != null ? _theme.GetIcon(Node.Type) : null;
            return drawn != null ? _art.Icon(drawn, state) : _art.Icon(Node.Type, state);
        }

        private SpriteRenderer AddRenderer(string childName, int order, Vector2Int offset)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(offset.x / (float)SpiralLayout.PixelsPerUnit, -offset.y / (float)SpiralLayout.PixelsPerUnit, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            return sr;
        }
    }
}
