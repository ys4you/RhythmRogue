using UnityEngine;
using UnityEngine.UI;
using RhythmRogue.UI;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// The boss meter bar and a status line just under the enemy HP bar (e.g. Approval and the
    /// active decree). Own overlay canvas, built on first use like BattleAnnouncer. It only shows
    /// what it is given: the meter value and the rules live elsewhere.
    /// </summary>
    public class BossHud : MonoBehaviour
    {
        // Same reference layout as BattleUI, so these sit right under its enemy HP bar.
        private const float BarWidth = 480f;
        private const float BarHeight = 16f;
        private const float BarY = -166f;
        private const float StatusY = -198f;
        private const float Pad = 2f;

        // How fast the drawn bar follows the value, in meter per second. Slow on purpose: the
        // player glances at it, so it should never jump.
        private const float FillSpeed = 0.5f;

        private const float PopSeconds = 0.9f;
        private const float PopRise = 36f;

        private RectTransform _root;
        private GameObject _meterGroup;
        private RectTransform _fillRT;
        private Image _fill;
        private Text _label;
        private Text _status;
        private Text _pop;
        private RectTransform _popRT;

        private float _target;
        private float _display;
        private float _statusPulse;
        private float _popTime = -1f;

        public static BossHud Create() => new GameObject("BossHud").AddComponent<BossHud>();

        /// <summary>Show the meter with its label, colour and marks (0 to 1) at a starting value.</summary>
        public void ShowMeter(string label, Color fill, float[] marks, float value)
        {
            Build();
            _meterGroup.SetActive(true);
            _label.text = string.IsNullOrEmpty(label) ? "" : label.ToUpperInvariant();
            _fill.color = fill;
            if (marks != null)
                for (int i = 0; i < marks.Length; i++) AddMark(Mathf.Clamp01(marks[i]));

            _target = _display = Mathf.Clamp01(value);
            ApplyFill();
        }

        /// <summary>Move the meter toward a new value. The bar eases there.</summary>
        public void SetMeter(float value) => _target = Mathf.Clamp01(value);

        /// <summary>Set the status line. Empty hides it; new text pops briefly so it catches the eye.</summary>
        public void SetStatus(string text)
        {
            Build();
            _status.text = text ?? "";
            if (!string.IsNullOrEmpty(text)) _statusPulse = 1f;
        }

        /// <summary>A short text that floats up beside the status line and fades.</summary>
        public void Pop(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            Build();
            _pop.text = text.ToUpperInvariant();
            _popTime = 0f;
            ApplyPop();
        }

        private void Update()
        {
            if (_root == null) return;

            if (_display != _target)
            {
                _display = Mathf.MoveTowards(_display, _target, FillSpeed * Time.deltaTime);
                ApplyFill();
            }

            if (_statusPulse > 0f)
            {
                _statusPulse = Mathf.Max(0f, _statusPulse - Time.deltaTime * 3f);
                _status.rectTransform.localScale = Vector3.one * (1f + 0.25f * _statusPulse);
            }

            if (_popTime >= 0f)
            {
                _popTime += Time.deltaTime;
                ApplyPop();
            }
        }

        private void ApplyFill()
        {
            float width = (BarWidth - Pad * 2f) * _display;
            _fillRT.sizeDelta = new Vector2(width, _fillRT.sizeDelta.y);
        }

        private void ApplyPop()
        {
            if (_popTime >= PopSeconds)
            {
                _popTime = -1f;
                _pop.text = "";
                return;
            }

            float t = _popTime / PopSeconds;
            _popRT.anchoredPosition = new Vector2(BarWidth * 0.5f + 20f, StatusY + PopRise * t);
            Color c = _pop.color;
            c.a = 1f - t * t;
            _pop.color = c;
        }

        private void Build()
        {
            if (_root != null) return;

            var canvasGO = new GameObject("BossHudCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the battle HUD (100), below the relic bar (120) and the announcer (125).
            canvas.sortingOrder = 110;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            _root = canvasGO.GetComponent<RectTransform>();

            _meterGroup = new GameObject("Meter", typeof(RectTransform));
            _meterGroup.transform.SetParent(_root, false);
            var group = (RectTransform)_meterGroup.transform;
            Stretch(group);

            Image bg = Panel(group, "MeterBG", new Vector2(0, BarY), new Vector2(BarWidth, BarHeight),
                new Color(UIHelpers.BgSurface.r, UIHelpers.BgSurface.g, UIHelpers.BgSurface.b, 0.85f));

            var fillGO = new GameObject("MeterFill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(bg.rectTransform, false);
            _fillRT = fillGO.GetComponent<RectTransform>();
            _fillRT.anchorMin = _fillRT.anchorMax = new Vector2(0f, 0.5f);
            _fillRT.pivot = new Vector2(0f, 0.5f);
            _fillRT.anchoredPosition = new Vector2(Pad, 0f);
            _fillRT.sizeDelta = new Vector2(0f, BarHeight - Pad * 2f);
            _fill = fillGO.GetComponent<Image>();
            _fill.raycastTarget = false;

            _label = Label(group, "MeterLabel", new Vector2(-BarWidth * 0.5f - 12f, BarY), new Vector2(300, 30),
                22, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), UIHelpers.OffWhite);
            _meterGroup.SetActive(false);

            _status = Label(_root, "Status", new Vector2(0f, StatusY), new Vector2(1000, 36),
                26, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), UIHelpers.WarmGold);

            _pop = Label(_root, "Pop", new Vector2(BarWidth * 0.5f + 20f, StatusY), new Vector2(400, 36),
                24, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), UIHelpers.AmberOrange);
            _popRT = _pop.rectTransform;
            _pop.text = "";
        }

        /// <summary>A thin dark tick across the bar at a 0 to 1 position.</summary>
        private void AddMark(float at)
        {
            var bg = (RectTransform)_fillRT.parent;
            var go = new GameObject("Mark", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(bg, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(Pad + (BarWidth - Pad * 2f) * at, 0f);
            rt.sizeDelta = new Vector2(3f, BarHeight + 8f);
            var img = go.GetComponent<Image>();
            img.color = UIHelpers.BgDeep;
            img.raycastTarget = false;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Image Panel(RectTransform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Text Label(RectTransform parent, string name, Vector2 pos, Vector2 size, int fontSize,
            TextAnchor align, Vector2 pivot, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = UIHelpers.GetDefaultFont(fontSize);
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(UIHelpers.BgDeep.r, UIHelpers.BgDeep.g, UIHelpers.BgDeep.b, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        private void OnDestroy()
        {
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
