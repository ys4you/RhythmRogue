using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.Core
{
    /// <summary>
    /// Loads and saves the <see cref="ProfileData"/> as JSON in persistentDataPath.
    /// Writes go to a temp file first and the previous save is kept as a backup, so a crash
    /// mid-write or a corrupt file never wipes the player's progress.
    /// </summary>
    public static class ProfileStore
    {
        private const string FileName = "profile.json";

        private static string MainPath => Path.Combine(Application.persistentDataPath, FileName);
        private static string TempPath => MainPath + ".tmp";
        private static string BackupPath => MainPath + ".bak";

        /// <summary>Loads the profile. Falls back to the backup, then to a fresh profile.</summary>
        public static ProfileData Load()
        {
            if (TryRead(MainPath, out ProfileData profile)) return profile;

            if (TryRead(BackupPath, out profile))
            {
                GameLog.Warn("[ProfileStore] Main save unreadable, loaded the backup.");
                return profile;
            }

            return new ProfileData();
        }

        /// <summary>Writes the profile to disk. Returns false if the write failed.</summary>
        public static bool Save(ProfileData profile)
        {
            if (profile == null) return false;

            try
            {
                File.WriteAllText(TempPath, JsonUtility.ToJson(profile, true));

                // Replace swaps the files in one step and moves the old save to the backup.
                if (File.Exists(MainPath)) File.Replace(TempPath, MainPath, BackupPath);
                else File.Move(TempPath, MainPath);

                return true;
            }
            catch (Exception e)
            {
                GameLog.Error($"[ProfileStore] Save failed: {e.Message}");
                return false;
            }
        }

        private static bool TryRead(string path, out ProfileData profile)
        {
            profile = null;
            if (!File.Exists(path)) return false;

            try
            {
                profile = JsonUtility.FromJson<ProfileData>(File.ReadAllText(path));
                if (profile == null) return false;

                profile.unlockedIds ??= new List<string>();
                profile.completedAchievements ??= new List<string>();
                profile.stats ??= new ProfileStats();
                profile.stats.eventsSeen ??= new List<string>();
                return true;
            }
            catch (Exception e)
            {
                GameLog.Warn($"[ProfileStore] Could not read {Path.GetFileName(path)}: {e.Message}");
                profile = null;
                return false;
            }
        }
    }
}
