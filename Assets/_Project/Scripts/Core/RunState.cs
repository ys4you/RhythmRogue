using System.Collections.Generic;
using UnityEngine;
using RhythmRogue.Data;
using RhythmRogue.Map;
using RhythmRogue.Util;
using RhythmRogue.Util.Random;
using RhythmRogue.Core.Audio;

namespace RhythmRogue.Core
{
    [CreateAssetMenu(fileName = "RunState", menuName = "RhythmRogue/RunState")]
    public class RunState : ScriptableObject
    {
        [Header("Run Config")]
        // Seed is per-run state, not config. Marked NonSerialized so the editor
        // doesn't carry the seed from one play session to the next, which would
        // make the first map of every session look identical.
        [System.NonSerialized] public string Seed;
        public int StartingHP = 100;

        [Tooltip("Economy tuning (currency name, awards, prices). If unassigned, loads Resources/Configs/DefaultEconomy.")]
        public EconomyConfig EconomyConfig;

        [Header("Runtime")]
        [System.NonSerialized] public bool IsRunActive;
        [System.NonSerialized] public int CurrentNodeId = -1;
        [System.NonSerialized] public int BattlesWon;
        [System.NonSerialized] public int TotalScore;
        [System.NonSerialized] public float BestAccuracy;
        [System.NonSerialized] public int MaxCombo;
        [System.NonSerialized] public bool WasVictory;

        [System.NonSerialized] public MapData MapData;
        [System.NonSerialized] public MapNode SelectedNode;

        /// <summary>Dev only: the next battle fights this enemy instead of the node's (set by the 'dummy' console command).</summary>
        [System.NonSerialized] public EnemyData DevEnemyOverride;
        [System.NonSerialized] public TextAsset SelectedChart;

        /// <summary>The Area the current map was generated from. Set by MapScreen. Drives the
        /// difficulty band and HP for battles in this area (see DifficultyCurve).</summary>
        [System.NonSerialized] public Area CurrentArea;

        /// <summary>Music for the map and the screens between fights in the current area.</summary>
        public MusicTrack MapMusic => CurrentArea != null ? CurrentArea.MapMusic : MusicTrack.MapShamanic;

        /// <summary>Optional area chosen at run start. When set, MapScreen builds the map from this
        /// instead of its own serialized default. Null for a normal run. Set by the launcher before
        /// StartNewRun, and by EnterNextArea when the run moves on; cleared by EndRun so the next run
        /// returns to the default area.</summary>
        [System.NonSerialized] public Area SelectedArea;

        /// <summary>How many times the run has moved on to a next area. 0 in the first area. Seeds each area's map.</summary>
        [System.NonSerialized] public int AreaIndex;

        /// <summary>True from a boss win that moves the run on until MapScreen has built the new area's map.</summary>
        [System.NonSerialized] public bool EnteringNextArea;

        /// <summary>Run-level forgiveness tier (chosen at run start). Defaults to Normal.</summary>
        [System.NonSerialized] public DifficultyTier Tier = DifficultyTier.Normal;
        [System.NonSerialized] public IRunSeed RunSeed;
        [System.NonSerialized] public List<RelicData> ActiveRelics = new();

        /// <summary>The area each owned relic was found in. Its icon keeps that area's colours (see RelicIcons).</summary>
        [System.NonSerialized] public Dictionary<RelicData, Area> RelicOrigins = new();

        /// <summary>The area <paramref name="relic"/> was found in, or the current area when that isn't known (e.g. added by a dev tool).</summary>
        public Area RelicArea(RelicData relic) =>
            relic != null && RelicOrigins != null && RelicOrigins.TryGetValue(relic, out Area area) && area != null ? area : CurrentArea;

        [System.NonSerialized] public bool LastBattleWasElite;

        /// <summary>Relics bought in the shop this run. Read by achievements such as "win without buying anything".</summary>
        [System.NonSerialized] public int ShopPurchasesThisRun;

        // Run currency (working name 'Beats', configurable via EconomyConfig.CurrencyName).
        // NonSerialized so it doesn't persist across editor play sessions; reset each run.
        // Other systems should use AddCurrency / TrySpendCurrency rather than mutating directly.
        [System.NonSerialized] public int Currency;

        /// <summary>Fired whenever Currency changes (delta can be negative on spend). For HUD updates.</summary>
        public event System.Action<int, int> OnCurrencyChanged; // (newTotal, delta)

        /// <summary>Encore tokens held this run, spent to reroll a relic pick. Reset each run.</summary>
        [System.NonSerialized] public int EncoreTokens;

        /// <summary>Fired whenever EncoreTokens changes: (newTotal, delta).</summary>
        public event System.Action<int, int> OnEncoreTokensChanged;

        /// <summary>
        /// Resolved economy config (Inspector reference if set, else Resources fallback).
        /// Exposed so battle/reward/shop systems share one source of economy truth.
        /// </summary>
        public EconomyConfig Economy => Data.EconomyConfig.Resolve(EconomyConfig);

        public void StartNewRun(string seed = null)
        {
            var encoder = new SeedEncoder();

            if (string.IsNullOrWhiteSpace(seed))
                Seed = encoder.GenerateCode();
            else
            {
                Seed = encoder.Normalize(seed);
                if (!encoder.IsValid(Seed)) { GameLog.Warn($"[RunState] Invalid seed '{seed}', generating random."); Seed = encoder.GenerateCode(); }
            }

            RunSeed = new RhythmRogue.Util.Random.RunSeed(Seed, encoder);
            IsRunActive = true;
            CurrentNodeId = -1;
            BattlesWon = 0; TotalScore = 0; BestAccuracy = 0f; MaxCombo = 0; WasVictory = false;
            MapData = null; SelectedNode = null; SelectedChart = null;
            ActiveRelics = new List<RelicData>();
            RelicOrigins = new Dictionary<RelicData, Area>();
            _activeCharges.Clear();
            LastBattleWasElite = false;
            ShopPurchasesThisRun = 0;
            AreaIndex = 0;
            EnteringNextArea = false;
            Currency = Economy != null ? Economy.StartingCurrency : 0;
            EncoreTokens = 0;

            GameLog.Info($"[RunState] New run started. Seed: {Seed} Currency: {Currency}");
        }

        /// <summary>
        /// Moves the run on to <paramref name="next"/> after a boss win. Relics, HP, currency and stats
        /// carry over; the map scene then builds the new area's map instead of starting a new run.
        /// </summary>
        public void EnterNextArea(Area next)
        {
            if (next == null) return;
            SelectedArea = next;
            CurrentArea = next;
            AreaIndex++;
            EnteringNextArea = true;
            MapData = null;
            SelectedNode = null;
            SelectedChart = null;
            CurrentNodeId = -1;
            LastBattleWasElite = false;
            GameLog.Info($"[RunState] Moving on to area {AreaIndex + 1}: {next.areaName}");
        }

        public void RecordBattleResult(bool won, int score, float accuracy, int maxCombo)
        {
            if (won) BattlesWon++;
            TotalScore += score;
            if (accuracy > BestAccuracy) BestAccuracy = accuracy;
            if (maxCombo > MaxCombo) MaxCombo = maxCombo;
        }

        public void CompleteSelectedNode()
        {
            if (MapData == null || SelectedNode == null) return;
            MapData.CompleteNode(SelectedNode);
            CurrentNodeId = SelectedNode.Id;
            SelectedNode = null;
            SelectedChart = null;
        }

        /// <summary>
        /// Normalized depth of the selected node within the current map: 0 at the opening layer,
        /// 1 at the boss layer. The difficulty curve uses this to ramp a fight by how deep it
        /// sits. Returns 0 if there is no map/selection (e.g. a direct battle-scene launch).
        /// </summary>
        public float SelectedNodeDepthT()
        {
            if (SelectedNode == null || MapData == null) return 0f;
            int layers = MapData.LayerCount;
            if (layers <= 1) return 0f;
            return Mathf.Clamp01(SelectedNode.Layer / (float)(layers - 1));
        }

        public void EndRun(bool victory)
        {
            WasVictory = victory;
            IsRunActive = false;
            // Drop any area override now the run is over, so the next StartNewRun uses the default
            // area. Cleared here rather than in StartNewRun: MapScreen re-runs StartNewRun on first
            // entry, and clearing there would wipe the override mid-run.
            SelectedArea = null;
            GameLog.Info($"[RunState] Run ended: {(victory ? "VICTORY" : "DEFEAT")} Battles:{BattlesWon} Score:{TotalScore} Currency:{Currency}");
        }

        /// <summary>The relic in the active slot, or null when the slot is empty.</summary>
        public RelicData SlottedActive => ActiveRelics?.Find(r => r != null && r.IsActive);

        // Hits charged per active relic this run. Kept after a swap, so dropping and retaking isn't a free refill.
        [System.NonSerialized] private Dictionary<RelicData, int> _activeCharges = new();

        /// <summary>The saved charge of an active relic. A relic not used yet this run is full.</summary>
        public int ActiveCharge(RelicData relic, int full) =>
            relic != null && _activeCharges.TryGetValue(relic, out int hits) ? UnityEngine.Mathf.Min(hits, full) : full;

        /// <summary>Save the charge of an active relic for the rest of the run.</summary>
        public void SetActiveCharge(RelicData relic, int hits)
        {
            if (relic != null) _activeCharges[relic] = hits;
        }

        /// <summary>
        /// Acquire a relic (reward pick or shop purchase): add it to the active relics, remember the area it
        /// was found in (its icon keeps that area's colours) and apply
        /// any one-time on-pickup effects (e.g. Max HP) through the given context. Centralizes
        /// pickup so reward and shop share one path. Null relics are ignored.
        /// </summary>
        public void AcquireRelic(RelicData relic, IRelicAcquireContext acquireContext)
        {
            if (relic == null) return;
            // There is one active slot, so a new active drops the old one back into the pool.
            if (relic.IsActive) ActiveRelics.RemoveAll(r => r != null && r.IsActive);
            ActiveRelics.Add(relic);
            RelicOrigins[relic] = CurrentArea;

            var effects = relic.Effects;
            if (effects != null && acquireContext != null)
            {
                for (int i = 0; i < effects.Count; i++)
                    effects[i]?.OnAcquired(acquireContext);
            }

            GameLog.Info($"[RunState] Acquired relic: {relic.relicName}");
        }

        /// <summary>Add currency (e.g. battle reward). Negative amounts are ignored; use TrySpendCurrency to spend.</summary>
        public void AddCurrency(int amount)
        {
            if (amount <= 0) return;
            Currency += amount;
            OnCurrencyChanged?.Invoke(Currency, amount);
            GameLog.Info($"[RunState] +{amount} currency (total {Currency}).");
        }

        /// <summary>
        /// Attempt to spend currency. Returns true and deducts if the player can afford it;
        /// returns false and changes nothing otherwise. Used by the shop (when built).
        /// </summary>
        public bool TrySpendCurrency(int amount)
        {
            if (amount <= 0) return true;
            if (Currency < amount) return false;
            Currency -= amount;
            OnCurrencyChanged?.Invoke(Currency, -amount);
            GameLog.Info($"[RunState] -{amount} currency (total {Currency}).");
            return true;
        }

        /// <summary>Add Encore tokens (a Clean Take drop, an event). Amounts of 0 or less are ignored.</summary>
        public void AddEncoreTokens(int amount)
        {
            if (amount <= 0) return;
            EncoreTokens += amount;
            OnEncoreTokensChanged?.Invoke(EncoreTokens, amount);
            GameLog.Info($"[RunState] +{amount} Encore token(s) (total {EncoreTokens}).");
        }

        /// <summary>Spend one Encore token. Returns false and changes nothing when the player has none.</summary>
        public bool TrySpendEncoreToken()
        {
            if (EncoreTokens <= 0) return false;
            EncoreTokens--;
            OnEncoreTokensChanged?.Invoke(EncoreTokens, -1);
            GameLog.Info($"[RunState] -1 Encore token (total {EncoreTokens}).");
            return true;
        }
    }
}
