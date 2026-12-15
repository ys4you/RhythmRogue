using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RhythmRogue.Core;
using RhythmRogue.Core.Audio;
using RhythmRogue.Data;
using RhythmRogue.Util;
using RhythmRogue.Util.Random;
using RhythmRogue.UI.Navigation;

namespace RhythmRogue.UI
{
    /// <summary>
    /// The shop as a scene: the area's painted shop with the goods standing on the table, a price tag
    /// hanging under each, an info panel under the selected item and a LEAVE sign as the last stop.
    /// Built from a <see cref="ShopTheme"/> on the 384x216 art grid. The UI stays clear of the CRT bezel.
    /// The theme's animated layers (flickering flames) play by the same rules as battle background layers.
    /// Stock, prices and buying stay in <see cref="ShopScreen"/>; this view shows them and reports input.
    /// </summary>
    public class ShopStallView : MonoBehaviour
    {
        private const int PanelWidth = 153;
        private const int Lift = 4;
        private const int EdgeGap = 3; // art pixels between the bezel and the Beats counter
        private const int FlickerSeed = 0x53484F;

        private static readonly string[] CursorRows = { "occccccco", ".occccco.", "..occco..", "...oco..." };
        private static readonly string[] NoteRows = { "..##.", "..#.#", "..#..", "..#..", ".##..", "###..", ".#..." };

        // The 8 Sanctum colours the relic icons are drawn in, darkest first (matches ShopTheme.relicIconColors).
        private static readonly Color32[] SanctumColors =
        {
            new(0x15, 0x0c, 0x21, 0xff), new(0x33, 0x22, 0x32, 0xff), new(0x5a, 0x2d, 0x2a, 0xff), new(0x70, 0x3c, 0x67, 0xff),
            new(0xb1, 0x5b, 0x35, 0xff), new(0xea, 0xa4, 0x4a, 0xff), new(0xf0, 0xce, 0x6e, 0xff), new(0xfc, 0xf8, 0xf4, 0xff)
        };
        private static readonly Dictionary<(Sprite, ShopTheme), (Sprite, RectInt)> PaintedIcons = new();

        private class Good
        {
            public int X;
            public RectInt Bounds; // visible pixels of the icon, from its top left
            public RectTransform Icon;
            public Image IconImage;
            public RectTransform Shadow, String, Tag;
        }

        private ShopTheme _theme;
        private IReadOnlyList<ShopScreen.ShopItem> _items;
        private RunState _runState;
        private Func<int, ShopScreen.BuyResult> _tryBuy;
        private Action _leave;
        private float _bpm;
        private float _startTime;

        private RectTransform _stage, _cursor, _panel, _coin;
        private Image _merchant;
        private int _safe; // art pixels the CRT bezel covers along each screen edge
        private readonly List<Good> _goods = new();
        private int _focus = -1;
        private int _bob;

        private BattleBackgroundTheme.Layer[] _animLayers = new BattleBackgroundTheme.Layer[0];
        private Image[] _animImages = new Image[0];
        private int[] _flickerFrames = new int[0];
        private float[] _flickerTimers = new float[0];
        // Cosmetic only: its own stream, so it never shifts the run seed's streams.
        private readonly ISeededRandom _flickerRandom = new SeededRandom(FlickerSeed);

        private int LeaveIndex => _goods.Count;
        private string CurrencyName => _runState.Economy != null ? _runState.Economy.CurrencyName : "Beats";

        /// <summary>
        /// Build the scene under <paramref name="canvas"/> (a 1920x1080 reference canvas).
        /// </summary>
        /// <param name="bpm">Tempo the selected item bobs to.</param>
        /// <param name="tryBuy">Buys the item at an index and says how it went.</param>
        /// <param name="leave">Leaves the shop.</param>
        internal void Build(RectTransform canvas, ShopTheme theme, IReadOnlyList<ShopScreen.ShopItem> items, RunState runState,
            float bpm, Func<int, ShopScreen.BuyResult> tryBuy, Action leave)
        {
            _theme = theme;
            _items = items;
            _runState = runState;
            _bpm = bpm;
            _startTime = Time.unscaledTime;
            CRTOverlay crt = CRTOverlay.Instance;
            _safe = crt != null ? Mathf.CeilToInt(crt.BezelInset / PixelUI.Scale) : 0;
            _tryBuy = tryBuy;
            _leave = leave;

            _stage = (RectTransform)new GameObject("ShopStage", typeof(RectTransform)).transform;
            _stage.SetParent(canvas, false);
            _stage.anchorMin = _stage.anchorMax = _stage.pivot = new Vector2(0.5f, 0.5f);
            _stage.sizeDelta = new Vector2(ShopTheme.ArtWidth * PixelUI.Scale, ShopTheme.ArtHeight * PixelUI.Scale);

            BuildScene();

            var buttons = new List<Selectable>();
            int count = Mathf.Min(items.Count, theme.goodsX.Length);
            if (items.Count > count)
                GameLog.Warn($"[ShopStallView] {items.Count} items but only {count} spots in '{theme.name}'; showing {count}.");
            for (int i = 0; i < count; i++) buttons.Add(BuildGood(i));
            buttons.Add(BuildLeaveSign());

            _cursor = PixelUI.Glyph(_stage, "Cursor", 0, 0, CursorRows, "oc", theme.ink, theme.paper).rectTransform;

            UINavigationHelper.WireHorizontal(buttons.ToArray());
            gameObject.AddComponent<UIFocusSetter>().SetDefault(buttons[0].gameObject);
            gameObject.AddComponent<UICancelHandler>().SetBaseAction(leave);

            _runState.OnCurrencyChanged += OnCurrencyChanged;
            ShowCoin();
            Focus(0, false);
        }

        private void OnDestroy()
        {
            if (_runState != null) _runState.OnCurrencyChanged -= OnCurrencyChanged;
        }

        private void Update()
        {
            // Counted from when the shop opened, which is when the shop music starts, so the bob lands on its beats.
            float beats = _bpm > 0f ? (Time.unscaledTime - _startTime) * _bpm / 60f : 0f;
            AnimateLayers(beats);
            AnimateMerchant(beats);

            if (_bpm <= 0f || _goods.Count == 0) return;
            int bob = beats % 1f >= 0.5f ? 1 : 0;
            if (bob == _bob) return;
            _bob = bob;
            if (_focus < _goods.Count) PlaceIcon(_focus);
            PlaceCursor();
        }

        // ============================================================
        // Building
        // ============================================================

        private void BuildScene()
        {
            PixelUI.Picture(_stage, "Back", _theme.back, 0, 0, ShopTheme.ArtWidth, ShopTheme.ArtHeight);
            BuildAnimatedLayers();
            if (_theme.merchant != null)
            {
                UnityEngine.Rect r = _theme.merchant.rect;
                _merchant = PixelUI.Picture(_stage, "Merchant", _theme.merchant, _theme.merchantPosition.x, _theme.merchantPosition.y, r.width, r.height);
            }
            if (_theme.front != null)
                PixelUI.Picture(_stage, "Front", _theme.front, 0, 0, ShopTheme.ArtWidth, ShopTheme.ArtHeight);
        }

        private void BuildAnimatedLayers()
        {
            _animLayers = _theme.animatedLayers ?? new BattleBackgroundTheme.Layer[0];
            _animImages = new Image[_animLayers.Length];
            _flickerFrames = new int[_animLayers.Length];
            _flickerTimers = new float[_animLayers.Length];
            for (int i = 0; i < _animLayers.Length; i++)
            {
                BattleBackgroundTheme.Layer layer = _animLayers[i];
                if (layer == null || layer.frames == null || layer.frames.Length == 0 || layer.frames[0] == null) continue;
                UnityEngine.Rect r = layer.frames[0].rect;
                _animImages[i] = PixelUI.Picture(_stage, layer.name, layer.frames[0], layer.topLeft.x, layer.topLeft.y, r.width, r.height);
                _flickerFrames[i] = layer.frames.Length / 2;
            }
        }

        private Selectable BuildGood(int index)
        {
            (Sprite icon, RectInt bounds) = PaintIcon(_items[index].Relic.ResolvedIcon);
            UnityEngine.Rect size = icon != null ? icon.rect : new UnityEngine.Rect(0, 0, 32, 32);

            var good = new Good { X = _theme.goodsX[index], Bounds = bounds };
            good.Shadow = PixelUI.Rect(_stage, $"Shadow_{index}", 0, _theme.tableY, 1, 1, _theme.ink).rectTransform;
            good.String = PixelUI.Rect(_stage, $"String_{index}", good.X, _theme.tableY + 1, 1, 1, _theme.ink).rectTransform;
            good.IconImage = PixelUI.Picture(_stage, $"Good_{index}", icon, 0, 0, size.width, size.height);
            good.IconImage.raycastTarget = true;
            good.Icon = good.IconImage.rectTransform;
            _goods.Add(good);

            return MakeButton(good.IconImage, index);
        }

        private Selectable BuildLeaveSign()
        {
            const string label = "LEAVE";
            int w = Mathf.CeilToInt(PixelUI.Measure(label, false)) + 8;
            int cx = _theme.leaveSign.x, top = _theme.leaveSign.y, left = cx - w / 2;

            PixelUI.Rect(_stage, "LeaveStick", cx - 1, top + 12, 2, _theme.tableY - top - 11, _theme.ink);
            Image board = PixelUI.Box(_stage, "LeaveSign", left, top, w, 13, _theme.wood, _theme.ink);
            board.raycastTarget = true;
            PixelUI.Rect(board.rectTransform, "Highlight", 1, 1, w - 2, 1, _theme.woodLight);
            PixelUI.Label(board.rectTransform, "Label", label, 4, 2, false, _theme.paper);

            return MakeButton(board, LeaveIndex);
        }

        private Button MakeButton(Image target, int index)
        {
            var button = target.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = target;
            button.onClick.AddListener(() => OnSubmit(index));

            // Keyboard selection and mouse hover both move the focus here.
            var trigger = target.gameObject.AddComponent<EventTrigger>();
            foreach (EventTriggerType type in new[] { EventTriggerType.Select, EventTriggerType.PointerEnter })
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(_ => Focus(index, true));
                trigger.triggers.Add(entry);
            }
            return button;
        }

        // ============================================================
        // State
        // ============================================================

        private void Focus(int index, bool withSound)
        {
            if (index == _focus) return;
            _focus = index;
            if (withSound && AudioManager.Instance != null) AudioManager.Instance.PlayIfRegistered(SfxId.UiHover);
            RefreshGoods();
            PlaceCursor();
            ShowPanel();
        }

        private void OnSubmit(int index)
        {
            Focus(index, false);
            if (index == LeaveIndex) { _leave(); return; }

            _tryBuy(index);
            RefreshGoods();
            ShowPanel();
        }

        private void OnCurrencyChanged(int total, int delta)
        {
            ShowCoin();
            RefreshGoods();
            ShowPanel();
        }

        // ============================================================
        // Drawing
        // ============================================================

        private void RefreshGoods()
        {
            for (int i = 0; i < _goods.Count; i++)
            {
                Good g = _goods[i];
                ShopScreen.ShopItem item = _items[i];
                bool selected = i == _focus;

                PlaceIcon(i);
                g.IconImage.color = item.Purchased ? Color.clear : Color.white; // stays hoverable when sold

                int shadow = item.Purchased ? 0 : Mathf.Max(0, g.Bounds.width / 2 - (selected ? 3 : 0));
                PixelUI.Move(g.Shadow, g.X - shadow / 2, _theme.tableY);
                PixelUI.Resize(g.Shadow, shadow, 1);

                int tagTop = _theme.tagY + (selected ? 1 : 0);
                PixelUI.Resize(g.String, 1, tagTop - _theme.tableY - 1);

                if (g.Tag != null) Destroy(g.Tag.gameObject);
                string label = item.Purchased ? "SOLD" : item.Price.ToString();
                bool dim = item.Purchased || _runState.Currency < item.Price;
                int w = Mathf.CeilToInt(PixelUI.Measure(label, false)) + 6;
                g.Tag = PixelUI.Box(_stage, $"Tag_{i}", g.X - w / 2, tagTop, w, 11, dim ? _theme.woodLight : _theme.paper, _theme.ink).rectTransform;
                PixelUI.Label(g.Tag, "Label", label, 3, 2, false, _theme.ink);
            }
        }

        private void PlaceIcon(int i)
        {
            Good g = _goods[i];
            int lift = i == _focus ? Lift - _bob : 0;
            float w = g.Icon.sizeDelta.x / PixelUI.Scale;
            PixelUI.Move(g.Icon, g.X - Mathf.Floor(w / 2f), _theme.tableY - g.Bounds.yMax - lift);
        }

        private void PlaceCursor()
        {
            if (_cursor == null || _focus < 0) return;
            if (_focus == LeaveIndex)
            {
                PixelUI.Move(_cursor, _theme.leaveSign.x - 4, _theme.leaveSign.y - 7);
                return;
            }
            Good g = _goods[_focus];
            int iconTop = _theme.tableY - g.Bounds.yMax - (Lift - _bob);
            PixelUI.Move(_cursor, g.X - 4, iconTop + g.Bounds.yMin - 7);
        }

        private void ShowPanel()
        {
            if (_panel != null) Destroy(_panel.gameObject);

            string title = "Leave", rarity = "", desc = "Back to the map.", effect = "", need = "";
            Color rarityColor = _theme.paper;
            int x = _theme.leaveSign.x;
            if (_focus < _goods.Count)
            {
                ShopScreen.ShopItem item = _items[_focus];
                RelicData relic = item.Relic;
                title = relic.relicName;
                rarity = relic.rarity.ToString().ToUpperInvariant();
                rarityColor = _theme.RarityColor(relic.rarity);
                desc = item.Purchased ? "Sold out." : relic.description;
                effect = item.Purchased ? "" : relic.ShortEffectSummary;
                if (!item.Purchased && _runState.Currency < item.Price)
                    need = $"Need {item.Price - _runState.Currency} more {CurrencyName}";
                x = _goods[_focus].X;
            }

            List<string> lines = PixelUI.Wrap(desc, PanelWidth - 10, false);
            int rows = lines.Count + (effect.Length > 0 ? 1 : 0) + (need.Length > 0 ? 1 : 0);
            int h = 17 + 9 * rows;
            int minLeft = Mathf.Max(_theme.panelBounds.x, _safe);
            int maxRight = Mathf.Min(_theme.panelBounds.y, ShopTheme.ArtWidth - _safe);
            int left = Mathf.Clamp(x - PanelWidth / 2, minLeft, maxRight - PanelWidth);
            // A long description pushes the panel up rather than under the bezel.
            int top = Mathf.Min(_theme.panelY, ShopTheme.ArtHeight - _safe - 1 - h);

            _panel = PixelUI.Box(_stage, "InfoPanel", left, top, PanelWidth, h, _theme.ink, _theme.wood).rectTransform;
            PixelUI.Label(_panel, "Name", title, 5, 2, true, _theme.gold);
            if (rarity.Length > 0)
                PixelUI.Label(_panel, "Rarity", rarity, PanelWidth - 5 - PixelUI.Measure(rarity, false), 3, false, rarityColor);

            int y = 14;
            foreach (string line in lines) { PixelUI.Label(_panel, "Line", line, 5, y, false, _theme.paper); y += 9; }
            if (effect.Length > 0) { PixelUI.Label(_panel, "Effect", effect, 5, y, false, _theme.gold); y += 9; }
            if (need.Length > 0) PixelUI.Label(_panel, "Need", need, 5, y, false, _theme.woodLight);

            // When the panel is pushed up into the price tags, the tags hang in front of it.
            foreach (Good g in _goods)
                if (g.Tag != null) g.Tag.SetAsLastSibling();
        }

        private void ShowCoin()
        {
            if (_coin != null) Destroy(_coin.gameObject);
            string amount = _runState.Currency.ToString();
            int w = Mathf.CeilToInt(PixelUI.Measure(amount, false)) + 19;
            _coin = PixelUI.Box(_stage, "Beats", _safe + EdgeGap, _safe + EdgeGap, w, 13, _theme.ink, _theme.wood).rectTransform;
            PixelUI.Glyph(_coin, "Note", 4, 3, NoteRows, "#", _theme.gold);
            PixelUI.Label(_coin, "Amount", amount, 12, 2, false, _theme.paper);
        }

        // ============================================================
        // Animated layers (same rules as BattleBackground)
        // ============================================================

        /// <summary>Show the merchant's beat frame for the first half of every beat, when the theme has one.</summary>
        private void AnimateMerchant(float beats)
        {
            if (_merchant == null || _theme.merchantBeat == null) return;
            Sprite frame = _bpm > 0f && beats % 1f < 0.5f ? _theme.merchantBeat : _theme.merchant;
            if (_merchant.sprite != frame) _merchant.sprite = frame;
        }

        /// <summary>Show each animated layer's frame for this beat and time.</summary>
        private void AnimateLayers(float beats)
        {
            for (int i = 0; i < _animImages.Length; i++)
            {
                Image img = _animImages[i];
                BattleBackgroundTheme.Layer layer = _animLayers[i];
                if (img == null || layer.frames.Length < 2) continue;
                int index = layer.animation == BackgroundAnimation.Flicker ? FlickerIndex(i, beats) : FrameIndex(layer, beats, Time.unscaledTime);
                Sprite frame = layer.frames[index];
                if (frame != null && img.sprite != frame) img.sprite = frame;
            }
        }

        /// <summary>
        /// A flicker layer's frame: one step up or down at uneven times, like a flame growing and shrinking.
        /// With Flare On Beat the last frame is kept for right after each beat.
        /// </summary>
        private int FlickerIndex(int i, float beats)
        {
            BattleBackgroundTheme.Layer layer = _animLayers[i];
            int last = layer.frames.Length - 1;
            if (layer.flareOnBeat && IsFlashing(layer, beats)) return last;

            _flickerTimers[i] -= Time.unscaledDeltaTime;
            if (_flickerTimers[i] <= 0f)
            {
                _flickerTimers[i] = layer.frameSeconds * _flickerRandom.Range(0.5f, 1.5f);
                int top = layer.flareOnBeat ? last - 1 : last;
                int step = _flickerRandom.Chance(0.5f) ? -1 : 1;
                _flickerFrames[i] = Mathf.Clamp(_flickerFrames[i] + step, 0, top);
            }
            return _flickerFrames[i];
        }

        /// <summary>True right after a beat, for the layer's flash length.</summary>
        private static bool IsFlashing(BattleBackgroundTheme.Layer layer, float beats) =>
            beats > 0f && beats - Mathf.Floor(beats) < layer.flashLength;

        /// <summary>The frame a beat or time layer shows. Static and Scroll layers stay on their first frame.</summary>
        private static int FrameIndex(BattleBackgroundTheme.Layer layer, float beats, float seconds)
        {
            int count = layer.frames.Length;
            switch (layer.animation)
            {
                case BackgroundAnimation.BeatLoop:
                    return Mathf.FloorToInt(beats / Mathf.Max(1, layer.beatsPerFrame)) % count;
                case BackgroundAnimation.BeatFlash:
                    return IsFlashing(layer, beats) ? 1 : 0;
                case BackgroundAnimation.TimeLoop:
                    return Mathf.FloorToInt(seconds / Mathf.Max(0.01f, layer.frameSeconds)) % count;
                default:
                    return 0;
            }
        }

        // ============================================================
        // Relic icons in the area's colours
        // ============================================================

        /// <summary>
        /// The icon with its Sanctum colours swapped for the theme's, plus the box of its visible pixels.
        /// Needs Read/Write on the icon's texture; without it the icon shows unchanged and fills its box.
        /// </summary>
        private (Sprite, RectInt) PaintIcon(Sprite source)
        {
            if (source == null) return (null, new RectInt(0, 0, 32, 32));
            if (PaintedIcons.TryGetValue((source, _theme), out var cached)) return cached;

            UnityEngine.Rect r = source.textureRect;
            int w = (int)r.width, h = (int)r.height;
            if (!source.texture.isReadable)
            {
                GameLog.Warn($"[ShopStallView] Turn on Read/Write for '{source.name}' to show it in the area's colours.");
                return (source, new RectInt(0, 0, w, h));
            }

            Color[] src = source.texture.GetPixels((int)r.x, (int)r.y, w, h);
            Color[] swap = _theme.relicIconColors;
            bool recolor = swap != null && swap.Length == SanctumColors.Length;
            var pixels = new Color32[src.Length];
            int minX = w, minY = h, maxX = -1, maxY = -1;

            for (int i = 0; i < src.Length; i++)
            {
                Color32 c = src[i];
                pixels[i] = c;
                if (c.a == 0) continue;
                int x = i % w, y = h - 1 - i / w; // y from the top
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                if (!recolor) continue;
                int k = NearestSanctum(c);
                if (k < 0) continue;
                Color32 to = swap[k];
                pixels[i] = new Color32(to.r, to.g, to.b, c.a);
            }

            RectInt bounds = maxX < 0 ? new RectInt(0, 0, w, h) : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
            Sprite sprite = source;
            if (recolor)
            {
                var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = source.name + "_" + _theme.name };
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                sprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
            }

            PaintedIcons[(source, _theme)] = (sprite, bounds);
            return (sprite, bounds);
        }

        // The Sanctum colour closest to c, or -1 if none is close (a colour that isn't from the palette).
        private static int NearestSanctum(Color32 c)
        {
            int best = -1, bestDist = 24;
            for (int k = 0; k < SanctumColors.Length; k++)
            {
                Color32 s = SanctumColors[k];
                int d = Mathf.Abs(c.r - s.r) + Mathf.Abs(c.g - s.g) + Mathf.Abs(c.b - s.b);
                if (d < bestDist) { best = k; bestDist = d; }
            }
            return best;
        }
    }
}
