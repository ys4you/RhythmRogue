using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.EditorTools
{
    /// <summary>
    /// Creates the 14 starter achievements, the achievement list and the Hard difficulty unlock,
    /// and locks the relics and event they reward. Safe to run again: existing achievements are
    /// kept as they are, only missing ones are created.
    /// </summary>
    public static class AchievementStarterGenerator
    {
        private const string AchievementFolder = "Assets/_Project/SCO/Achievements";
        private const string ResourcesFolder = "Assets/_Project/Resources";
        private const string ListPath = ResourcesFolder + "/AchievementList.asset";
        private const string HardFlagPath = ResourcesFolder + "/Unlocks/HardDifficulty.asset";
        private const string DialogTitle = "Create Starter Achievements";

        private enum RewardKind { None, Relic, Event, HardTier }

        private sealed class Def
        {
            public string Id, Title, How, RewardName;
            public RewardKind Reward;
            public AchievementCondition Condition;
        }

        /// <summary>Builds the starter set and reports what it created.</summary>
        [MenuItem("RhythmRogue/Create Starter Achievements")]
        public static void Generate()
        {
            EnsureFolder(AchievementFolder);
            EnsureFolder(ResourcesFolder + "/Unlocks");

            UnlockFlag hard = LoadOrCreateHardFlag();
            AchievementList list = AssetDatabase.LoadAssetAtPath<AchievementList>(ListPath);
            if (list == null)
            {
                list = ScriptableObject.CreateInstance<AchievementList>();
                AssetDatabase.CreateAsset(list, ListPath);
            }

            var report = new StringBuilder();
            int created = 0, locked = 0;
            foreach (Def def in Defs())
            {
                string path = $"{AchievementFolder}/{def.Title}.asset";
                var a = AssetDatabase.LoadAssetAtPath<AchievementData>(path);
                if (a == null)
                {
                    a = ScriptableObject.CreateInstance<AchievementData>();
                    a.id = def.Id;
                    a.title = def.Title;
                    a.description = def.How;
                    a.condition = def.Condition;
                    a.reward = FindReward(def, hard, report);
                    AssetDatabase.CreateAsset(a, path);
                    created++;

                    // Lock the reward only for a newly made achievement, so a later manual unlock sticks.
                    if (a.reward != null && SetStartsLocked(a.reward)) locked++;
                }
                if (!list.achievements.Contains(a)) list.achievements.Add(a);
            }

            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();

            string summary = $"Created {created} achievement(s) and locked {locked} reward(s).";
            GameLog.Info($"[AchievementStarterGenerator] {summary}\n{report}");
            EditorUtility.DisplayDialog(DialogTitle,
                summary + (report.Length > 0 ? "\n\n" + report : "") +
                "\n\nRun RhythmRogue > Validate Unlock Ids next to check everything.", "OK");
        }

        private static List<Def> Defs() => new()
        {
            Stat("ach.first_blood", "First Blood", "Win your first fight", LifetimeStat.FightsWon, 1),
            Stat("ach.window_shopper", "Window Shopper", "Buy something in the shop", LifetimeStat.ShopPurchases, 1, RewardKind.Relic, "Golden Touch"),
            Stat("ach.hold_the_line", "Hold the Line", "Block 25 enemy notes with your guard up", LifetimeStat.EnemyNotesBlocked, 25, RewardKind.Relic, "Sound Barrier"),
            Stat("ach.on_a_roll", "On a Roll", "Reach a 50 combo", LifetimeStat.BestCombo, 50, RewardKind.Relic, "Fever Pitch"),
            Stat("ach.wanderer", "Wanderer", "Finish 5 different events", LifetimeStat.DistinctEvents, 5, RewardKind.Event, "The Gambler's Skull"),
            Fight("ach.sanctum_cleared", "Sanctum Cleared", "Beat the High Priest", c => c.RequireBoss = true, RewardKind.HardTier),
            Fight("ach.flawless", "Flawless", "Win an elite fight with no misses", c => { c.RequireElite = true; c.RequireNoMisses = true; }, RewardKind.Relic, "Gold Record"),
            Fight("ach.not_today", "Not Today", "Beat the High Priest without letting it rise", c => { c.RequireBoss = true; c.RequireNoEnemyRevive = true; }),
            Fight("ach.before_final_chorus", "Before the Final Chorus", "Beat the High Priest before the last chorus", c => { c.RequireBoss = true; c.RequireKillBeforeFinalChorus = true; }),
            Fight("ach.empty_pockets", "Empty Pockets", "Win a run without buying anything", c => { c.RequireBoss = true; c.RequireNoShopPurchases = true; }),
            Fight("ach.unarmed", "Unarmed", "Beat the High Priest holding no relics", c => { c.RequireBoss = true; c.RequireNoRelics = true; }),
            Fight("ach.iron_ears", "Iron Ears", "Win a run on Hard", c => { c.RequireBoss = true; c.RequireHardTier = true; }),
            Fight("ach.perfectionist", "Perfectionist", "Hit only Perfects through a whole chorus", c => { c.RequireWin = false; c.RequirePerfectChorus = true; }),
            Fight("ach.counter_culture", "Counter-Culture", "Get through a counter-attack without taking damage", c => { c.RequireWin = false; c.RequireCleanCounterAttack = true; }),
        };

        private static Def Stat(string id, string title, string how, LifetimeStat stat, int amount,
            RewardKind reward = RewardKind.None, string rewardName = null) => new()
        {
            Id = id, Title = title, How = how, Reward = reward, RewardName = rewardName,
            Condition = new AchievementCondition { Kind = AchievementCondition.ConditionKind.Stat, Stat = stat, Amount = amount }
        };

        private static Def Fight(string id, string title, string how, Action<AchievementCondition> setup,
            RewardKind reward = RewardKind.None, string rewardName = null)
        {
            var condition = new AchievementCondition { Kind = AchievementCondition.ConditionKind.Fight };
            setup(condition);
            return new Def { Id = id, Title = title, How = how, Reward = reward, RewardName = rewardName, Condition = condition };
        }

        private static UnlockFlag LoadOrCreateHardFlag()
        {
            var hard = AssetDatabase.LoadAssetAtPath<UnlockFlag>(HardFlagPath);
            if (hard != null) return hard;

            hard = ScriptableObject.CreateInstance<UnlockFlag>();
            AssetDatabase.CreateAsset(hard, HardFlagPath);
            var so = new SerializedObject(hard);
            so.FindProperty("_displayName").stringValue = "Hard difficulty";
            so.FindProperty("_unlockId").stringValue = "unlock.difficulty_hard";
            so.FindProperty("_startsLocked").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return hard;
        }

        private static ScriptableObject FindReward(Def def, UnlockFlag hard, StringBuilder report)
        {
            switch (def.Reward)
            {
                case RewardKind.None:
                    return null;
                case RewardKind.HardTier:
                    return hard;
                case RewardKind.Relic:
                    foreach (var r in LoadAll<RelicData>())
                        if (r.relicName == def.RewardName) return r;
                    break;
                case RewardKind.Event:
                    foreach (var e in LoadAll<EventData>())
                        if (e.eventTitle != null && e.eventTitle.Trim() == def.RewardName) return e;
                    break;
            }
            report.AppendLine($"Couldn't find '{def.RewardName}' for {def.Title}. Set its reward by hand.");
            return null;
        }

        private static bool SetStartsLocked(ScriptableObject asset)
        {
            var so = new SerializedObject(asset);
            SerializedProperty prop = so.FindProperty("_startsLocked");
            if (prop == null || prop.boolValue) return false;
            prop.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static List<T> LoadAll<T>() where T : ScriptableObject
        {
            var result = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) result.Add(asset);
            }
            return result;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
