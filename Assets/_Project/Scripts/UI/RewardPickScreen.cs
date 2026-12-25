using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RhythmRogue.Core;
using RhythmRogue.Core.Audio;
using RhythmRogue.Data;
using RhythmRogue.Battle;
using RhythmRogue.Util;
using RhythmRogue.Util.Random;
using RhythmRogue.UI.Navigation;

namespace RhythmRogue.UI
{
    public class RewardPickScreen : MonoBehaviour
    {
        private const string SceneName = "RewardScene";
        private const int OverlaySortingBoost = 150; // Above the battle HUD canvases (up to 125), under the pause menu (500).

        private static bool s_overlay, s_overlayDone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_overlay = s_overlayDone = false;

        /// <summary>
        /// Opens the relic screen on top of the current scene (used after an area boss) and finishes once a relic
        /// is taken or skipped and the screen is unloaded again.
        /// </summary>
        public static IEnumerator ShowOverlay()
        {
            s_overlay = true;
            s_overlayDone = false;
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            while (!s_overlayDone) yield return null;
            yield return SceneManager.UnloadSceneAsync(SceneName);
            s_overlay = false;
        }

        [Header("References")]
        [SerializeField] private RunState _runState;
        [SerializeField] private RelicPool _relicPool;
        [Header("Options")]
        [SerializeField] private int _optionCount = 3;
        [SerializeField] private int _eliteOptionCount = 3;
        [Header("Encore tokens")]
        [Tooltip("Scene button that spends one Encore token to reroll the offered relics.")]
        [SerializeField] private Button _rerollButton;

        private Canvas _canvas;
        private RectTransform _canvasRT;
        private List<RelicData> _options;
        private readonly List<Button> _optionButtons = new();
        private readonly List<GameObject> _cards = new();
        private int _rerolls;
        private Button _skipButton;
        private Text _titleText;
        private bool _picked;
        private UIFocusSetter _focusSetter;

        private void Awake()
        {
            if (s_overlay) PrepareOverlay();
        }

        /// <summary>
        /// Over another scene this scene's own camera and audio listener would clash with that scene's, so they
        /// switch off. Its canvases move above the battle HUD.
        /// </summary>
        private void PrepareOverlay()
        {
            Scene own = gameObject.scene;
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (cam.gameObject.scene == own) cam.gameObject.SetActive(false);
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (canvas.gameObject.scene == own && canvas.isRootCanvas) canvas.sortingOrder += OverlaySortingBoost;
        }

        private void Start()
        {
            GenerateOptions();
            CreateUI();
            if (s_overlay) _canvas.sortingOrder += OverlaySortingBoost;
            SetUpReroll();
            // Continue the map ambient through the reward screen. The battle's stop call
            // left the music silent; this fades it back in so the moment of picking a relic
            // shares the same atmosphere as the map itself.
            MusicManager.Instance.Play(_runState != null ? _runState.MapMusic : MusicTrack.MapShamanic);
        }

        private void GenerateOptions()
        {
            if (_relicPool == null || _runState == null) { _options = new List<RelicData>(); return; }
            _options = _relicPool.PickOptions(RewardRng(), OptionCount(), _runState.ActiveRelics, UnlockService.Instance);
        }

        /// <summary>How many relics to offer: the elite count after an elite fight.</summary>
        private int OptionCount() => _runState.LastBattleWasElite ? Mathf.Max(_optionCount, _eliteOptionCount) : _optionCount;

        /// <summary>
        /// The seeded stream for the offer. The first offer keeps its original stream; each reroll gets its own,
        /// so the same seed rerolls into the same relics.
        /// </summary>
        private ISeededRandom RewardRng()
        {
            if (_runState.RunSeed == null) return new SeededRandom(System.Environment.TickCount + _rerolls);
            int stream = _rerolls == 0 ? _runState.BattlesWon : 0x52520000 + _runState.BattlesWon * 100 + _rerolls;
            return _runState.RunSeed.GetRandom(RandomDomain.Rewards, stream);
        }

        /// <summary>
        /// A fresh offer for a reroll: relics not owned and not just shown. When the pool runs short it tops up
        /// with relics from the previous offer, so the row stays full.
        /// </summary>
        private List<RelicData> RerollOptions(List<RelicData> previous)
        {
            ISeededRandom rng = RewardRng();
            int count = OptionCount();
            var exclude = new List<RelicData>(_runState.ActiveRelics);
            exclude.AddRange(previous);
            List<RelicData> fresh = _relicPool.PickOptions(rng, count, exclude, UnlockService.Instance);
            if (fresh.Count < count)
            {
                exclude = new List<RelicData>(_runState.ActiveRelics);
                exclude.AddRange(fresh);
                fresh.AddRange(_relicPool.PickOptions(rng, count - fresh.Count, exclude, UnlockService.Instance));
            }
            return fresh;
        }

        /// <summary>Hook up the scene's Reroll button. Hidden when there is nothing to reroll.</summary>
        private void SetUpReroll()
        {
            if (_rerollButton == null) return;
            if (_options.Count == 0) { _rerollButton.gameObject.SetActive(false); return; }
            _rerollButton.onClick.AddListener(OnReroll);
            UISelectableStyle.Apply(_rerollButton);
            if (_runState != null) _runState.OnEncoreTokensChanged += OnEncoreTokensChanged;
            RefreshReroll();
        }

        private void OnDestroy()
        {
            if (_runState != null) _runState.OnEncoreTokensChanged -= OnEncoreTokensChanged;
        }

        private void OnEncoreTokensChanged(int total, int delta) => RefreshReroll();

        /// <summary>Reroll works only with a token in hand and before a relic is taken. Skip links left to it only then.</summary>
        private void RefreshReroll()
        {
            if (_rerollButton == null || _runState == null) return;
            bool canReroll = !_picked && _options.Count > 0 && _runState.EncoreTokens > 0;
            _rerollButton.interactable = canReroll;
            if (_skipButton == null) return;
            var nav = _skipButton.navigation;
            nav.selectOnLeft = canReroll ? _rerollButton : null;
            _skipButton.navigation = nav;
        }

        /// <summary>Spend an Encore token to swap the offered relics for a new set.</summary>
        private void OnReroll()
        {
            if (_picked || _runState == null || !_runState.TrySpendEncoreToken()) return;
            _rerolls++;
            _options = RerollOptions(_options);
            foreach (var card in _cards) Destroy(card);
            _cards.Clear();
            _optionButtons.Clear();
            BuildCards();
            WireNavigation();
            GameLog.Info($"[RewardPick] Reroll {_rerolls}: {string.Join(", ", _options.ConvertAll(r => r.relicName))}");

            // Stay on Reroll while it can be pressed again, otherwise move keyboard focus to the new cards.
            if (!_rerollButton.interactable && _optionButtons.Count > 0) _focusSetter.FocusOn(MiddleCard().gameObject);
        }

        private void OnRelicPicked(int index)
        {
            if (_picked || index < 0 || index >= _options.Count) return;
            _picked = true;
            RelicData chosen = _options[index];
            _runState.AcquireRelic(chosen, PlayerHealthAcquireContext.Default);
            GameLog.Info($"[RewardPick] Picked: {chosen.relicName}");
            foreach (var btn in _optionButtons) btn.interactable = false;
            if (_skipButton != null) _skipButton.interactable = false;
            RefreshReroll();
            _optionButtons[index].GetComponent<Image>().color = UIHelpers.WarmGold;
            StartCoroutine(TransitionAfterDelay(0.5f));
        }

        /// <summary>Leave without a relic, e.g. when every option has a downside the player doesn't want.</summary>
        private void OnSkip()
        {
            if (_picked) return;
            _picked = true;
            GameLog.Info("[RewardPick] Skipped the relic.");
            foreach (var btn in _optionButtons) btn.interactable = false;
            _skipButton.interactable = false;
            RefreshReroll();
            StartCoroutine(TransitionAfterDelay(0.2f));
        }

        private System.Collections.IEnumerator TransitionAfterDelay(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (s_overlay)
            {
                s_overlayDone = true;
                yield break;
            }
            var tm = SceneTransitionManager.Instance;
            if (tm != null) tm.GoToMap();
            else UnityEngine.SceneManagement.SceneManager.LoadScene(SceneTransitionManager.MAP_SCENE);
        }

        private void CreateUI()
        {
            GameObject canvasGO = new GameObject("RewardCanvas");
            canvasGO.transform.SetParent(transform);
            _canvas = canvasGO.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            _canvasRT = canvasGO.GetComponent<RectTransform>();
            UIEventSystemProvider.EnsureEventSystem();

            var bgGO = MakePanel(_canvasRT, "BG", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UIHelpers.BgDeep);
            bgGO.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            bgGO.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            string titlePrefix = s_overlay ? "BOSS " : _runState.LastBattleWasElite ? "ELITE " : "";
            _titleText = MakeText(_canvasRT, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -80), new Vector2(1500, 80), 42, TextAnchor.MiddleCenter, UIHelpers.WarmGold);
            _titleText.fontStyle = FontStyle.Bold;
            _titleText.text = $"{titlePrefix}CHOOSE A RELIC";

            var sub = MakeText(_canvasRT, "Subtitle", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -140), new Vector2(1500, 50), 22, TextAnchor.MiddleCenter, UIHelpers.AmberOrange);
            sub.text = $"Relics: {_runState.ActiveRelics.Count}";

            // Currency shown by the shared top-right readout (coin + amount), matching the map and shop.
            CurrencyReadout.Create(_canvasRT, _runState);

            if (_options.Count == 0)
            {
                MakeText(_canvasRT, "NoRelics", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(1000, 70), 32, TextAnchor.MiddleCenter, UIHelpers.Shadow).text = "No relics available";
                StartCoroutine(TransitionAfterDelay(1.5f));
                return;
            }
            CreateRelicCards();
        }

        private void CreateRelicCards()
        {
            BuildCards();
            CreateSkipButton();
            _focusSetter = gameObject.AddComponent<UIFocusSetter>();
            WireNavigation();
        }

        /// <summary>One card per option, centred in a row.</summary>
        private void BuildCards()
        {
            float cardW = 450f, cardH = 600f, gap = 50f;
            float totalW = _options.Count * cardW + (_options.Count - 1) * gap;
            float startX = -totalW * 0.5f + cardW * 0.5f;

            for (int i = 0; i < _options.Count; i++)
                CreateRelicCard(_options[i], i, startX + i * (cardW + gap), cardW, cardH);
        }

        private Button MiddleCard() => _optionButtons[_optionButtons.Count > 2 ? 1 : 0];

        /// <summary>Arrow and gamepad navigation: across the cards, down to Skip, Reroll left of Skip.</summary>
        private void WireNavigation()
        {
            if (_optionButtons.Count > 0)
            {
                UINavigationHelper.WireHorizontal(_optionButtons.ToArray());
                // NOTE: deliberately NOT calling UISelectableStyle.Apply here. That sets a
                // ColorTint transition whose selected-state color multiplies the card
                // background, making the focused card a different color than its siblings.
                // Focus is instead shown by UIFocusFrame (a toggled gold ring) set up in
                // CreateRelicCard, with the button transition forced to None. We still want
                // the hover/confirm SFX that UISelectableStyle would have attached, so we
                // attach the sound component directly.
                foreach (var btn in _optionButtons)
                {
                    if (btn.GetComponent<UISelectableSounds>() == null)
                        btn.gameObject.AddComponent<UISelectableSounds>();
                }
                Button middle = MiddleCard();
                foreach (var btn in _optionButtons) UINavigationHelper.AddLink(btn, down: _skipButton);
                UINavigationHelper.AddLink(_skipButton, up: middle);
                if (_rerollButton != null) UINavigationHelper.Wire(_rerollButton, up: middle, right: _skipButton);
                _focusSetter.SetDefault(middle.gameObject);
            }
        }

        /// <summary>
        /// The Skip button under the cards, styled like the shop's Leave button. Cancel (Escape) is
        /// deliberately not bound to it, so a stray key press can't throw a relic away.
        /// </summary>
        private void CreateSkipButton()
        {
            var skipGO = new GameObject("SkipBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGO.transform.SetParent(_canvasRT, false);
            var rt = skipGO.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0, 60);
            rt.sizeDelta = new Vector2(320, 70);
            skipGO.GetComponent<Image>().color = UIHelpers.BgLight;
            var t = MakeText(rt, "Text", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 70), 28, TextAnchor.MiddleCenter, UIHelpers.OffWhite);
            t.fontStyle = FontStyle.Bold; t.text = "Skip";
            _skipButton = skipGO.GetComponent<Button>();
            _skipButton.onClick.AddListener(OnSkip);
            UISelectableStyle.Apply(_skipButton);
        }

        private void CreateRelicCard(RelicData relic, int index, float x, float cardW, float cardH)
        {
            Color bgColor = RelicRarityPalette.Background(relic.rarity);
            Color borderColor = RelicRarityPalette.Accent(relic.rarity);

            var cardGO = MakePanel(_canvasRT, $"Card_{index}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -40), new Vector2(cardW, cardH), bgColor);
            Button btn = cardGO.AddComponent<Button>();
            int idx = index; btn.onClick.AddListener(() => OnRelicPicked(idx));
            _optionButtons.Add(btn);
            _cards.Add(cardGO);
            RectTransform cardRT = cardGO.GetComponent<RectTransform>();

            // Always-on rarity border: a thin static halo behind the card, tinted by rarity.
            // Identical for cards of the same rarity, never recolored by focus state.
            var borderGO = MakePanel(cardRT, "Border", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(borderColor.r, borderColor.g, borderColor.b, 0.4f));
            var brt = borderGO.GetComponent<RectTransform>(); brt.offsetMin = new Vector2(-10, -10); brt.offsetMax = new Vector2(10, 10); brt.SetAsFirstSibling();

            // Focus frame: a bright gold ring shown ONLY when this card has keyboard/mouse
            // focus. Hidden by default, toggled by UIFocusFrame via select/hover events.
            //
            // Ordering matters. Both this frame and the rarity border sit BEHIND the card
            // body (SetAsFirstSibling makes the most-recently-set one the back-most child).
            // We want, from back to front: focus frame (biggest) -> rarity border -> card body.
            // So the focus frame must be set to first-sibling AFTER the border, and must be
            // LARGER than the border (16px vs 10px outset) so a gold edge peeks out beyond
            // the rarity halo when focused. If it were smaller or set before the border, the
            // border would completely cover it and the focus highlight would be invisible
            // (which was the original bug).
            //
            // Replaces Unity's ColorTint focus transition, which multiplied the selected-state
            // color against the card background and made the focused card a different color
            // than its siblings. With ColorTint off + this frame, card backgrounds stay true.
            var focusFrameGO = MakePanel(cardRT, "FocusFrame", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UIHelpers.WarmGold);
            var ffrt = focusFrameGO.GetComponent<RectTransform>(); ffrt.offsetMin = new Vector2(-16, -16); ffrt.offsetMax = new Vector2(16, 16); ffrt.SetAsFirstSibling();

            // Disable Unity's built-in tint transition and drive focus via UIFocusFrame.
            btn.transition = Selectable.Transition.None;
            var focus = cardGO.AddComponent<UIFocusFrame>();
            focus.SetFrame(focusFrameGO);

            MakeText(cardRT, "Rarity", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(cardW - 40, 40), 18, TextAnchor.MiddleCenter, borderColor).text = relic.rarity.ToString().ToUpper();

            var iconBG = MakePanel(cardRT, "IconBG", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -140), new Vector2(150, 150), RelicRarityPalette.IconSwatch(relic.rarity));
            // Icon sprite on top of the colour swatch: the relic's own art if assigned, else
            // the shared placeholder (the map's event '?' sprite). Always shows something.
            Sprite resolvedIcon = RelicIcons.For(relic, _runState != null ? _runState.CurrentArea : null);
            if (resolvedIcon != null)
            {
                var iconSpriteGO = new GameObject("IconSprite", typeof(RectTransform), typeof(Image));
                iconSpriteGO.transform.SetParent(iconBG.GetComponent<RectTransform>(), false);
                var isRT = iconSpriteGO.GetComponent<RectTransform>();
                isRT.anchorMin = Vector2.zero; isRT.anchorMax = Vector2.one;
                isRT.offsetMin = new Vector2(15, 15); isRT.offsetMax = new Vector2(-15, -15);
                var isImg = iconSpriteGO.GetComponent<Image>();
                isImg.sprite = resolvedIcon;
                isImg.color = UIHelpers.OffWhite;
                isImg.preserveAspect = true;
                isImg.raycastTarget = false;
            }

            var nameText = MakeText(cardRT, "Name", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -250), new Vector2(cardW - 40, 60), 28, TextAnchor.MiddleCenter, UIHelpers.OffWhite);
            nameText.fontStyle = FontStyle.Bold; nameText.text = relic.relicName;

            var descText = MakeText(cardRT, "Desc", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -360), new Vector2(cardW - 60, 200), 20, TextAnchor.UpperCenter, UIHelpers.AmberOrange);
            descText.horizontalOverflow = HorizontalWrapMode.Wrap;
            descText.text = relic.description;
            RelicData slotted = _runState != null ? _runState.SlottedActive : null;
            if (relic.IsActive && slotted != null) descText.text += $"\n\nReplaces {slotted.relicName}.";

            string valueStr = relic.ShortEffectSummary;
            if (!string.IsNullOrEmpty(valueStr))
            {
                var vt = MakeText(cardRT, "Value", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(cardW - 40, 50), 24, TextAnchor.MiddleCenter, UIHelpers.WarmGold);
                vt.fontStyle = FontStyle.Bold; vt.text = valueStr;
            }
        }

        private static GameObject MakePanel(RectTransform parent, string name, Vector2 ancMin, Vector2 ancMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = ancMin; rt.anchorMax = ancMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            obj.GetComponent<Image>().color = color;
            return obj;
        }

        private static Text MakeText(RectTransform parent, string name, Vector2 ancMin, Vector2 ancMax, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = ancMin; rt.anchorMax = ancMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var t = obj.GetComponent<Text>();
            t.font = UIHelpers.GetDefaultFont(fontSize);
            t.fontSize = fontSize; t.alignment = align; t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}