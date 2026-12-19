using UnityEngine;
using UnityEngine.UI;
using RhythmRogue.Data;
using RhythmRogue.UI;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// The grade side of the battle HUD, built into BattleUI's canvas: the live line at the bottom
    /// centre (accuracy, grade, clear tag), the stats overlay (judgment counts and max combo, toggled
    /// in Settings) and the grade part of the result panel (grade, stats, timing and the Beats count-up).
    /// A plain class owned by BattleUI, which forwards its LateUpdate as <see cref="Tick"/>.
    /// </summary>
    public class BattleGradeView
    {
        private const float CountUpSeconds = 0.8f;
        private const float GradeRevealSeconds = 0.35f;
        private const string Dot = "  ·  ";

        private readonly AccuracyTracker _tracker;
        private readonly ComboSystem _combo;

        private Text _line;
        private GameObject _overlay;
        private Text _overlayValues;

        private RectTransform _resultRoot;
        private Text _gradeText, _tagText, _accuracyText, _countsText, _timingText, _beatsText, _bonusText, _healText, _relicText, _promptText;
        private float _resultTime = -1f;
        private bool _resultShown;
        private int _beatsTarget;
        private string _currency = "Beats";

        public BattleGradeView(RectTransform canvas, RectTransform resultRoot, AccuracyTracker tracker, ComboSystem combo)
        {
            _tracker = tracker;
            _combo = combo;
            BuildLine(canvas);
            BuildOverlay(canvas);
            BuildResult(resultRoot);
            if (_tracker != null) _tracker.OnChanged += Refresh;
            if (_combo != null) _combo.OnComboChanged += OnComboChanged;
            Refresh();
        }

        /// <summary>Unsubscribe from the tracker and combo system.</summary>
        public void Dispose()
        {
            if (_tracker != null) _tracker.OnChanged -= Refresh;
            if (_combo != null) _combo.OnComboChanged -= OnComboChanged;
        }

        /// <summary>Per-frame update: overlay visibility from Settings, the result reveal and count-up, the prompt blink.</summary>
        public void Tick()
        {
            bool show = StatsOverlaySetting.Enabled && !_resultShown;
            if (_overlay.activeSelf != show) _overlay.SetActive(show);

            if (_resultTime < 0f) return;
            _resultTime += Time.unscaledDeltaTime;

            float reveal = Mathf.Clamp01(_resultTime / GradeRevealSeconds);
            _gradeText.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, reveal);
            _gradeText.color = WithAlpha(_gradeText.color, reveal);

            if (_beatsTarget > 0)
            {
                float t = Mathf.Clamp01((_resultTime - GradeRevealSeconds) / CountUpSeconds);
                _beatsText.text = $"+{Mathf.RoundToInt(_beatsTarget * t)} {_currency}";
            }

            if (_promptText.gameObject.activeSelf)
                _promptText.color = WithAlpha(_promptText.color, 0.55f + 0.45f * Mathf.Sin(_resultTime * 4f));
        }

        /// <summary>Fill in and start the grade part of the result panel.</summary>
        public void ShowResult(bool victory, BattleStats stats)
        {
            if (stats == null) return;
            _resultTime = 0f;
            _resultShown = true;
            _overlay.SetActive(false);
            _line.gameObject.SetActive(false);

            _gradeText.text = GradeCalculator.Label(stats.Grade);
            _gradeText.color = GradeColor(stats.Grade);
            _tagText.text = GradeCalculator.Label(stats.Tag);
            _tagText.color = TagColor(stats.Tag);
            _accuracyText.text = $"Accuracy {stats.Accuracy * 100f:0.0}%{Dot}Max combo {stats.MaxCombo}";
            _countsText.text = $"Perfect {stats.PerfectCount}{Dot}Good {stats.GoodCount}{Dot}Bad {stats.BadCount}{Dot}Miss {stats.MissCount}";
            _timingText.text = TimingLine(stats);

            _currency = EconomyConfig.LoadDefault().CurrencyName;
            _beatsTarget = victory ? stats.BeatsAward : 0;
            _beatsText.gameObject.SetActive(_beatsTarget > 0);
            _beatsText.text = $"+0 {_currency}";
            _bonusText.gameObject.SetActive(_beatsTarget > 0 && stats.BeatsGradeBonus > 0);
            _bonusText.text = $"Grade {GradeCalculator.Label(stats.Grade)} bonus +{stats.BeatsGradeBonus}";

            _healText.gameObject.SetActive(victory && stats.HealAward > 0);
            _healText.text = $"{GradeCalculator.Label(stats.Tag)} heal +{stats.HealAward} HP";

            // Boss wins move on to the next area or the summary, so the relic line only shows after other wins.
            _relicText.gameObject.SetActive(victory && !stats.WasBoss);
            _relicText.text = stats.EarnedRelic ? "A relic awaits" : $"Only a {GradeCalculator.Label(GradeConfig.LoadDefault().relicRewardTag)} earns a relic";
            _relicText.color = stats.EarnedRelic ? UIHelpers.WarmGold : UIHelpers.AmberOrange;

            _resultRoot.gameObject.SetActive(true);
        }

        /// <summary>Show the blinking "press any key" line under the result.</summary>
        public void ShowContinuePrompt() => _promptText.gameObject.SetActive(true);

        private void OnComboChanged(int combo, float multiplier) => RefreshOverlay();

        private void Refresh()
        {
            RefreshLine();
            RefreshOverlay();
        }

        private void RefreshLine()
        {
            if (_tracker == null) { _line.text = ""; return; }
            GradeResult r = _tracker.Result;
            if (!r.HasNotes) { _line.text = "-"; return; }

            string text = $"{r.Accuracy * 100f:0.0}%{Dot}<color=#{Hex(GradeColor(r.Grade))}>{GradeCalculator.Label(r.Grade)}</color>";
            string tag = GradeCalculator.Label(r.Tag);
            if (tag.Length > 0) text += $"{Dot}<color=#{Hex(TagColor(r.Tag))}>{tag}</color>";
            _line.text = text;
        }

        private void RefreshOverlay()
        {
            if (_tracker == null) return;
            int maxCombo = _combo != null ? _combo.MaxCombo : 0;
            _overlayValues.text = $"{_tracker.PerfectCount}\n{_tracker.GoodCount}\n{_tracker.BadCount}\n{_tracker.MissCount}\n{maxCombo}";
        }

        // ----------------------------------------------------------------
        // Building
        // ----------------------------------------------------------------

        // Bottom centre, under the receptors and clear of the CRT bars: the only strip the lanes never cross.
        private void BuildLine(RectTransform canvas)
        {
            _line = UIHelpers.MakeText(canvas, "GradeLine", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 42f), new Vector2(700f, 40f), 30, TextAnchor.MiddleCenter, UIHelpers.OffWhite);
            AddOutline(_line);
        }

        // On the player's side: right edge, about three quarters up the screen, clear of the CRT bars.
        // No backing panel: outlined text keeps the notes of the rightmost lane visible behind it.
        private void BuildOverlay(RectTransform canvas)
        {
            const float w = 230f, h = 180f;
            var go = new GameObject("StatsOverlay", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            _overlay = go;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.75f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-45f, 0f);
            rt.sizeDelta = new Vector2(w, h);

            // Numbers on the left (right-aligned so the digits line up), labels on the right.
            _overlayValues = UIHelpers.MakeText(rt, "Values", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(70f, h), 24, TextAnchor.MiddleRight, UIHelpers.OffWhite);
            _overlayValues.lineSpacing = 1.15f;
            AddOutline(_overlayValues);

            var labels = UIHelpers.MakeText(rt, "Labels", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                Vector2.zero, new Vector2(145f, h), 24, TextAnchor.MiddleLeft, UIHelpers.AmberOrange);
            labels.lineSpacing = 1.15f;
            labels.text = "PERFECT\nGOOD\nBAD\nMISS\nMAX COMBO";
            AddOutline(labels);
        }

        private void BuildResult(RectTransform resultBG)
        {
            var go = new GameObject("GradeResult", typeof(RectTransform));
            go.transform.SetParent(resultBG, false);
            _resultRoot = go.GetComponent<RectTransform>();
            _resultRoot.anchorMin = Vector2.zero; _resultRoot.anchorMax = Vector2.one;
            _resultRoot.offsetMin = Vector2.zero; _resultRoot.offsetMax = Vector2.zero;

            _gradeText = CenterText("Grade", 150f, 170, UIHelpers.WarmGold);
            _gradeText.fontStyle = FontStyle.Bold;
            AddOutline(_gradeText);
            _tagText = CenterText("Tag", 30f, 30, UIHelpers.OffWhite);
            _accuracyText = CenterText("Accuracy", -25f, 28, UIHelpers.OffWhite);
            _countsText = CenterText("Counts", -70f, 24, UIHelpers.AmberOrange);
            _timingText = CenterText("Timing", -110f, 22, UIHelpers.AmberOrange);
            _beatsText = CenterText("Beats", -190f, 44, UIHelpers.WarmGold);
            _beatsText.fontStyle = FontStyle.Bold;
            _bonusText = CenterText("GradeBonus", -232f, 22, UIHelpers.AmberOrange);
            _healText = CenterText("Heal", -270f, 24, UIHelpers.OffWhite);
            _healText.gameObject.SetActive(false);
            _relicText = CenterText("Relic", -310f, 26, UIHelpers.AmberOrange);
            _relicText.gameObject.SetActive(false);
            _promptText = CenterText("Prompt", -365f, 24, UIHelpers.OffWhite);
            _promptText.text = "Press any key";
            _promptText.gameObject.SetActive(false);

            _resultRoot.gameObject.SetActive(false);
        }

        private Text CenterText(string name, float y, int size, Color color)
        {
            var c = new Vector2(0.5f, 0.5f);
            return UIHelpers.MakeText(_resultRoot, name, c, c, c, new Vector2(0f, y), new Vector2(1400f, size + 16f), size, TextAnchor.MiddleCenter, color);
        }

        // ----------------------------------------------------------------
        // Helpers
        // ----------------------------------------------------------------

        private static string TimingLine(BattleStats stats)
        {
            if (stats.PerfectCount + stats.GoodCount + stats.BadCount == 0) return "";
            float ms = stats.AverageOffsetMs;
            if (Mathf.Abs(ms) < 5f) return "Right on time";
            return $"You hit {Mathf.Abs(ms):0} ms {(ms < 0f ? "early" : "late")} on average";
        }

        private static Color GradeColor(Grade grade) => grade switch
        {
            Grade.SPlus or Grade.S => UIHelpers.WarmGold,
            Grade.A or Grade.B => UIHelpers.OffWhite,
            Grade.C => UIHelpers.AmberOrange,
            _ => UIHelpers.RustOrange
        };

        private static Color TagColor(ClearTag tag) => tag switch
        {
            ClearTag.PerfectPitch => UIHelpers.WarmGold,
            ClearTag.CleanTake => UIHelpers.OffWhite,
            _ => UIHelpers.AmberOrange
        };

        private static void AddOutline(Text text)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = WithAlpha(UIHelpers.BgDeep, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        private static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        private static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
