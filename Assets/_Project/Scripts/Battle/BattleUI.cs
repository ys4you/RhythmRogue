using System.Collections;
using RhythmRogue.Core.Audio;
using RhythmRogue.UI;
using RhythmRogue.Util;
using UnityEngine;
using UnityEngine.UI;

namespace RhythmRogue.Battle
{
    public class BattleUI : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private BattleManager _battleManager;
        [SerializeField] private ComboSystem _comboSystem;
        [SerializeField] private DamagePipeline _damagePipeline;
        [SerializeField] private EnemyHealth _enemyHealth;
        [Tooltip("Feeds the grade line, the stats overlay and the result grade. Found in the scene when empty.")]
        [SerializeField] private AccuracyTracker _accuracyTracker;

        [Header("Enemy Info")]
        [SerializeField] private Data.EnemyData _fallbackEnemyData;

        [Header("Guard")]
        [Tooltip("Optional shield sprites for the guard indicator. Assign BOTH to show a shield icon " +
                 "instead of the GUARDED/EXPOSED text box. Up = guard intact, Down = guard broken.")]
        [SerializeField] private Sprite _guardUpSprite;
        [SerializeField] private Sprite _guardDownSprite;
        [Tooltip("Optional middle 'cracked' shield frame. When the Sound Barrier relic is active the " +
                 "badge shows the shield by charges: full (Up) at max, this Cracked frame in between, " +
                 "Broken (Down) at zero. If empty, the in-between state falls back to the broken frame.")]
        [SerializeField] private Sprite _guardCrackedSprite;

        [Header("Combo")]
        [Tooltip("Group of the combo display in the scene (on the player's highway). Keep it stretched over its " +
                 "world-space canvas and move or scale the canvas to place it. In play mode the group moves onto the " +
                 "HUD canvas at the same spot and size, so it draws at full resolution.")]
        [SerializeField] private RectTransform _comboRect;
        [Tooltip("Combo count text inside the combo display.")]
        [SerializeField] private Text _comboText;
        [Tooltip("Multiplier text inside the combo display.")]
        [SerializeField] private Text _multiplierText;

        private Canvas _canvas;
        // HP bars use direct RectTransform width scaling rather than Image.Type.Filled,
        // because Filled mode has rendering edge cases when no sprite is assigned to the
        // Image component. Width scaling works unconditionally and produces the cleaner
        // 'traditional HP bar' look (just shrinks from right to left, no ghost trail).
        private RectTransform _playerHPFillRT;
        private Image _playerHPFill;
        private float _playerHPBarWidth;
        private Text _playerHPText;
        private RectTransform _enemyHPFillRT;
        private Image _enemyHPFill;
        private float _enemyHPBarWidth;
        private Text _enemyNameText, _bossLabel;
        private Text _enemyHPText;
        private Text _guardText;
        private Image _guardBadgeBG;
        private Image _guardImage;
        private RectTransform _guardRect;
        private bool _guardUpVisual = true;
        private float _guardPopScale = 1f;
        private Color _guardDownColor;
        private int _shieldCharges;
        private int _shieldChargesMax;
        private Text _scoreText;
        private int _currentScore, _displayScore;
        private Text _resultText;
        private Image _resultBG;
        private float _playerHPTarget = 1f, _playerHPDisplay = 1f;
        private float _enemyHPTarget = 1f, _enemyHPDisplay = 1f;
        private float _comboPopScale = 1f, _playerFlash, _enemyFlash;
        private Vector3 _comboBaseScale = Vector3.one;
        private RectTransform _comboAnchor;
        private PlayerHealth _playerHealth;
        private BattleGradeView _gradeView;

        private void Awake()
        {
            _playerHealth = PlayerHealth.Instance;
            if (_accuracyTracker == null) _accuracyTracker = FindFirstObjectByType<AccuracyTracker>();
            CreateUI();
            SetupCombo();
        }

        private void OnDestroy() => _gradeView?.Dispose();

        private void OnEnable()
        {
            if (_playerHealth?.Health != null)
            {
                _playerHealth.Health.OnDamaged += OnPlayerDamaged;
                _playerHealth.Health.OnHealed += OnPlayerHealed;
                _playerHealth.Health.OnHPChanged += OnPlayerHPChanged;
            }
            if (_comboSystem != null)
            {
                _comboSystem.OnComboChanged += OnComboChanged;
                _comboSystem.OnComboReset += OnComboReset;
                _comboSystem.OnComboMilestone += OnComboMilestone;
            }
            if (_damagePipeline != null)
            {
                _damagePipeline.OnDamageDealt += OnDamageDealt;
                _damagePipeline.OnGuardChanged += OnGuardChanged;
                _damagePipeline.OnShieldChanged += OnShieldChanged;
            }
        }

        private void Start()
        {
            // NOTE: We deliberately do NOT subscribe to _enemyHealth.Health events here.
            // _enemyHealth.Health is created inside EnemyHealth.InitForBattle(), which is
            // called from BattleManager.Start() - and Unity does not guarantee that runs
            // before BattleUI.Start(). Any subscription attempt here would silently no-op
            // against the null Health, then never get retried once Health is created.
            // Instead, the enemy HP bar polls _enemyHealth.HPPercent every frame in
            // LateUpdate. The cost is one property access; the gain is no race condition.
            UpdatePlayerHP(); UpdateEnemyHP(); SetCombo(0, 1f); SetScore(0);
            SetGuardVisual(_damagePipeline == null || _damagePipeline.GuardUp, animate: false);

            var enemyData = _battleManager?.CurrentEnemy ?? _fallbackEnemyData;
            if (enemyData != null)
            {
                _enemyNameText.text = enemyData.enemyName;
                if (enemyData.IsBoss) { _bossLabel.text = "BOSS"; _bossLabel.gameObject.SetActive(true); _enemyNameText.color = UIHelpers.RustOrange; }
                else _bossLabel.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (_playerHealth?.Health != null)
            {
                _playerHealth.Health.OnDamaged -= OnPlayerDamaged;
                _playerHealth.Health.OnHealed -= OnPlayerHealed;
                _playerHealth.Health.OnHPChanged -= OnPlayerHPChanged;
            }
            if (_comboSystem != null) { _comboSystem.OnComboChanged -= OnComboChanged; _comboSystem.OnComboReset -= OnComboReset; _comboSystem.OnComboMilestone -= OnComboMilestone; }
            if (_damagePipeline != null)
            {
                _damagePipeline.OnDamageDealt -= OnDamageDealt;
                _damagePipeline.OnGuardChanged -= OnGuardChanged;
                _damagePipeline.OnShieldChanged -= OnShieldChanged;
            }
            // Enemy events were never subscribed (see Start() comment), so nothing to unwire.
        }

        private void LateUpdate()
        {
            _gradeView?.Tick();

            // Poll enemy HP each frame. EnemyHealth.Health is created mid-lifecycle
            // (during BattleManager.Start), so subscribing at BattleUI.Start would race
            // the creation and silently no-op. Polling sidesteps the order entirely.
            if (_enemyHealth?.Health != null)
            {
                float newTarget = _enemyHealth.HPPercent;
                if (newTarget < _enemyHPTarget - 0.001f) _enemyFlash = 1f;
                _enemyHPTarget = newTarget;
                if (_enemyHPText != null) _enemyHPText.text = $"{_enemyHealth.CurrentHP}/{_enemyHealth.MaxHP}";
            }

            // Lerp displayed HP toward the target. Lerp factor 8 gives a quick but visible
            // animation: a Perfect-tier hit drops the bar over ~150ms which reads as
            // 'something happened' without feeling lazy.
            _playerHPDisplay = Mathf.Lerp(_playerHPDisplay, _playerHPTarget, Time.deltaTime * 8f);
            _enemyHPDisplay = Mathf.Lerp(_enemyHPDisplay, _enemyHPTarget, Time.deltaTime * 8f);

            // Direct width scaling. Pivot of the fill RectTransform is (0, 0.5) so changing
            // sizeDelta.x shrinks the bar from the right toward the left, which is the
            // 'traditional HP bar' visual the player expects.
            ApplyHPBarWidth(_playerHPFillRT, _playerHPBarWidth, _playerHPDisplay);
            ApplyHPBarWidth(_enemyHPFillRT, _enemyHPBarWidth, _enemyHPDisplay);

            _playerHPFill.color = UIHelpers.HPColor(_playerHPDisplay);
            _enemyHPFill.color = UIHelpers.HPColor(_enemyHPDisplay);

            if (_playerFlash > 0f) { _playerFlash -= Time.deltaTime * 4f; _playerHPFill.color = Color.Lerp(_playerHPFill.color, UIHelpers.OffWhite, _playerFlash); }
            if (_enemyFlash > 0f) { _enemyFlash -= Time.deltaTime * 4f; _enemyHPFill.color = Color.Lerp(_enemyHPFill.color, UIHelpers.OffWhite, _enemyFlash); }
            if (_comboPopScale > 1f) _comboPopScale = Mathf.Lerp(_comboPopScale, 1f, Time.deltaTime * 10f);
            FollowComboAnchor();
            if (_guardPopScale > 1f) { _guardPopScale = Mathf.Lerp(_guardPopScale, 1f, Time.deltaTime * 10f); if (_guardRect != null) _guardRect.localScale = Vector3.one * _guardPopScale; }

            if (_displayScore < _currentScore)
            {
                _displayScore = (int)Mathf.Lerp(_displayScore, _currentScore, Time.deltaTime * 12f);
                if (_currentScore - _displayScore < 2) _displayScore = _currentScore;
                _scoreText.text = _displayScore.ToString();
            }
        }

        /// <summary>
        /// Set the width of an HP-bar fill RectTransform based on a 0-1 percentage of
        /// the original maximum width. RectTransform anchored to top-left + bottom-left
        /// of its parent with pivot (0, 0.5), so sizeDelta.x is the literal pixel width
        /// of the bar (no anchor math needed).
        /// </summary>
        private static void ApplyHPBarWidth(RectTransform fillRT, float maxWidth, float percent)
        {
            if (fillRT == null) return;
            float w = Mathf.Max(0f, maxWidth * Mathf.Clamp01(percent));
            var sd = fillRT.sizeDelta;
            fillRT.sizeDelta = new Vector2(w, sd.y);
        }

        private void OnPlayerDamaged(int amount, int current) => _playerFlash = 1f;
        private void OnPlayerHealed(int amount, int current) { }
        private void OnPlayerHPChanged(int current, int max) => UpdatePlayerHP();
        private void OnEnemyDamaged(int amount, int current) => _enemyFlash = 1f;
        private void OnEnemyHPChanged(int current, int max) => UpdateEnemyHP();
        private void OnComboChanged(int combo, float mult) => SetCombo(combo, mult);
        private void OnComboReset(int lost) { SetCombo(0, 1f); if (_comboText != null) _comboText.color = UIHelpers.RustOrange; }
        private void OnComboMilestone(int milestone)
        {
            _comboPopScale = 1.5f;
            if (_comboText != null) _comboText.color = UIHelpers.WarmGold;
            var mgr = AudioManager.Instance;
            if (mgr != null) mgr.Play(SfxId.ComboMilestone);
        }
        private void OnDamageDealt(DamageResult result) { if (!result.IsPlayerDamage) _currentScore += result.Amount; }

        private void OnGuardChanged(bool up) => SetGuardVisual(up, animate: true);

        /// <summary>
        /// Sound Barrier charge changed (consumed on a Miss, or reset at battle start). While the
        /// relic is active this badge shows the shield cracking instead of the guard state, so store
        /// the charges and refresh.
        /// </summary>
        private void OnShieldChanged(int current, int max)
        {
            bool wasActive = _shieldChargesMax > 0;
            _shieldCharges = current;
            _shieldChargesMax = max;
            SetGuardVisual(_guardUpVisual, animate: wasActive || max > 0);
        }

        /// <summary>
        /// Reflect guard state on the bottom-left badge. Guarded reads as a bright, filled badge
        /// with dark text; exposed flips it to a dim badge with an amber "EXPOSED" warning (no red
        /// in the palette). The transition pops the badge so a guard break catches the eye even
        /// while the player is watching the highway.
        ///
        /// When the Sound Barrier relic is active (max charges &gt; 0) the shield takes over this
        /// badge: full frame at max charges, the cracked frame in between, the broken frame at zero,
        /// so spending a charge visibly cracks the shield.
        /// </summary>
        private void SetGuardVisual(bool up, bool animate)
        {
            _guardUpVisual = up;
            bool shieldActive = _shieldChargesMax > 0;
            bool haveSprites = _guardUpSprite != null && _guardDownSprite != null;

            if (shieldActive)
            {
                if (_guardImage != null)
                {
                    _guardImage.enabled = haveSprites;
                    if (haveSprites) { _guardImage.sprite = ShieldChargeSprite(); _guardImage.color = Color.white; }
                }
                if (_guardBadgeBG != null) _guardBadgeBG.enabled = !haveSprites;
                if (_guardText != null)
                {
                    _guardText.enabled = !haveSprites;
                    if (!haveSprites && _guardBadgeBG != null)
                    {
                        bool intact = _shieldCharges > 0;
                        _guardText.text = intact ? $"SHIELD {_shieldCharges}" : "BROKEN";
                        _guardText.color = intact ? UIHelpers.BgDeep : UIHelpers.AmberOrange;
                        _guardBadgeBG.color = intact ? UIHelpers.WarmGold : _guardDownColor;
                    }
                }
                if (animate) _guardPopScale = 1.4f;
                return;
            }

            // Sprite mode: show the shield icon, hide the text box. Text mode: the reverse.
            if (_guardImage != null)
            {
                _guardImage.enabled = haveSprites;
                if (haveSprites)
                {
                    _guardImage.sprite = up ? _guardUpSprite : _guardDownSprite;
                    _guardImage.color = Color.white;
                }
            }
            if (_guardBadgeBG != null) _guardBadgeBG.enabled = !haveSprites;
            if (_guardText != null) _guardText.enabled = !haveSprites;

            if (!haveSprites && _guardText != null && _guardBadgeBG != null)
            {
                if (up)
                {
                    _guardText.text = "GUARDED";
                    _guardText.color = UIHelpers.BgDeep;
                    _guardBadgeBG.color = UIHelpers.WarmGold;
                }
                else
                {
                    _guardText.text = "EXPOSED";
                    _guardText.color = UIHelpers.AmberOrange;
                    _guardBadgeBG.color = _guardDownColor;
                }
            }

            if (animate) _guardPopScale = 1.4f;
        }

        /// <summary>
        /// Which shield frame to show for the current Sound Barrier charges: full at max, broken at
        /// zero, the cracked frame in between (falls back to the broken frame if none is wired).
        /// </summary>
        private Sprite ShieldChargeSprite()
        {
            if (_shieldCharges <= 0) return _guardDownSprite;
            if (_shieldCharges >= _shieldChargesMax) return _guardUpSprite;
            return _guardCrackedSprite != null ? _guardCrackedSprite : _guardDownSprite;
        }

        private void UpdatePlayerHP()
        {
            if (_playerHealth == null) return;
            _playerHPTarget = _playerHealth.HPPercent;
            _playerHPText.text = $"{_playerHealth.CurrentHP}/{_playerHealth.MaxHP}";
        }

        private void UpdateEnemyHP()
        {
            if (_enemyHealth?.Health == null) return;
            _enemyHPTarget = _enemyHealth.HPPercent;
        }

        /// <summary>
        /// Move the scene's combo group from its world-space canvas onto the HUD canvas. The battle camera draws
        /// the world at 384 x 216, which made the text blocky; the HUD canvas draws at full resolution.
        /// The world canvas stays as the anchor that <see cref="FollowComboAnchor"/> follows.
        /// </summary>
        private void SetupCombo()
        {
            if (_comboRect == null || _comboText == null || _multiplierText == null)
            {
                GameLog.Warn("[BattleUI] No combo display assigned, so the combo count won't show.");
                return;
            }
            _comboBaseScale = _comboRect.localScale;
            _comboAnchor = _comboRect.parent as RectTransform;
            if (_comboAnchor != null)
            {
                Vector2 size = _comboAnchor.rect.size;
                _comboRect.SetParent(_canvas.transform, false);
                _comboRect.anchorMin = _comboRect.anchorMax = _comboRect.pivot = new Vector2(0.5f, 0.5f);
                _comboRect.sizeDelta = size;
                _comboAnchor.gameObject.SetActive(false);
            }
            SetCombo(0, 1f);
        }

        /// <summary>Keep the combo group on its world anchor, at the size the anchor has on screen, plus the hit pop.</summary>
        private void FollowComboAnchor()
        {
            if (_comboRect == null) return;
            float scale = 1f;
            Camera cam = Camera.main;
            if (_comboAnchor != null && cam != null && cam.orthographic)
            {
                Vector2 screen = cam.WorldToScreenPoint(_comboAnchor.position);
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)_canvas.transform, screen, null, out Vector2 local);
                _comboRect.anchoredPosition = local;

                // World units to screen pixels, then screen pixels to HUD canvas units.
                float pixelsPerUnit = cam.pixelHeight / (2f * cam.orthographicSize);
                scale = _comboAnchor.lossyScale.y * pixelsPerUnit / _canvas.scaleFactor;
            }
            _comboRect.localScale = _comboBaseScale * (scale * _comboPopScale);
        }

        private void SetCombo(int combo, float mult)
        {
            if (_comboText == null || _multiplierText == null) return;
            _comboText.text = combo > 0 ? combo.ToString() : "";
            _multiplierText.text = combo > 0 ? $"x{mult:F1}" : "";
            _comboText.color = UIHelpers.OffWhite;
            if (combo > 0) _comboPopScale = 1.2f;
        }

        private void SetScore(int score) { _currentScore = score; _displayScore = score; _scoreText.text = score.ToString(); }

        /// <summary>Show the result panel: VICTORY or DEFEATED, then the grade, stats and Beats from <paramref name="stats"/>.</summary>
        public void ShowResult(bool victory, BattleStats stats)
        {
            _resultBG.gameObject.SetActive(true);
            _resultText.text = victory ? "VICTORY" : "DEFEATED";
            _resultText.color = victory ? UIHelpers.WarmGold : UIHelpers.RustOrange;
            if (_comboRect != null) _comboRect.gameObject.SetActive(false);
            _gradeView?.ShowResult(victory, stats);
            StartCoroutine(AnimateResult());
        }

        /// <summary>Show the "press any key" line once the result can be closed.</summary>
        public void ShowContinuePrompt() => _gradeView?.ShowContinuePrompt();

        private IEnumerator AnimateResult()
        {
            RectTransform rt = _resultText.GetComponent<RectTransform>();
            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                rt.localScale = Vector3.one * Mathf.Lerp(2f, 1f, t / 0.3f);
                Color c = _resultBG.color; c.a = Mathf.Lerp(0f, 0.85f, t / 0.3f); _resultBG.color = c;
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        private void CreateUI()
        {
            var canvasGO = new GameObject("BattleCanvas");
            canvasGO.transform.SetParent(transform);
            _canvas = canvasGO.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            RectTransform canvasRT = canvasGO.GetComponent<RectTransform>();

            // Enemy name + HP (top center, inset from CRT bezel)
            _enemyNameText = CreateText(canvasRT, "EnemyName", "Enemy",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -50), new Vector2(600, 50), 32, TextAnchor.MiddleCenter, UIHelpers.OffWhite);

            _bossLabel = CreateText(canvasRT, "BossLabel", "",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-325, -50), new Vector2(250, 50), 32, TextAnchor.MiddleRight, UIHelpers.RustOrange);
            _bossLabel.fontStyle = FontStyle.Bold;
            _bossLabel.gameObject.SetActive(false);

            // Enemy HP bar: the fight's main progress readout, so it is deliberately the largest,
            // brightest bar on screen and the second thing the eye catches after the notes. A gold
            // frame panel sits behind it (created first so it renders underneath) to make it pop,
            // and it sits below the name so the two never overlap.
            const float enemyBarW = 780f, enemyBarH = 48f, enemyBarY = -110f, framePad = 4f;
            CreatePanel(canvasRT, "EnemyHP_Frame",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, enemyBarY + framePad), new Vector2(enemyBarW + framePad * 2f, enemyBarH + framePad * 2f),
                UIHelpers.WarmGold);

            _enemyHPBarWidth = CreateHPBar(canvasRT, "EnemyHP",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, enemyBarY), new Vector2(enemyBarW, enemyBarH),
                UIHelpers.RustOrange, out _enemyHPFill, out _enemyHPFillRT);

            // Absolute HP number centered on the bar (a real value, not a percent), bigger and bold
            // with a dark outline so it stays legible against the fill. Mirrors the player readout.
            _enemyHPText = CreateText(canvasRT, "EnemyHPText", "",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, enemyBarY), new Vector2(enemyBarW, enemyBarH), 30, TextAnchor.MiddleCenter, UIHelpers.OffWhite);
            _enemyHPText.fontStyle = FontStyle.Bold;
            var enemyHPOutline = _enemyHPText.gameObject.AddComponent<Outline>();
            enemyHPOutline.effectColor = new Color(UIHelpers.BgDeep.r, UIHelpers.BgDeep.g, UIHelpers.BgDeep.b, 0.9f);
            enemyHPOutline.effectDistance = new Vector2(2f, -2f);

            // Player HP (bottom-left, inset from CRT bezel)
            _playerHPText = CreateText(canvasRT, "PlayerHPText", "100/100",
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(50, 100), new Vector2(300, 50), 26, TextAnchor.MiddleLeft, UIHelpers.OffWhite);

            _playerHPBarWidth = CreateHPBar(canvasRT, "PlayerHP",
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(50, 55), new Vector2(400, 25),
                UIHelpers.WarmGold, out _playerHPFill, out _playerHPFillRT);

            // Guard indicator (top-left, clear of the receptor row so it never covers a lane).
            // Defaults to a bright gold "GUARDED" box that flips to a dim "EXPOSED" the instant a
            // Miss drops the guard. If both shield sprites are assigned in the inspector it shows a
            // shield icon instead (intact vs broken). Rule lives in DamagePipeline (starts up,
            // drops on Miss, restored on the next hit).
            _guardDownColor = new Color(UIHelpers.BgSurface.r, UIHelpers.BgSurface.g, UIHelpers.BgSurface.b, 0.85f);
            var guardBadge = CreatePanel(canvasRT, "GuardBadge",
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(50, -50), new Vector2(200, 46), UIHelpers.WarmGold);
            _guardBadgeBG = guardBadge.GetComponent<Image>();
            _guardRect = guardBadge.GetComponent<RectTransform>();

            _guardText = CreateText(_guardRect, "GuardLabel", "GUARDED",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(200, 46), 24, TextAnchor.MiddleCenter, UIHelpers.BgDeep);
            _guardText.fontStyle = FontStyle.Bold;

            // Shield icon, shown only when both sprites are wired (otherwise the text box is used).
            // Anchored to the badge's left edge so it sits in the corner once the box is hidden.
            var guardIcon = new GameObject("GuardIcon", typeof(RectTransform), typeof(Image));
            guardIcon.transform.SetParent(_guardRect, false);
            var guardIconRT = guardIcon.GetComponent<RectTransform>();
            guardIconRT.anchorMin = new Vector2(0f, 0.5f);
            guardIconRT.anchorMax = new Vector2(0f, 0.5f);
            guardIconRT.pivot = new Vector2(0f, 0.5f);
            guardIconRT.anchoredPosition = Vector2.zero;
            guardIconRT.sizeDelta = new Vector2(64, 64);
            _guardImage = guardIcon.GetComponent<Image>();
            _guardImage.preserveAspect = true;
            _guardImage.enabled = false;

            // Score (top-right, inset from CRT bezel)
            _scoreText = CreateText(canvasRT, "Score", "0",
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-50, -50), new Vector2(300, 50), 32, TextAnchor.MiddleRight, UIHelpers.AmberOrange);

            // Result overlay (fullscreen, unaffected by bezel)
            var resultBGObj = CreatePanel(canvasRT, "ResultBG",
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(UIHelpers.BgDeep.r, UIHelpers.BgDeep.g, UIHelpers.BgDeep.b, 0.6f));
            _resultBG = resultBGObj.GetComponent<Image>();
            var resultBGRT = resultBGObj.GetComponent<RectTransform>();
            resultBGRT.offsetMin = Vector2.zero; resultBGRT.offsetMax = Vector2.zero;

            _resultText = CreateText(resultBGRT, "ResultText", "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 330), new Vector2(1000, 150), 72, TextAnchor.MiddleCenter, UIHelpers.OffWhite);
            _resultText.fontStyle = FontStyle.Bold;

            // Grade line (bottom centre), stats overlay and the grade part of the result panel.
            _gradeView = new BattleGradeView(canvasRT, resultBGRT, _accuracyTracker, _comboSystem);
            resultBGObj.SetActive(false);
        }

        /// <summary>
        /// Create an HP bar consisting of a background panel + a fill panel.
        /// The fill is anchored to the top-left + bottom-left of the background with
        /// pivot (0, 0.5), so its sizeDelta.x maps directly to displayed pixel width.
        /// We resize that sizeDelta in LateUpdate; no Image.fillAmount, no sprite
        /// requirements, no rendering edge cases.
        ///
        /// Returns the inner-bar maximum width (after the 2px inset padding), which
        /// LateUpdate multiplies by HP percent to get the current displayed width.
        /// </summary>
        private float CreateHPBar(RectTransform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 pos, Vector2 size, Color fillColor,
            out Image fill, out RectTransform fillRT)
        {
            var bgObj = CreatePanel(parent, name + "_BG", anchorMin, anchorMax, pivot, pos, size, new Color(UIHelpers.BgSurface.r, UIHelpers.BgSurface.g, UIHelpers.BgSurface.b, 0.8f));
            var bgRT = bgObj.GetComponent<RectTransform>();

            const float pad = 2f;
            float innerWidth = size.x - pad * 2f;
            float innerHeight = size.y - pad * 2f;

            var fillObj = new GameObject(name + "_Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(bgRT, false);
            fillRT = fillObj.GetComponent<RectTransform>();
            // Anchor to the left edge of the background so the bar 'grows from the left'.
            // Pivot (0, 0.5) means sizeDelta.x IS the rendered width in pixels.
            fillRT.anchorMin = new Vector2(0, 0.5f);
            fillRT.anchorMax = new Vector2(0, 0.5f);
            fillRT.pivot = new Vector2(0, 0.5f);
            fillRT.anchoredPosition = new Vector2(pad, 0);
            fillRT.sizeDelta = new Vector2(innerWidth, innerHeight);

            fill = fillObj.GetComponent<Image>();
            fill.color = fillColor;
            // Image stays Simple (default). No sprite needed; Unity renders a solid colour
            // rectangle which is exactly what we want.
            return innerWidth;
        }

        private static GameObject CreatePanel(RectTransform parent, string name, Vector2 ancMin, Vector2 ancMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = ancMin; rt.anchorMax = ancMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            obj.GetComponent<Image>().color = color; return obj;
        }

        private static Text CreateText(RectTransform parent, string name, string text, Vector2 ancMin, Vector2 ancMax, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize, TextAnchor alignment, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = ancMin; rt.anchorMax = ancMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var t = obj.GetComponent<Text>();
            t.text = text; t.fontSize = fontSize; t.font = UIHelpers.GetDefaultFont(fontSize);
            t.alignment = alignment; t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}