#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using RhythmRogue.Util.Console;
using RhythmRogue.Core;
using RhythmRogue.Data;
using RhythmRogue.Battle;

namespace RhythmRogue.DevTools.Console
{
    /// <summary>
    /// Base for game console commands. Extends the Util ConsoleCommandBase (so it gets POSIX-style
    /// arg parsing and auto -h/--help) and carries the shared DevConsoleContext. Adding a command =
    /// new subclass declaring Name, Help, optional Options, and Run, plus one Register line in
    /// GameConsoleCommands.RegisterAll.
    /// </summary>
    public abstract class GameConsoleCommand : ConsoleCommandBase
    {
        protected readonly DevConsoleContext Ctx;
        protected GameConsoleCommand(DevConsoleContext ctx) { Ctx = ctx; }

        /// <summary>
        /// Reads an integer amount from --amount/-n if present, otherwise the first positional, so
        /// both "heal -n 50" and "heal 50" work. Returns false if neither is a valid integer.
        /// </summary>
        protected static bool TryAmount(ConsoleArgs a, out int value)
        {
            if (a.TryGetInt("amount", out value)) return true;
            if (a.Positionals.Count > 0 && int.TryParse(a.Positionals[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) return true;
            value = 0;
            return false;
        }
    }

    /// <summary>Prints run + battle state at a glance.</summary>
    public sealed class StateCommand : GameConsoleCommand
    {
        public StateCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "state";
        public override string Help => "print run + battle state (seed, beats, hp, relics)";
        public override IReadOnlyList<string> Aliases => new[] { "status" };

        protected override string Run(ConsoleArgs a)
        {
            var sb = new StringBuilder();
            var rs = Ctx.RunState;
            if (rs != null)
            {
                sb.Append($"seed {(string.IsNullOrEmpty(rs.Seed) ? "-" : rs.Seed)}  run {(rs.IsRunActive ? "active" : "idle")}\n");
                sb.Append($"beats {rs.Currency}  encore {rs.EncoreTokens}  relics {rs.ActiveRelics.Count}  battlesWon {rs.BattlesWon}");
            }
            else sb.Append("no RunState loaded");

            var ph = Ctx.Player;
            if (ph != null) sb.Append($"\nplayer HP {ph.CurrentHP}/{ph.MaxHP}");
            var en = Ctx.Enemy;
            if (en != null && en.Health != null) sb.Append($"\nenemy HP {en.CurrentHP}/{en.MaxHP}");
            return sb.ToString();
        }
    }

    /// <summary>Adds currency (negative spends it).</summary>
    public sealed class GiveCommand : GameConsoleCommand
    {
        public GiveCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "give";
        public override string Help => "add currency (negative spends)";
        public override IReadOnlyList<string> Aliases => new[] { "beats", "money" };
        public override IReadOnlyList<ConsoleOption> Options => new[]
        {
            ConsoleOption.Value('n', "amount", "amount of currency to add (negative spends)"),
        };

        protected override string Run(ConsoleArgs a)
        {
            var rs = Ctx.RunState;
            if (rs == null) return "no RunState loaded.";
            if (!TryAmount(a, out int n)) return "usage: give -n <amount>   (or: give <amount>)";

            if (n >= 0) { rs.AddCurrency(n); return $"+{n} beats (total {rs.Currency})."; }
            bool ok = rs.TrySpendCurrency(-n);
            return ok ? $"{n} beats (total {rs.Currency})." : $"cannot spend {-n}, only {rs.Currency} available.";
        }
    }

    /// <summary>Gives Encore tokens (negative takes them away). With no amount it prints the count.</summary>
    public sealed class EncoreCommand : GameConsoleCommand
    {
        public EncoreCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "encore";
        public override string Help => "add Encore tokens (negative removes); no amount prints the count";
        public override IReadOnlyList<ConsoleOption> Options => new[]
        {
            ConsoleOption.Value('n', "amount", "tokens to add (negative removes)"),
        };

        protected override string Run(ConsoleArgs a)
        {
            var rs = Ctx.RunState;
            if (rs == null) return "no RunState loaded.";
            if (TryAmount(a, out int n))
            {
                if (n >= 0) rs.AddEncoreTokens(n);
                else for (int i = 0; i < -n && rs.TrySpendEncoreToken(); i++) { }
            }
            return $"{rs.EncoreTokens} Encore token(s).";
        }
    }

    /// <summary>Heals the player; full heal if no amount given.</summary>
    public sealed class HealCommand : GameConsoleCommand
    {
        public HealCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "heal";
        public override string Help => "heal player (full if no amount)";
        public override IReadOnlyList<ConsoleOption> Options => new[]
        {
            ConsoleOption.Value('n', "amount", "HP to heal (default: full)"),
        };

        protected override string Run(ConsoleArgs a)
        {
            var ph = Ctx.Player;
            if (ph == null) return "no PlayerHealth (start a battle).";
            int amount = TryAmount(a, out int n) ? n : ph.MaxHP;
            ph.Heal(amount);
            return $"player {ph.CurrentHP}/{ph.MaxHP}.";
        }
    }

    /// <summary>Damages the player.</summary>
    public sealed class HurtCommand : GameConsoleCommand
    {
        public HurtCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "hurt";
        public override string Help => "damage player";
        public override IReadOnlyList<ConsoleOption> Options => new[]
        {
            ConsoleOption.Value('n', "amount", "damage to deal"),
        };

        protected override string Run(ConsoleArgs a)
        {
            var ph = Ctx.Player;
            if (ph == null) return "no PlayerHealth (start a battle).";
            if (!TryAmount(a, out int n)) return "usage: hurt -n <amount>";
            ph.TakeDamage(n);
            return $"player {ph.CurrentHP}/{ph.MaxHP}.";
        }
    }

    /// <summary>
    /// Kills the current enemy (instant win). "win &lt;grade&gt;" first fakes the fight's judgments so it ends
    /// with that grade: S+ all Perfect, S and A without misses (Clean Take), B, C and D with misses.
    /// </summary>
    public sealed class WinCommand : GameConsoleCommand
    {
        private const int FakeNotes = 20;

        public WinCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "win";
        public override string Help => "kill the current enemy; 'win A' ends it with that grade (S+, S, A, B, C, D)";

        protected override string Run(ConsoleArgs a)
        {
            var en = Ctx.Enemy;
            if (en == null || en.Health == null) return "no enemy (not in a battle).";

            string graded = "";
            if (a.Positionals.Count > 0)
            {
                if (!TryParseGrade(a.Positionals[0], out Grade grade)) return $"unknown grade '{a.Positionals[0]}'. Use S+, S, A, B, C or D.";
                var tracker = UnityEngine.Object.FindFirstObjectByType<AccuracyTracker>();
                if (tracker == null) return "no accuracy tracker in this scene.";
                if (!TryCountsFor(grade, out int p, out int g, out int m)) return $"no mix of {FakeNotes} notes lands on {GradeCalculator.Label(grade)} with the current GradeConfig.";
                tracker.DevSetCounts(p, g, 0, m);
                GradeResult r = tracker.Result;
                string tag = GradeCalculator.Label(r.Tag);
                graded = $" with {GradeCalculator.Label(r.Grade)} ({r.Accuracy * 100f:0.0}%{(tag.Length > 0 ? ", " + tag : "")}: {p} Perfect, {g} Good, {m} Miss)";
            }

            en.TakeDamage(en.CurrentHP);
            return $"enemy down{graded}.";
        }

        private static bool TryParseGrade(string text, out Grade grade)
        {
            switch (text.Trim().ToLowerInvariant())
            {
                case "s+": case "splus": case "s-plus": grade = Grade.SPlus; return true;
                case "s": grade = Grade.S; return true;
                case "a": grade = Grade.A; return true;
                case "b": grade = Grade.B; return true;
                case "c": grade = Grade.C; return true;
                case "d": grade = Grade.D; return true;
                default: grade = Grade.D; return false;
            }
        }

        // Finds counts out of FakeNotes that give the grade. S and A use Goods (no misses, so a Clean Take);
        // B, C and D use misses, like a real fight at that grade usually has.
        private static bool TryCountsFor(Grade grade, out int perfect, out int good, out int miss)
        {
            GradeConfig config = GradeConfig.LoadDefault();
            bool useMisses = grade <= Grade.B;
            for (int k = 0; k <= FakeNotes; k++)
            {
                perfect = FakeNotes - k;
                good = useMisses ? 0 : k;
                miss = useMisses ? k : 0;
                float acc = GradeCalculator.Accuracy(perfect, good, 0, miss, config);
                if (GradeCalculator.GradeFor(acc, perfect, FakeNotes, config) == grade) return true;
            }
            perfect = good = miss = 0;
            return false;
        }
    }

    /// <summary>Wins the current fight as if it were the area's boss, so the run moves on to the next area with the area transition.</summary>
    public sealed class NextAreaCommand : GameConsoleCommand
    {
        public NextAreaCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "nextarea";
        public override string Help => "win this fight as the area's boss and play the transition to the next area";

        protected override string Run(ConsoleArgs a)
        {
            var area = Ctx.RunState != null ? Ctx.RunState.CurrentArea : null;
            if (area == null || area.NextArea == null) return "this area has no next area (set Next Areas on its Area asset).";

            var handler = UnityEngine.Object.FindFirstObjectByType<BattleResultHandler>();
            var en = Ctx.Enemy;
            if (handler == null || en == null || en.Health == null) return "not in a battle.";

            handler.DevTreatAsBoss = true;
            en.TakeDamage(en.CurrentHP);
            return $"enemy down. Moving on to {area.NextArea.areaName} after the victory pause.";
        }
    }

    /// <summary>Opens the current area's shop from anywhere in a run, for testing. Leaving goes back to the map.</summary>
    public sealed class ShopCommand : GameConsoleCommand
    {
        public ShopCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "shop";
        public override string Help => "open the current area's shop from anywhere in a run (leaving goes back to the map)";

        protected override string Run(ConsoleArgs a)
        {
            var rs = Ctx.RunState;
            if (rs == null || !rs.IsRunActive) return "no run active (start a run first).";
            // Leaving the shop completes the selected node; let go of it so the node you came from stays open.
            rs.SelectedNode = null;
            rs.SelectedChart = null;

            var tm = SceneTransitionManager.Instance;
            if (tm != null) tm.GoToShop();
            else UnityEngine.SceneManagement.SceneManager.LoadScene(SceneTransitionManager.SHOP_SCENE);
            return $"opening the shop ({(rs.CurrentArea != null ? rs.CurrentArea.areaName : "no area")}).";
        }
    }

    /// <summary>Kills the player (instant loss).</summary>
    public sealed class LoseCommand : GameConsoleCommand
    {
        public LoseCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "lose";
        public override string Help => "kill the player";

        protected override string Run(ConsoleArgs a)
        {
            var ph = Ctx.Player;
            if (ph == null) return "no PlayerHealth (start a battle).";
            ph.TakeDamage(ph.CurrentHP);
            return "player down.";
        }
    }

    /// <summary>Gets or sets Time.timeScale.</summary>
    public sealed class TimeScaleCommand : GameConsoleCommand
    {
        public TimeScaleCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "time";
        public override string Help => "get or set Time.timeScale";
        public override IReadOnlyList<ConsoleOption> Options => new[]
        {
            ConsoleOption.Value('s', "scale", "new time scale, e.g. 0.5"),
        };

        protected override string Run(ConsoleArgs a)
        {
            bool has = a.TryGetFloat("scale", out float scale);
            if (!has && a.Positionals.Count > 0)
                has = float.TryParse(a.Positionals[0], NumberStyles.Float, CultureInfo.InvariantCulture, out scale);
            if (!has) return $"timeScale {Time.timeScale:F2}.";

            Time.timeScale = Mathf.Clamp(scale, 0f, 8f);
            return $"timeScale {Time.timeScale:F2}.";
        }
    }

    /// <summary>Sets the boss meter (e.g. the Mayor's Approval) in percent, to test each decree.</summary>
    public sealed class MeterCommand : GameConsoleCommand
    {
        public MeterCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "meter";
        public override string Help => "set the boss meter in percent, e.g. 'meter 80' (Mayor: under 35 Curfew, 35-75 Tax, over 75 No left!)";

        protected override string Run(ConsoleArgs a)
        {
            if (!TryAmount(a, out int percent)) return "usage: meter <0-100>";
            var battle = UnityEngine.Object.FindFirstObjectByType<BattleManager>();
            if (battle == null) return "not in a battle.";
            if (!battle.DevSetBossMeter(Mathf.Clamp01(percent / 100f))) return "this enemy has no boss meter.";
            return $"boss meter {Mathf.Clamp(percent, 0, 100)}%.";
        }
    }

    /// <summary>Makes every following battle fight the test dummy (an enemy with Holds Only Chart on), until 'dummy off'.</summary>
    public sealed class DummyCommand : GameConsoleCommand
    {
        public DummyCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "dummy";
        public override string Help => "fight the holds-only test dummy in every battle: dummy | dummy off";

        protected override string Run(ConsoleArgs a)
        {
            var rs = Ctx.RunState;
            if (rs == null) return "no RunState loaded.";
            if (a.Positionals.Count > 0 && a.Positionals[0].ToLowerInvariant() == "off")
            {
                rs.DevEnemyOverride = null;
                return "test dummy off. Battles use their map node's enemy again.";
            }

            EnemyData dummy = null;
            foreach (var e in DevAssets.FindAllScriptableObjects<EnemyData>())
                if (e != null && e.holdsOnlyChart) { dummy = e; break; }
            if (dummy == null) return "no enemy with 'Holds Only Chart' on found.";

            rs.DevEnemyOverride = dummy;
            return $"every battle now fights {dummy.enemyName} (holds only, no enemy notes). Pick any fight on the map. 'dummy off' to stop.";
        }
    }

    /// <summary>Owns / disowns / lists relics. Effects apply at the next battle start.</summary>
    public sealed class RelicCommand : GameConsoleCommand, IArgumentCompleter
    {
        public RelicCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "relic";
        public override string Help => "manage owned relics: list | add <name> | remove <name> | clear";

        protected override string Run(ConsoleArgs a)
        {
            var rs = Ctx.RunState;
            if (rs == null) return "no RunState loaded.";
            var pool = Ctx.RelicPool;
            var pos = a.Positionals;
            string sub = pos.Count > 0 ? pos[0].ToLowerInvariant() : "list";

            if (sub == "list")
            {
                if (pool == null) return "no RelicPool loaded.";
                var sb = new StringBuilder($"relics ({rs.ActiveRelics.Count} owned, effects apply next battle):");
                foreach (var r in pool.AllRelics)
                {
                    if (r == null) continue;
                    sb.Append('\n').Append(rs.ActiveRelics.Contains(r) ? "  [x] " : "  [ ] ").Append(r.relicName);
                }
                return sb.ToString();
            }

            if (sub == "clear") { rs.ActiveRelics.Clear(); return "all relics cleared."; }

            if (sub == "add" || sub == "remove")
            {
                if (pool == null) return "no RelicPool loaded.";
                if (pos.Count < 2) return $"usage: relic {sub} <name>";

                var nameBuilder = new StringBuilder();
                for (int i = 1; i < pos.Count; i++) { if (i > 1) nameBuilder.Append(' '); nameBuilder.Append(pos[i]); }
                string query = nameBuilder.ToString();

                RelicData match = FindRelic(pool, query);
                if (match == null) return $"no relic matching '{query}'. try 'relic list'.";

                bool owned = rs.ActiveRelics.Contains(match);
                if (sub == "add")
                {
                    if (owned) return $"{match.relicName} already owned.";
                    rs.ActiveRelics.Add(match);
                    return $"added {match.relicName} (effect applies next battle).";
                }
                if (!owned) return $"{match.relicName} not owned.";
                rs.ActiveRelics.Remove(match);
                return $"removed {match.relicName}.";
            }

            return Usage();
        }

        // Tab-completion: subcommands first, then relic names for add/remove.
        public IEnumerable<string> CompleteArguments(string[] priorArgs, string partial)
        {
            if (priorArgs == null || priorArgs.Length == 0)
                return new[] { "list", "add", "remove", "clear" };

            string sub = priorArgs[0].ToLowerInvariant();
            if ((sub == "add" || sub == "remove") && Ctx.RelicPool != null)
            {
                var names = new List<string>();
                foreach (var r in Ctx.RelicPool.AllRelics)
                    if (r != null && !string.IsNullOrEmpty(r.relicName)) names.Add(r.relicName);
                return names;
            }
            return System.Array.Empty<string>();
        }

        // Exact (case-insensitive) name wins; otherwise the first partial match.
        private static RelicData FindRelic(RelicPool pool, string query)
        {
            RelicData partial = null;
            foreach (var r in pool.AllRelics)
            {
                if (r == null || string.IsNullOrEmpty(r.relicName)) continue;
                if (string.Equals(r.relicName, query, System.StringComparison.OrdinalIgnoreCase)) return r;
                if (partial == null && r.relicName.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0) partial = r;
            }
            return partial;
        }
    }

    /// <summary>Lists, grants or resets permanent unlocks. Every change is saved to the profile right away.</summary>
    public sealed class UnlockCommand : GameConsoleCommand, IArgumentCompleter
    {
        public UnlockCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "unlock";
        public override string Help => "permanent unlocks: list | <id> | all | reset";
        public override IReadOnlyList<string> Aliases => new[] { "unlocks" };

        protected override string Run(ConsoleArgs a)
        {
            List<IUnlockable> lockable = LockableItems();
            UnlockService service = UnlockService.Instance;
            string arg = a.Positionals.Count > 0 ? a.Positionals[0] : "list";

            switch (arg.ToLowerInvariant())
            {
                case "list":
                    return Describe(lockable, service);
                case "all":
                    return $"unlocked {service.UnlockMany(lockable)} item(s).";
                case "reset":
                    service.ResetAll();
                    return "all unlocks reset.";
            }

            foreach (var item in lockable)
            {
                if (!string.Equals(item.UnlockId, arg, System.StringComparison.OrdinalIgnoreCase)) continue;
                return service.Unlock(item) ? $"unlocked {item.UnlockId}." : $"{item.UnlockId} is already unlocked.";
            }
            return $"no locked item with id '{arg}'. try 'unlock list'.";
        }

        // Tab-completion: subcommands plus every lockable id.
        public IEnumerable<string> CompleteArguments(string[] priorArgs, string partial)
        {
            if (priorArgs != null && priorArgs.Length > 0) return System.Array.Empty<string>();

            var options = new List<string> { "list", "all", "reset" };
            foreach (var item in LockableItems()) options.Add(item.UnlockId);
            return options;
        }

        private static string Describe(List<IUnlockable> lockable, UnlockService service)
        {
            if (lockable.Count == 0) return "nothing starts locked. tick Starts Locked on a relic or event first.";

            var sb = new StringBuilder($"lockable content ({lockable.Count}):");
            foreach (var item in lockable)
                sb.Append('\n').Append(service.IsUnlocked(item) ? "  [x] " : "  [ ] ").Append(item.UnlockId);
            return sb.ToString();
        }

        // Every relic, event and achievement reward that starts locked and has an id.
        private List<IUnlockable> LockableItems()
        {
            var result = new List<IUnlockable>();
            if (Ctx.RelicPool != null) AddLockable(Ctx.RelicPool.AllRelics, result);
            foreach (var pool in Ctx.EventPools) AddLockable(pool.AllEvents, result);

            // Achievement rewards that live outside the pools, such as the Hard difficulty flag.
            foreach (var ach in AchievementService.Instance.All)
            {
                IUnlockable reward = ach != null ? ach.Reward : null;
                if (reward == null || !reward.StartsLocked || string.IsNullOrEmpty(reward.UnlockId)) continue;
                if (!result.Exists(x => x.UnlockId == reward.UnlockId)) result.Add(reward);
            }
            return result;
        }

        private static void AddLockable<T>(IReadOnlyList<T> items, List<IUnlockable> result) where T : Object, IUnlockable
        {
            foreach (var item in items)
                if (item != null && item.StartsLocked && !string.IsNullOrEmpty(item.UnlockId) && !result.Contains(item)) result.Add(item);
        }
    }

    /// <summary>
    /// Lists, completes or resets achievements. Completing one grants its reward. Reset gives a
    /// fresh profile: it also clears unlocks and lifetime stats.
    /// </summary>
    public sealed class AchievementCommand : GameConsoleCommand, IArgumentCompleter
    {
        public AchievementCommand(DevConsoleContext ctx) : base(ctx) { }
        public override string Name => "achievement";
        public override string Help => "achievements: list | <id> | all | reset (reset also clears unlocks and stats)";
        public override IReadOnlyList<string> Aliases => new[] { "achievements", "ach" };

        protected override string Run(ConsoleArgs a)
        {
            AchievementService service = AchievementService.Instance;
            string arg = a.Positionals.Count > 0 ? a.Positionals[0] : "list";

            switch (arg.ToLowerInvariant())
            {
                case "list":
                    return Describe(service);
                case "all":
                    int done = 0;
                    foreach (var ach in service.All) if (service.Complete(ach)) done++;
                    return $"completed {done} achievement(s).";
                case "reset":
                    service.ResetAll();
                    return "achievements, stats and unlocks reset.";
            }

            foreach (var ach in service.All)
            {
                if (ach == null || !string.Equals(ach.id, arg, System.StringComparison.OrdinalIgnoreCase)) continue;
                return service.Complete(ach) ? $"completed {ach.id}." : $"{ach.id} is already complete.";
            }
            return $"no achievement with id '{arg}'. try 'achievement list'.";
        }

        // Tab-completion: subcommands plus every achievement id.
        public IEnumerable<string> CompleteArguments(string[] priorArgs, string partial)
        {
            if (priorArgs != null && priorArgs.Length > 0) return System.Array.Empty<string>();

            var options = new List<string> { "list", "all", "reset" };
            foreach (var ach in AchievementService.Instance.All)
                if (ach != null && !string.IsNullOrEmpty(ach.id)) options.Add(ach.id);
            return options;
        }

        private static string Describe(AchievementService service)
        {
            if (service.All.Count == 0) return "no achievements. run RhythmRogue > Create Starter Achievements in the editor.";

            var sb = new StringBuilder($"achievements ({service.CompletedCount}/{service.All.Count}):");
            foreach (var ach in service.All)
            {
                if (ach == null) continue;
                bool complete = service.IsCompleted(ach);
                string progress = ach.condition != null ? ach.condition.Progress(service.Stats) : "";
                sb.Append('\n').Append(complete ? "  [x] " : "  [ ] ").Append(ach.id);
                if (!complete && progress.Length > 0) sb.Append("  ").Append(progress);
            }

            ProfileStats s = service.Stats;
            sb.Append($"\nstats: wins {s.fightsWon}, buys {s.shopPurchases}, blocks {s.enemyNotesBlocked}, " +
                      $"best combo {s.bestCombo}, events {s.eventsSeen.Count}");
            return sb.ToString();
        }
    }

    /// <summary>
    /// One place to register every game command. New command = new GameConsoleCommand subclass
    /// above + one line here. Nothing else in the console changes.
    /// </summary>
    public static class GameConsoleCommands
    {
        public static void RegisterAll(DeveloperConsole console, DevConsoleContext ctx)
        {
            console.Register(new StateCommand(ctx));
            console.Register(new GiveCommand(ctx));
            console.Register(new EncoreCommand(ctx));
            console.Register(new HealCommand(ctx));
            console.Register(new HurtCommand(ctx));
            console.Register(new WinCommand(ctx));
            console.Register(new NextAreaCommand(ctx));
            console.Register(new ShopCommand(ctx));
            console.Register(new LoseCommand(ctx));
            console.Register(new TimeScaleCommand(ctx));
            console.Register(new RelicCommand(ctx));
            console.Register(new DummyCommand(ctx));
            console.Register(new UnlockCommand(ctx));
            console.Register(new AchievementCommand(ctx));
            console.Register(new MeterCommand(ctx));
        }
    }
}
#endif
