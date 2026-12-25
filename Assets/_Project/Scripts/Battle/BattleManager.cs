using UnityEngine;
using RhythmRogue.Core;
using RhythmRogue.Core.Audio;
using RhythmRogue.Data;
using RhythmRogue.Map;
using RhythmRogue.Util.FSM;
using RhythmRogue.Util;
using RhythmRogue.Util.Random;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RhythmRogue.Battle
{
    /// <summary>
    /// Orchestrates battle lifecycle: Intro -> Playing -> Won/Lost.
    /// Chart resolution delegated to ChartProvider. Pause to PauseMenu.
    /// </summary>
    [DisallowMultipleComponent]
    public class BattleManager : MonoBehaviour
    {
        [Header("Run State")]
        [SerializeField] private RunState _runState;

        [Header("Chart")]
        [SerializeField] private ChartProvider _chartProvider;
        [SerializeField] private EnemyData _defaultEnemy;

        [Header("Highways")]
        [SerializeField] private NoteHighway _highway;
        [SerializeField] private EnemyHighway _enemyHighway;

        [Header("Elite Scaling")]
        [SerializeField] private EliteConfig _eliteConfig;

        [Header("Enemy HP")]
        [Tooltip("Sizes enemy HP from the song. Loads Resources/Configs/DefaultEnemyHP when empty.")]
        [SerializeField] private EnemyHPConfig _hpConfig;

        [Header("Relic Effects")]
        [SerializeField] private RelicEffectHandler _relicEffectHandler;

        [Tooltip("Runs the Scratch relic (scratching an empty lane during a hold). Idle without the relic.")]
        [SerializeField] private ScratchHandler _scratchHandler;

        [Tooltip("Runs the active relic slot. Idle without an active relic.")]
        [SerializeField] private ActiveRelicSlot _activeRelicSlot;

        [Header("Timing")]
        [Tooltip("Silent pause after the enemy appears before the song starts, in seconds. The song " +
                 "then plays immediately, and the chart's own note-free intro gives the opening notes " +
                 "their scroll-in runway. Set to 0 for the song to start the instant the fight does; " +
                 "raise it for a longer enemy-reveal beat before the music.")]
        [Range(0f, 5f)]
        [SerializeField] private float _introDelay = 1f;
        [Tooltip("Seconds the result panel (grade, stats, Beats) shows before a key press can close it. " +
                 "Keeps keys still held from the song from skipping it.")]
        [Range(0f, 5f)]
        [SerializeField] private float _endDelay = 2f;

        [Header("Systems")]
        [SerializeField] private InputHandler _inputHandler;
        [SerializeField] private HoldTracker _holdTracker;
        [SerializeField] private JudgmentSystem _judgmentSystem;
        [SerializeField] private ComboSystem _comboSystem;
        [SerializeField] private AccuracyTracker _accuracyTracker;
        [SerializeField] private DamagePipeline _damagePipeline;
        [SerializeField] private EnemyHealth _enemyHealth;

        [Header("Enemy Display")]
        [SerializeField] private SpriteRenderer _enemyRenderer;

        [Header("Player Display")]
        [Tooltip("The player's shared character visual (idle + sing poses). Also used by the map marker.")]
        [SerializeField] private RhythmRogue.Data.CharacterVisualConfig _playerVisual;
        [Tooltip("Where the player stands in the scene. If empty, a position mirrored from the enemy " +
                 "across the camera is used, so the player still appears without setup.")]
        [SerializeField] private Transform _playerAnchor;

        [Header("Background")]
        [Tooltip("Used when the run's area has no battle background, e.g. when BattleScene is played directly.")]
        [SerializeField] private BattleBackgroundTheme _defaultBackground;

        [Header("Camera")]
        [Tooltip("Zooms toward whoever is singing. Optional: without it the view stays still.")]
        [SerializeField] private BattleCamera _battleCamera;

        [Header("UI")]
        [SerializeField] private BattleUI _battleUI;
        [SerializeField] private PauseMenu _pauseMenu;

        private StateMachine<BattlePhase> _fsm;
        private Conductor _conductor;
        private PlayerHealth _playerHealth;
        private EnemyData _currentEnemy;
        private ChartProvider.ChartResult _chart;
        private float _phaseTimer;
        private bool _battleEnded;
        private bool _isElite;
        private bool _isBoss;
        private PlayerCharacter _playerCharacter;
        private DifficultyContext _difficulty;
        private bool _completeFired;
        private bool _continuePrompted;
        private EnemyModifierRunner _modifiers;
        private BattleContext _modifierContext;
        private BattleAnnouncer _announcer;
        private BossHud _bossHud;
        private BossMeterTracker _bossMeter;
        private AchievementFightTracker _achievementTracker;

        public static BattleStats LastBattleStats { get; private set; }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private const string DevShortFightsKey = "dev.battle.shortFights";
        private const float DevShortFightKillAt = 0.1f;
        private static int _devShortFightsCache = -1;

        /// <summary>
        /// Dev cheat (F9 panel): size enemy HP so the reference player kills at about 10% of the
        /// song. Saved in PlayerPrefs like the boss-only map, and every fight logs a warning while on.
        /// </summary>
        public static bool DevShortFights
        {
            get
            {
                if (_devShortFightsCache < 0) _devShortFightsCache = PlayerPrefs.GetInt(DevShortFightsKey, 0);
                return _devShortFightsCache != 0;
            }
            set
            {
                _devShortFightsCache = value ? 1 : 0;
                PlayerPrefs.SetInt(DevShortFightsKey, _devShortFightsCache);
                PlayerPrefs.Save();
            }
        }
#endif
        public BattlePhase CurrentPhase => _fsm != null && _fsm.IsRunning ? _fsm.CurrentStateKey : BattlePhase.Intro;
        public bool IsPaused => _conductor != null && _conductor.IsPaused;
        public EnemyData CurrentEnemy => _currentEnemy;
        public bool IsElite => _isElite;
        public bool IsBoss => _isBoss;
        public event System.Action<bool> OnBattleCompleted;

        private void Awake()
        {
            _conductor = Conductor.Instance;
            _playerHealth = PlayerHealth.Instance;

            // Fade out the map ambient before the conductor's song takes over. The fade
            // begins immediately so by the time the intro delay elapses, the room is quiet
            // and the chart audio enters cleanly without a music clash.
            MusicManager.Instance.Stop();

            _currentEnemy = (_runState?.DevEnemyOverride) ?? (_runState?.SelectedNode?.EnemyData) ?? _defaultEnemy;
            _isElite = _runState?.SelectedNode?.Type == NodeType.Elite;
            // Boss-ness comes from the node type (authoritative), not the enemy's HP. The
            // EnemyData.IsBoss (maxHP >= 250) heuristic is only a defensive fallback, so a
            // boss whose HP is tuned below 250 is still labelled correctly.
            _isBoss = _runState?.SelectedNode?.Type == NodeType.Boss
                      || (_currentEnemy != null && _currentEnemy.IsBoss);

            if (_currentEnemy == null)
            {
                GameLog.Error("[BattleManager] No enemy data! Assign a default in Inspector.");
                return;
            }

            ISeededRandom rng = GetChartRng();

            // Build the difficulty context once: which area, how deep the node sits, the run's
            // forgiveness tier, and whether this is the boss. Chart difficulty and enemy HP both
            // derive from this via DifficultyCurve, so a fight's intensity follows its slot in the
            // run rather than being baked into the enemy. With no node/area (a direct battle-scene
            // launch) this defaults to the enemy's own fallback values.
            _difficulty = new DifficultyContext(
                _runState != null ? _runState.CurrentArea : null,
                _runState != null ? _runState.SelectedNodeDepthT() : 0f,
                _runState != null ? _runState.Tier : DifficultyTier.Normal,
                _isBoss);

            _chart = _chartProvider.Resolve(_currentEnemy, _isElite, rng, _runState?.SelectedChart, _difficulty);

            if (!_chart.Success)
                GameLog.Error("[BattleManager] Chart resolution failed.");

            SetupFSM();
        }

        private void Start()
        {
            InitializeBattle();

            // Relic bar on its own overlay canvas, so held relics stay visible during the fight.
            // Self-contained; shows nothing when the player holds no relics.
            if (_runState != null) RhythmRogue.UI.RelicBar.Create(_runState);

            _fsm.Start(BattlePhase.Intro);
        }

        private void OnEnable()
        {
            if (_inputHandler != null)
            {
                _inputHandler.OnLanePressed += OnReceptorPress;
                _inputHandler.OnLaneReleased += OnReceptorRelease;
            }
            if (_pauseMenu != null)
            {
                _pauseMenu.OnResumeRequested += ResumeBattle;
                _pauseMenu.OnQuitRequested += QuitToMenu;
            }
        }

        private void OnDisable()
        {
            if (_inputHandler != null)
            {
                _inputHandler.OnLanePressed -= OnReceptorPress;
                _inputHandler.OnLaneReleased -= OnReceptorRelease;
            }
            if (_pauseMenu != null)
            {
                _pauseMenu.OnResumeRequested -= ResumeBattle;
                _pauseMenu.OnQuitRequested -= QuitToMenu;
            }
        }

        private void Update()
        {
            _fsm.Update();
            HandlePauseInput();
        }

        private void OnReceptorPress(int lane) => _highway.SetReceptorPressed(lane, true);
        private void OnReceptorRelease(int lane) => _highway.SetReceptorPressed(lane, false);

        private void InitializeBattle()
        {
            int enemyHP = ComputeEnemyHP();

            _enemyHealth.InitForBattle(enemyHP);
            _enemyHealth.Health.OnDeath += OnEnemyDied;
            _playerHealth.Health.OnDeath += OnPlayerDied;

            if (_enemyRenderer != null && _currentEnemy.sprite != null)
            {
                _enemyRenderer.sprite = _currentEnemy.sprite;
                PlaceEnemy(CurrentBackground(), _currentEnemy.sprite);

                // Put the enemy on the shared character system: it sings its own notes (leaning and
                // popping on each enemy note via EnemyHighway.OnAutoHit) and idles on the beat, all by
                // posing its existing sprite. Supersedes BeatBob, which no longer goes on the enemy.
                EnemyCharacterFactory.Attach(_enemyRenderer, _currentEnemy.sprite, _currentEnemy.visual, _conductor,
                                             _enemyHighway, _currentEnemy.flipSprite);
            }

            SpawnPlayerCharacter();
            BattleBackground background = SpawnBackground();
            BattleSpotLight.Attach(background, CurrentBackground(), _currentEnemy, _enemyRenderer);
            if (_battleCamera != null)
                _battleCamera.Setup(_conductor, _enemyHighway, _highway, background != null ? background.transform : null,
                                    _enemyRenderer, _playerCharacter);

            if (_chart.IsLegacy)
            {
                _highway.LoadChart(_chart.LegacyChart);

                // Authored charts may carry enemy notes (an "enemyNotes" array in the JSON). Feed
                // them to the enemy highway so the guard has something real to block, just like a
                // procedural fight. Charts without them (most) load nothing here.
                if (_enemyHighway != null && _chart.LegacyChart != null && _chart.LegacyChart.EnemyNoteCount > 0)
                {
                    var enemyStamped = new System.Collections.Generic.List<StampedNote>(_chart.LegacyChart.EnemyNoteCount);
                    var en = _chart.LegacyChart.EnemyNotes;
                    for (int i = 0; i < en.Count; i++)
                        enemyStamped.Add(new StampedNote(en[i].Lane, en[i].BeatPosition, en[i].HoldDuration));
                    _enemyHighway.LoadNotes(enemyStamped);
                }
            }
            else if (_chart.BattleChart != null)
            {
                _highway.LoadNotes(_chart.BattleChart.AllPlayerNotes);
                if (_enemyHighway != null)
                    _enemyHighway.LoadNotes(_chart.BattleChart.AllEnemyNotes);
            }

            _damagePipeline.SetEnemyHealth(_enemyHealth);
            _comboSystem.ResetAll();
            _accuracyTracker.Reset();

            RelicModifiers mods = RelicEffectAggregator.Aggregate(_runState?.ActiveRelics);
            _judgmentSystem.ApplyRelicModifiers(mods.BonusPerfectWindowMs);
            _judgmentSystem.ApplyTier(_difficulty.Tier);
            _comboSystem.ApplyRelicModifiers(mods.ComboRateBoost, mods.ComboCapBoost);
            _damagePipeline.ApplyRelicModifiers(mods.BonusPerfectDamage, mods.MissDamageReduction, mods.MissShieldCharges);
            _damagePipeline.SetRelicDamageMultiplier(mods.DamageMultiplier);
            _highway.SetGhostFade(mods.GhostFadeStart, mods.GhostFadeEnd);

            if (_relicEffectHandler != null)
                _relicEffectHandler.Initialize(mods);
            if (_scratchHandler != null)
                _scratchHandler.Initialize(mods);
            if (_activeRelicSlot != null)
                _activeRelicSlot.Initialize(mods, _runState);

            if (mods.HasAnyEffect)
                GameLog.Info($"[BattleManager] Relic modifiers active: {mods}");

            // Enemy modifiers (counter-attack, last stand, ...). Clone the enemy's authored list for
            // this fight and start them. The runner drives their hooks at each point below; the
            // context is the only surface they touch. Built only when the enemy actually has any,
            // so a plain fight carries zero overhead.
            _modifiers = new EnemyModifierRunner(_currentEnemy.modifiers);
            BossMeter meterConfig = _currentEnemy.bossMeter;
            if (_modifiers.HasAny || meterConfig != null)
            {
                // Announcement overlay, built only when a modifier could actually need it. It is
                // self-contained and dies with the scene.
                _announcer = BattleAnnouncer.Create();

                // Boss meter and status line under the HP bar. The HUD only builds once something is shown.
                _bossHud = BossHud.Create();
                if (meterConfig != null) _bossMeter = new BossMeterTracker(meterConfig, _bossHud);

                // If any modifier declares a chart escalation, assemble the denser chart NOW, while
                // the fight is still in Intro. Assembling scans every marker in the beat map, so
                // doing it on demand mid-song would hitch exactly when timing matters most. Built
                // once, held ready, swapped instantly.
                BattleChart escalatedChart = PrepareEscalatedChart(_modifiers.MaxChartEscalation);

                _modifierContext = new BattleContext(
                    _conductor, _enemyHealth, _enemyHighway, _playerHealth, _difficulty, GetModifierRng(), _isBoss,
                    _announcer, _highway, escalatedChart, _currentEnemy.songBeatMap,
                    _runState, _damagePipeline, _bossMeter, _bossHud,
                    _chart.BattleChart != null ? _chart.BattleChart.TotalBeats : 0f);
                _modifiers.BattleStart(_modifierContext);

                // Player judgments move the boss meter and reach modifiers (e.g. a tax on misses).
                _judgmentSystem.OnJudgment += OnPlayerJudged;
            }

            // Watches this fight for achievement moments and reports them when it ends.
            SongBeatMap beatMap = _currentEnemy.songBeatMap;
            _achievementTracker = new AchievementFightTracker(_judgmentSystem, _damagePipeline, _conductor,
                beatMap != null ? beatMap.sections : null, _modifierContext);

            string eliteTag = _isElite ? " [ELITE]" : "";
            if (_chart.IsLegacy)
                GameLog.Info($"[BattleManager] Initialized (legacy){eliteTag}: {_currentEnemy.enemyName} ({enemyHP} HP) at {_chart.EffectiveBPM} BPM");
            else
                GameLog.Info($"[BattleManager] Initialized ({_chart.Mode}){eliteTag}: {_currentEnemy.enemyName} ({enemyHP} HP) at {_chart.EffectiveBPM} BPM, {_chart.BattleChart.PlayerNoteCount}P + {_chart.BattleChart.EnemyNoteCount}E notes");
        }

        private void OnPlayerJudged(JudgmentResult result)
        {
            if (_battleEnded || _modifierContext == null) return;
            var judgment = new ModifierJudgment((int)result.Judgment, result.Lane);
            _bossMeter?.Apply(judgment.Grade);
            _modifiers.PlayerJudged(_modifierContext, judgment);
        }

        /// <summary>Dev console: set the boss meter (0 to 1). False when this fight has no meter.</summary>
        public bool DevSetBossMeter(float value)
        {
            if (_bossMeter == null) return false;
            _bossMeter.Set(value);
            return true;
        }

        /// <summary>
        /// Enemy HP for this fight. From the song when possible: HP so a reference player kills the
        /// enemy at the config's point in the song (see EnemyHPCalculator). Falls back to the Area's
        /// numbers (DifficultyCurve) for authored charts or when sizing from the song is off.
        /// </summary>
        private int ComputeEnemyHP()
        {
            if (_hpConfig == null) _hpConfig = Resources.Load<EnemyHPConfig>("Configs/DefaultEnemyHP");

            bool fromSong = _hpConfig != null && _hpConfig.sizeHPFromSong && !_chart.IsLegacy
                            && _chart.BattleChart != null && _chart.BattleChart.TotalBeats > 0f;
            if (!fromSong) return DifficultyCurve.EnemyHP(_difficulty, _currentEnemy, _isElite, _eliteConfig);

            float bonusHP = 0f;
            if (_currentEnemy.modifiers != null)
                foreach (EnemyModifier m in _currentEnemy.modifiers)
                    if (m != null) bonusHP += m.BonusHPFraction(_isBoss);

            float killAt = _hpConfig.killAtSongFraction;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (DevShortFights)
            {
                killAt = DevShortFightKillAt;
                GameLog.Warn("[BattleManager] DEV short fights is on (F9 panel): enemy HP sized for a kill at ~10% of the song.");
            }
#endif

            int hp = EnemyHPCalculator.FromChart(_chart.BattleChart, _hpConfig, killAt,
                _damagePipeline != null ? _damagePipeline.Config : null,
                _comboSystem != null ? _comboSystem.Config : null,
                _holdTracker != null ? _holdTracker.TickIntervalBeats : 0.25f,
                bonusHP, _currentEnemy.hpFlavor);

            GameLog.Info($"[BattleManager] HP {hp} from the song: a {_hpConfig.hitRate:P0} player kills at " +
                         $"{killAt:P0} (hpFlavor {_currentEnemy.hpFlavor}, revive +{bonusHP:P0}).");
            return hp;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Dev cheat: re-size the current enemy's HP (after toggling short fights), keeping the share of HP it has left.</summary>
        public void DevResizeEnemyHP()
        {
            if (_battleEnded || _enemyHealth == null || _enemyHealth.Health == null || !_enemyHealth.IsAlive) return;
            float left = _enemyHealth.HPPercent;
            int max = ComputeEnemyHP();
            _enemyHealth.Health.SetMaxHP(max);
            _enemyHealth.Health.SetCurrentHP(Mathf.Max(1, Mathf.RoundToInt(max * left)));
        }
#endif

        /// <summary>
        /// Build the denser chart a modifier may later swap to, or null when none asked. Only the
        /// procedural beat-map path can escalate: an authored chart is hand-made and
        /// has no second version, and the highway refuses to splice one.
        /// </summary>
        private BattleChart PrepareEscalatedChart(float escalation)
        {
            if (escalation <= 0f) return null;

            if (_chart.IsLegacy)
            {
                GameLog.Warn("[BattleManager] A modifier asked to escalate the chart, but this fight " +
                             "runs an authored chart. Escalation is skipped for this battle.");
                return null;
            }

            ChartProvider.ChartResult escalated =
                _chartProvider.ResolveEscalated(_currentEnemy, _isElite, GetChartRng(), _difficulty, escalation);

            if (!escalated.Success || escalated.BattleChart == null)
            {
                GameLog.Warn("[BattleManager] Escalated chart could not be assembled; the fight will " +
                             "keep its opening chart throughout.");
                return null;
            }

            GameLog.Info($"[BattleManager] Escalated chart ready: " +
                         $"{_chart.BattleChart.PlayerNoteCount} -> {escalated.BattleChart.PlayerNoteCount} player notes.");
            return escalated.BattleChart;
        }

        private void SpawnPlayerCharacter()
        {
            if (_playerVisual == null)
            {
                GameLog.Warn("[BattleManager] No player visual assigned; the player has no on-screen presence this battle.");
                return;
            }

            // The area's background decides where the player stands; the scene anchor and the
            // mirrored enemy position are only used when it doesn't.
            BattleBackgroundTheme theme = CurrentBackground();
            if (theme != null && theme.HasPlayerFeet)
            {
                Vector3 feet = BattleBackground.ScreenPixelToWorld(theme.playerFeet);
                _playerCharacter = PlayerCharacterFactory.Create(_playerVisual, null, feet, _inputHandler, _conductor);
                return;
            }

            if (_playerAnchor == null)
                GameLog.Warn("[BattleManager] No player position on the background and no PlayerAnchor; " +
                             "standing the player opposite the enemy.");
            Vector3 fallback = ComputePlayerFallbackPosition();
            _playerCharacter = PlayerCharacterFactory.Create(_playerVisual, _playerAnchor, fallback, _inputHandler, _conductor);
        }

        /// <summary>Draws the area's battle background, or the default one when the area has none.</summary>
        private BattleBackground SpawnBackground() => BattleBackground.Create(CurrentBackground(), _conductor);

        /// <summary>
        /// Stands the enemy on the background's enemy spot, if it has one. Uses the sprite's pivot so the
        /// bottom-centre of the sprite lands on the spot, whatever pivot the art was imported with. Runs
        /// before the animator is attached, since the animator poses around this position.
        /// </summary>
        private void PlaceEnemy(BattleBackgroundTheme theme, Sprite sprite)
        {
            if (theme == null || !theme.HasEnemyFeet || sprite == null) return;
            Vector3 feet = BattleBackground.ScreenPixelToWorld(theme.enemyFeet);
            Vector2 pivotFromFeet = new Vector2(sprite.pivot.x - sprite.rect.width * 0.5f, sprite.pivot.y) / sprite.pixelsPerUnit;
            _enemyRenderer.transform.position = new Vector3(feet.x + pivotFromFeet.x, feet.y + pivotFromFeet.y,
                                                            _enemyRenderer.transform.position.z);
        }

        /// <summary>The current area's battle background, or the default one when the area has none.</summary>
        private BattleBackgroundTheme CurrentBackground()
        {
            Area area = _runState != null ? _runState.CurrentArea : null;
            return area != null && area.battleBackground != null ? area.battleBackground : _defaultBackground;
        }

        // Fallback player position when neither the background nor a PlayerAnchor sets one: mirror
        // the enemy across the battle camera's X so the player lands opposite the enemy (FNF-style
        // facing), with his feet on the same line as the enemy's.
        private Vector3 ComputePlayerFallbackPosition()
        {
            if (_enemyRenderer == null) return new Vector3(3f, -1f, 0f);
            Vector3 e = _enemyRenderer.transform.position;
            float feetY = _enemyRenderer.sprite != null ? _enemyRenderer.bounds.min.y : e.y;
            float camX = Camera.main != null ? Camera.main.transform.position.x : 0f;
            return new Vector3(2f * camX - e.x, feetY, e.z);
        }

        private ISeededRandom GetChartRng()
        {
            if (_runState?.RunSeed != null)
                return _runState.RunSeed.GetRandom(RandomDomain.Charts, _runState.SelectedNode?.Id ?? 0);

            GameLog.Warn("[BattleManager] No RunSeed available, using fallback seed 42.");
            return new SeededRandom(42);
        }

        // A deterministic random stream for enemy modifiers, kept separate from the chart stream so
        // the two never draw from the same sequence (which would make either depend on the other).
        // Same seed and node reproduce the same modifier behaviour. The sub-id is the node id mixed
        // with a constant so it cannot collide with the chart stream's node-id sub-id.
        private ISeededRandom GetModifierRng()
        {
            if (_runState?.RunSeed != null)
                return _runState.RunSeed.GetRandom(RandomDomain.Charts, (_runState.SelectedNode?.Id ?? 0) ^ 0x4D4F44);
            return new SeededRandom(1337);
        }

        /// <summary>
        /// The seeded stream for this fight's Encore token roll. Keyed by wins so far (unique per fight in a run) and
        /// mixed with a constant so it never shares a stream with the reward picks.
        /// </summary>
        private ISeededRandom GetEncoreRng()
        {
            if (_runState?.RunSeed != null)
                return _runState.RunSeed.GetRandom(RandomDomain.Rewards, _runState.BattlesWon ^ 0x454E43);
            return new SeededRandom(System.Environment.TickCount);
        }

        private void SetupFSM()
        {
            _fsm = new StateMachine<BattlePhase>();

            _fsm.AddState(new LambdaState<BattlePhase>(
                BattlePhase.Intro,
                enter: _ =>
                {
                    _phaseTimer = _introDelay;
                    _battleEnded = false;

                    string eliteTag = _isElite ? " [ELITE]" : "";
                    GameLog.Info($"[BattleManager] INTRO{eliteTag} - {_currentEnemy.enemyName} appears!");
                },
                update: () =>
                {
                    _phaseTimer -= Time.deltaTime;
                    if (_phaseTimer <= 0f)
                        _fsm.TransitionTo(BattlePhase.Playing);
                }
            ));

            _fsm.AddState(new LambdaState<BattlePhase>(
                BattlePhase.Playing,
                enter: _ =>
                {
                    _conductor.OnSongFinished += OnSongEnded;
                    // Song starts immediately. The opening runway comes from the chart's own
                    // note-free lead-in (see PatternAssembler / ChartProvider), so the music plays
                    // from the first frame while the opening notes scroll in over the intro bars.
                    _conductor.Play(_chart.EffectiveBPM, _chart.AudioOffset);
                    GameLog.Info("[BattleManager] PLAYING - song started!");
                },
                update: () =>
                {
                    // Drive enemy modifiers each frame while the song plays (counter-attack
                    // scheduling, etc.). No-op when the enemy has none.
                    if (_modifierContext != null) _modifiers.Update(_modifierContext);
                    _achievementTracker?.Tick();
                },
                exit: _ =>
                {
                    _conductor.OnSongFinished -= OnSongEnded;
                    if (_conductor.IsPlaying) _conductor.Stop();
                    _highway.ClearAllNotes();
                    _holdTracker.ClearAll();
                    if (_enemyHighway != null) _enemyHighway.Clear();
                    if (_modifierContext != null) _modifiers.BattleEnd(_modifierContext);
                }
            ));

            _fsm.AddState(new LambdaState<BattlePhase>(
                BattlePhase.Won,
                enter: _ =>
                {
                    _phaseTimer = _endDelay;
                    CollectStats(true);
                    _battleUI?.ShowResult(true, LastBattleStats);
                    var audio = AudioManager.Instance;
                    if (audio != null) audio.Play(SfxId.Victory);
                    GameLog.Info("<color=green>[BattleManager] VICTORY!</color>");
                },
                update: UpdateResult
            ));

            _fsm.AddState(new LambdaState<BattlePhase>(
                BattlePhase.Lost,
                enter: _ =>
                {
                    _phaseTimer = _endDelay;
                    CollectStats(false);
                    _battleUI?.ShowResult(false, LastBattleStats);
                    var audio = AudioManager.Instance;
                    if (audio != null) audio.Play(SfxId.Defeat);
                    GameLog.Info("<color=red>[BattleManager] DEFEATED!</color>");
                },
                update: UpdateResult
            ));
        }

        private void HandlePauseInput()
        {
            // Read the pause key through the Input System. This project's Active Input
            // Handling is set to "Input System Only" (activeInputHandler: 2), so the legacy
            // UnityEngine.Input class is disabled and Input.GetKeyDown(Escape) never fires.
            // That was why Escape did nothing in battle: the legacy call was silently dead.
            // Gamepad Start also pauses, for controller play.
            if (!PausePressedThisFrame()) return;
            if (_fsm.CurrentStateKey != BattlePhase.Playing) return;

            if (_conductor.IsPaused) ResumeBattle();
            else PauseBattle();
        }

        private static bool PausePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;
            var gp = Gamepad.current;
            if (gp != null && gp.startButton.wasPressedThisFrame) return true;
            return false;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private void PauseBattle()
        {
            _conductor.Pause();
            if (_pauseMenu != null) _pauseMenu.Show();
            GameLog.Info("[BattleManager] PAUSED");
        }

        private void ResumeBattle()
        {
            if (_pauseMenu != null) _pauseMenu.Hide();
            _conductor.Resume();
            GameLog.Info("[BattleManager] RESUMED");
        }

        private void QuitToMenu()
        {
            if (_pauseMenu != null) _pauseMenu.Hide();
            _conductor.Resume();
            _conductor.Stop();
            GameLog.Info("[BattleManager] Quit to menu.");

            var tm = SceneTransitionManager.Instance;
            if (tm != null) tm.GoTo("MainMenuScene");
            else UnityEngine.SceneManagement.SceneManager.LoadScene(SceneTransitionManager.MAIN_MENU_SCENE);
        }

        private void OnEnemyDied()
        {
            if (_battleEnded) return;
            // Give modifiers (e.g. a last stand) the chance to refuse this death and keep the enemy
            // alive. If one consumes it, the fight continues instead of ending.
            if (_modifierContext != null && _modifiers.NotifyEnemyWouldDie(_modifierContext)) return;
            LogKillTiming();
            EndBattle(true);
        }
        private void OnPlayerDied() { if (!_battleEnded) EndBattle(false); }

        // Dev aid for HP tuning: reports how far into the song the enemy died, to check the HP sizing
        // in EnemyHPConfig against real play.
        private void LogKillTiming()
        {
            if (_conductor == null || _chart.IsLegacy || _chart.BattleChart == null) return;
            float pos = _conductor.SongPositionInBeats;
            float total = _chart.BattleChart.TotalBeats;
            string pct = total > 0f ? $"{Mathf.RoundToInt(100f * pos / total)}%" : "n/a";
            GameLog.Info($"[BattleManager] Enemy down at beat {pos:F0}/{total:F0} ({pct} of song), maxHP {_enemyHealth.MaxHP}. Target {(_hpConfig != null ? _hpConfig.killAtSongFraction : 0.85f):P0} for the reference player.");
        }

        private void OnSongEnded()
        {
            if (_battleEnded) return;
            if (_enemyHealth.IsAlive)
            {
                GameLog.Info("[BattleManager] Song ended - enemy survived!");
                EndBattle(false);
            }
        }

        private void EndBattle(bool victory)
        {
            _battleEnded = true;
            _achievementTracker?.Finish(victory, _isBoss, _isElite, _accuracyTracker.MissCount, _comboSystem.MaxCombo, _runState);
            _fsm.TransitionTo(victory ? BattlePhase.Won : BattlePhase.Lost);
        }

        /// <summary>
        /// Result panel tick (Won and Lost): after the minimum display time, show the continue prompt
        /// and leave the battle on the first key, button or click.
        /// </summary>
        private void UpdateResult()
        {
            _phaseTimer -= Time.deltaTime;
            if (_phaseTimer > 0f) return;
            if (!_continuePrompted)
            {
                _continuePrompted = true;
                _battleUI?.ShowContinuePrompt();
            }
            if (ContinuePressed()) OnBattleComplete();
        }

        /// <summary>True on the frame any key, the gamepad's south or start button, or the left mouse button is pressed.</summary>
        private static bool ContinuePressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) return true;
            var pad = Gamepad.current;
            if (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)) return true;
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
        }

        /// <summary>
        /// The Beats for a win and the part of it that came from the grade. The grade's bonus share
        /// replaces raw accuracy in the economy's performance bonus. Relic multipliers apply to both.
        /// </summary>
        private (int total, int gradeBonus) ComputeBeats(Grade grade)
        {
            EconomyConfig config = _runState != null ? _runState.Economy : null;
            if (config == null) return (0, 0);

            var kind = _isBoss ? EconomyService.EncounterKind.Boss
                     : _isElite ? EconomyService.EncounterKind.Elite
                     : EconomyService.EncounterKind.Normal;
            float relicMult = RelicEffectAggregator.Aggregate(_runState.ActiveRelics).CurrencyMultiplier;

            int total = EconomyService.ComputeAward(config, kind, GradeCalculator.BonusShare(grade), relicMult);
            int withoutGrade = EconomyService.ComputeAward(config, kind, 0f, relicMult);
            return (total, Mathf.Max(0, total - withoutGrade));
        }

        private void CollectStats(bool victory)
        {
            GradeResult grade = _accuracyTracker.Result;
            (int beats, int gradeBonus) = victory ? ComputeBeats(grade.Grade) : (0, 0);

            LastBattleStats = new BattleStats
            {
                Victory = victory,
                PlayerHPRemaining = _playerHealth.CurrentHP,
                EnemyHPRemaining = _enemyHealth.CurrentHP,
                MaxCombo = _comboSystem.MaxCombo,
                ComboResets = _comboSystem.TotalResets,
                Accuracy = _accuracyTracker.Accuracy,
                TotalNotes = _accuracyTracker.TotalNotes,
                NotesHit = _accuracyTracker.PerfectCount + _accuracyTracker.GoodCount + _accuracyTracker.BadCount,
                EnemyName = _currentEnemy.enemyName,
                WasBoss = _isBoss,
                Grade = grade.Grade,
                Tag = grade.Tag,
                PerfectCount = _accuracyTracker.PerfectCount,
                GoodCount = _accuracyTracker.GoodCount,
                BadCount = _accuracyTracker.BadCount,
                MissCount = _accuracyTracker.MissCount,
                AverageOffsetMs = _accuracyTracker.AverageSignedOffsetMs,
                BeatsAward = beats,
                BeatsGradeBonus = gradeBonus,
                EarnedRelic = victory && GradeCalculator.EarnsRelic(grade.Tag, _isElite),
                HealAward = victory ? GradeCalculator.CleanPlayHeal(grade.Tag, _playerHealth.CurrentHP, _playerHealth.MaxHP) : 0,
                EncoreAward = victory ? GradeCalculator.EncoreDrop(grade.Tag, GetEncoreRng()) : 0
            };
        }

        private void OnBattleComplete()
        {
            // Won/Lost run their end countdown in Update, so this is reached every frame once the
            // timer hits zero (until the scene actually changes). Fire completion exactly once.
            if (_completeFired) return;
            _completeFired = true;

            if (_enemyHealth.Health != null) _enemyHealth.Health.OnDeath -= OnEnemyDied;
            _playerHealth.Health.OnDeath -= OnPlayerDied;
            GameLog.Info("[BattleManager] Battle complete - ready for scene transition.");
            OnBattleCompleted?.Invoke(LastBattleStats.Victory);
        }

        private void OnDestroy()
        {
            if (_enemyHealth != null && _enemyHealth.Health != null) _enemyHealth.Health.OnDeath -= OnEnemyDied;
            if (_playerHealth != null && _playerHealth.Health != null) _playerHealth.Health.OnDeath -= OnPlayerDied;
            if (_judgmentSystem != null) _judgmentSystem.OnJudgment -= OnPlayerJudged;
            _modifiers?.Dispose();
            _achievementTracker?.Dispose();
        }
    }
}
