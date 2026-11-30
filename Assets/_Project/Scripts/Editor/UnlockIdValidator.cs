using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.EditorTools
{
    /// <summary>
    /// Checks every relic and event for a usable unlock id. Fills empty ids from the asset name,
    /// reports duplicates, and warns about setups that locking would break.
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
                       + CheckIds<EventData>("event", seen, report, ref problems);
            problems += CheckPools(report);
            problems += CheckDirectRelicGrants(report);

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
