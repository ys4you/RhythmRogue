using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.EditorTools
{
    /// <summary>
    /// Checks every relic, event and unlock flag for a usable unlock id, and every achievement for
    /// a usable id and reward. Fills empty unlock ids from the asset name, reports duplicates, and
    /// warns about setups that locking would break.
    /// </summary>
    public static class UnlockIdValidator
    {
        private const string DialogTitle = "Validate Unlock Ids";

        /// <summary>Runs every check, saves filled ids, and shows a summary.</summary>
        [MenuItem("RhythmRogue/Validate Unlock Ids")]
        public static void Validate()
        {
            var report = new StringBuilder();
            var seen = new Dictionary<string, string>(); // id -> asset path of its first owner
            int problems = 0;

            int filled = CheckIds<RelicData>("relic", seen, report, ref problems)
                       + CheckIds<EventData>("event", seen, report, ref problems)
                       + CheckIds<UnlockFlag>("unlock", seen, report, ref problems);
            problems += CheckPools(report);
            problems += CheckDirectRelicGrants(report);
            problems += CheckAchievements(report);

            if (filled > 0) AssetDatabase.SaveAssets();

            string summary = $"Filled {filled} empty id(s). Found {problems} problem(s).";
            if (problems > 0) GameLog.Warn($"[UnlockIdValidator] {summary}\n{report}");
            else GameLog.Info($"[UnlockIdValidator] {summary}\n{report}");
            EditorUtility.DisplayDialog(DialogTitle,
                report.Length > 0 ? summary + "\n\nDetails are in the Console." : summary, "OK");
        }

        /// <summary>Fills empty ids for every asset of type T and records duplicates. Returns how many were filled.</summary>
        private static int CheckIds<T>(string prefix, Dictionary<string, string> seen, StringBuilder report, ref int problems)
            where T : ScriptableObject, IUnlockable
        {
            int filled = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset == null) continue;

                string id = asset.UnlockId;
                if (string.IsNullOrWhiteSpace(id))
                {
                    id = MakeId(prefix, asset.name);
                    var so = new SerializedObject(asset);
                    SerializedProperty prop = so.FindProperty("_unlockId");
                    if (prop == null)
                    {
                        problems++;
                        report.AppendLine($"No _unlockId field on {path}.");
                        continue;
                    }
                    prop.stringValue = id;
                    so.ApplyModifiedProperties();
                    filled++;
                    report.AppendLine($"Filled {path}: {id}");
                }

                if (seen.TryGetValue(id, out string firstPath))
                {
                    problems++;
                    report.AppendLine($"Duplicate id '{id}': {firstPath} and {path}");
                }
                else seen[id] = path;
            }
            return filled;
        }

        /// <summary>Warns when every entry in a pool starts locked, so a new profile would get nothing.</summary>
        private static int CheckPools(StringBuilder report)
        {
            int problems = 0;

            foreach (var pool in LoadAll<RelicPool>())
            {
                if (pool.AllRelics.Count > 0 && AllStartLocked(pool.AllRelics))
                {
                    problems++;
                    report.AppendLine($"Every relic in '{pool.name}' starts locked. A new profile gets no relic offers.");
                }
            }

            foreach (var pool in LoadAll<EventPool>())
            {
                if (pool.AllEvents.Count > 0 && AllStartLocked(pool.AllEvents))
                {
                    problems++;
                    report.AppendLine($"Every event in '{pool.name}' starts locked. A new profile only sees the empty fallback event.");
                }
            }

            return problems;
        }

        /// <summary>Warns when an event outcome grants a locked relic directly, skipping the unlock.</summary>
        private static int CheckDirectRelicGrants(StringBuilder report)
        {
            int problems = 0;
            foreach (var evt in LoadAll<EventData>())
            {
                if (evt.choices == null) continue;
                foreach (var choice in evt.choices)
                {
                    if (choice?.Effects == null) continue;
                    foreach (var effect in choice.Effects)
                    {
                        if (effect == null || effect.Kind != EventEffect.EffectKind.GrantSpecificRelic) continue;
                        if (effect.SpecificRelic == null || !effect.SpecificRelic.StartsLocked) continue;

                        problems++;
                        report.AppendLine($"Event '{evt.name}' grants locked relic '{effect.SpecificRelic.name}' directly.");
                    }
                }
            }

            return problems;
        }

        /// <summary>
        /// Checks achievement ids and rewards, that every achievement is in the list the game loads,
        /// and that every locked item has an achievement that unlocks it.
        /// </summary>
        private static int CheckAchievements(StringBuilder report)
        {
            int problems = 0;
            var ids = new HashSet<string>();
            var rewarded = new HashSet<string>();
            List<AchievementData> achievements = LoadAll<AchievementData>();

            foreach (var a in achievements)
            {
                if (string.IsNullOrWhiteSpace(a.id)) { problems++; report.AppendLine($"Achievement '{a.name}' has no id."); }
                else if (!ids.Add(a.id)) { problems++; report.AppendLine($"Duplicate achievement id '{a.id}'."); }

                if (a.reward == null) continue;
                IUnlockable reward = a.Reward;
                if (reward == null)
                {
                    problems++;
                    report.AppendLine($"Achievement '{a.name}' rewards '{a.reward.name}', which isn't unlockable.");
                    continue;
                }
                if (!reward.StartsLocked)
                {
                    problems++;
                    report.AppendLine($"Achievement '{a.name}' unlocks '{a.reward.name}', but it doesn't start locked.");
                }
                if (!string.IsNullOrEmpty(reward.UnlockId)) rewarded.Add(reward.UnlockId);
            }

            AchievementList list = AchievementList.Load();
            if (list == null)
            {
                if (achievements.Count > 0)
                {
                    problems++;
                    report.AppendLine("No AchievementList in a Resources folder, so the game sees no achievements.");
                }
            }
            else
            {
                foreach (var a in achievements)
                {
                    if (list.achievements.Contains(a)) continue;
                    problems++;
                    report.AppendLine($"Achievement '{a.name}' isn't in the AchievementList, so the game ignores it.");
                }
            }

            var lockable = new List<IUnlockable>();
            foreach (var r in LoadAll<RelicData>()) lockable.Add(r);
            foreach (var e in LoadAll<EventData>()) lockable.Add(e);
            foreach (var f in LoadAll<UnlockFlag>()) lockable.Add(f);
            foreach (var item in lockable)
            {
                if (!item.StartsLocked || string.IsNullOrEmpty(item.UnlockId) || rewarded.Contains(item.UnlockId)) continue;
                problems++;
                report.AppendLine($"'{item.UnlockName}' starts locked, but no achievement unlocks it.");
            }

            return problems;
        }

        private static bool AllStartLocked<T>(IReadOnlyList<T> items) where T : IUnlockable
        {
            foreach (var item in items)
                if (item != null && !item.StartsLocked) return false;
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

        /// <summary>Builds "prefix.snake_case_name" from an asset name, e.g. Relic_LuckyMetronome -> relic.lucky_metronome.</summary>
        private static string MakeId(string prefix, string assetName)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < assetName.Length; i++)
            {
                char c = assetName[i];
                if (char.IsLetterOrDigit(c))
                {
                    // Word break on a lower-to-upper change: LuckyMetronome -> lucky_metronome.
                    if (char.IsUpper(c) && i > 0 && char.IsLower(assetName[i - 1]) && sb.Length > 0 && sb[sb.Length - 1] != '_')
                        sb.Append('_');
                    sb.Append(char.ToLowerInvariant(c));
                }
                else if (sb.Length > 0 && sb[sb.Length - 1] != '_')
                {
                    sb.Append('_');
                }
            }

            string slug = sb.ToString().Trim('_');
            if (slug.StartsWith(prefix + "_")) slug = slug.Substring(prefix.Length + 1);
            return prefix + "." + slug;
        }
    }
}
