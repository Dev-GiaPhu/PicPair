using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using PicPair.Core;
using UnityEngine;

namespace PicPair.Services
{
    /// <summary>The ways to play. All share the same pictures (animals and the player's photo sets).</summary>
    public enum GameMode { Pair = 0, Match3 = 1, Block = 2 }

    /// <summary>One cleared level, for the on-device leaderboard.</summary>
    [Serializable]
    public sealed class RunRecord
    {
        public int mode, level, score, stars;
        public long ticks;
    }

    /// <summary>Serializable checkpoint for an unfinished classic pair-connect level.</summary>
    [Serializable]
    public sealed class PairRunSave
    {
        public int level, score, mismatches, hints, shuffles, freezes, seed, rows, cols, shift;
        public bool revived;
        public float timeLeft, timeTotal, freezeLeft;
        public string photoSet;
        public int[] tiles;
        public bool[] frozen;

        public bool IsRestorable(LevelSpec expected)
        {
            if (expected == null || level < 1 || rows != expected.Rows || cols != expected.Cols ||
                tiles == null || frozen == null || tiles.Length != rows * cols || frozen.Length != tiles.Length ||
                shift < (int)ShiftMode.None || shift > (int)ShiftMode.OutwardV ||
                float.IsNaN(timeLeft) || float.IsInfinity(timeLeft) || timeLeft <= 0f ||
                float.IsNaN(timeTotal) || float.IsInfinity(timeTotal) || timeTotal <= 0f || timeLeft > timeTotal)
                return false;

            var counts = new Dictionary<int, int>();
            int remaining = 0;
            for (int i = 0; i < tiles.Length; i++)
            {
                int tile = tiles[i];
                if (tile < Board.Stone || tile >= expected.Types) return false;
                if (tile >= 0)
                {
                    remaining++;
                    counts[tile] = counts.TryGetValue(tile, out int count) ? count + 1 : 1;
                }
                else if (frozen[i]) return false;
            }
            if (remaining < 2 || (remaining & 1) != 0) return false;
            foreach (var count in counts.Values) if ((count & 1) != 0) return false;
            return true;
        }
    }

    /// <summary>Levels, stars and best scores of one game mode.</summary>
    [Serializable]
    public sealed class ModeProgress
    {
        public int unlocked = 1;
        public List<int> stars = new List<int>();
        public List<int> scores = new List<int>();

        public int StarsOf(int level) => level - 1 < stars.Count && level >= 1 ? stars[level - 1] : 0;
        public int ScoreOf(int level) => level - 1 < scores.Count && level >= 1 ? scores[level - 1] : 0;
        public int BestLevel => Math.Max(0, unlocked - 1);

        public int TotalStars
        {
            get { int s = 0; foreach (var v in stars) s += v; return s; }
        }
    }

    [Serializable]
    public sealed class SaveData
    {
        public int version = 3;
        public ModeProgress pair = new ModeProgress();
        public ModeProgress match3 = new ModeProgress();
        /// <summary>Endless block mode: best score and games played.</summary>
        public int blockBest, blockGames;
        public bool sound = true;
        public bool music = true;
        public bool haptics = true;
        public int language = -1;
        /// <summary>Picture selection: "" = original animals, builtin IDs = built-in packs, otherwise a player photo set; "?" = undecided older save.</summary>
        public string photoSet = "?";
        public string theme = "soft";
        public List<RunRecord> records = new List<RunRecord>();
        public List<int> seenTips = new List<int>();
        public PairRunSave activePairRun;

        // Version 1 fields, read once and moved into "pair".
        public int unlocked = 1;
        public List<int> stars = new List<int>();
        public List<int> scores = new List<int>();
        public bool usePhotos = true;

        public ModeProgress Of(GameMode m) => m == GameMode.Match3 ? match3 : pair;

        public int TotalStars => pair.TotalStars + match3.TotalStars;

        /// <returns>The run's 1-based place on that mode's leaderboard, or 0 if it did not make it.</returns>
        public int Record(GameMode mode, int level, int starCount, int score)
        {
            var p = Of(mode);
            while (p.stars.Count < level) p.stars.Add(0);
            while (p.scores.Count < level) p.scores.Add(0);
            p.stars[level - 1] = Math.Max(p.stars[level - 1], starCount);
            p.scores[level - 1] = Math.Max(p.scores[level - 1], score);
            p.unlocked = Math.Max(p.unlocked, level + 1);
            var rec = new RunRecord { mode = (int)mode, level = level, score = score, stars = starCount, ticks = DateTime.Now.Ticks };
            return AddRecord(rec);
        }

        /// <summary>Block mode: one finished game (level holds the lines cleared).</summary>
        public int RecordBlock(int score, int lines)
        {
            blockGames++;
            blockBest = Math.Max(blockBest, score);
            return AddRecord(new RunRecord { mode = (int)GameMode.Block, level = lines, score = score, stars = 0, ticks = DateTime.Now.Ticks });
        }

        private int AddRecord(RunRecord rec)
        {
            records.Add(rec);
            records.Sort((a, b) => b.score.CompareTo(a.score));
            // Keep the best 40 of each mode.
            var kept = new List<RunRecord>();
            int[] count = new int[3];
            foreach (var r in records)
            {
                int m = Mathf.Clamp(r.mode, 0, 2);
                if (count[m]++ < 40) kept.Add(r);
            }
            records = kept;
            int rank = 0;
            foreach (var r in records)
            {
                if (r.mode != rec.mode) continue;
                rank++;
                if (r == rec) return rank;
            }
            return 0;
        }

        public List<RunRecord> RecordsOf(GameMode mode) => records.FindAll(r => r.mode == (int)mode);

        internal void Migrate()
        {
            if (pair == null) pair = new ModeProgress();
            if (match3 == null) match3 = new ModeProgress();
            if (records == null) records = new List<RunRecord>();
            if (version < 2)
            {
                pair.unlocked = Math.Max(1, unlocked);
                pair.stars = stars ?? new List<int>();
                pair.scores = scores ?? new List<int>();
                stars = new List<int>();
                scores = new List<int>();
                if (!usePhotos) photoSet = "";
                version = 2;
            }
            if (version < 3)
            {
                // The light pastel style became the default look.
                theme = "soft";
                version = 3;
            }
        }
    }

    /// <summary>Progress and settings, mirrored to PlayerPrefs and a platform-backup-friendly file.</summary>
    public static class SaveSystem
    {
        private const string Key = "picpair.save.v1";
        private const string SaveFileName = "picpair-save.json";
        public static SaveData Data { get; private set; } = new SaveData();
        private static float nextAndroidBackupRequest;

        private static string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public static void Load()
        {
            string prefsJson = "";
            try
            {
                prefsJson = PlayerPrefs.GetString(Key, "");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PicPair] PlayerPrefs save unavailable: " + e.Message);
            }

            // Keep the v1.3 PlayerPrefs key as the first source so existing installs migrate in place.
            // The file is a second copy that Android Auto Backup and iOS device/iCloud backup can carry
            // across reinstall, while also allowing recovery if preferences are missing or corrupt.
            if (!TryRead(prefsJson, out var loaded))
            {
                string fileJson = "";
                try
                {
                    if (File.Exists(SaveFilePath)) fileJson = File.ReadAllText(SaveFilePath, Encoding.UTF8);
                }
                catch (Exception e) { Debug.LogWarning("[PicPair] Backup save file unavailable: " + e.Message); }
                if (!TryRead(fileJson, out loaded)) loaded = new SaveData();
            }
            Data = loaded;
            Data.Migrate();
            // Copies a legacy v1.3 PlayerPrefs save into the portable backup file on first launch.
            Save();
        }

        private static bool TryRead(string json, out SaveData loaded)
        {
            loaded = null;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                loaded = JsonUtility.FromJson<SaveData>(json);
                if (loaded == null) return false;
                if (!json.Contains("\"version\"")) loaded.version = 1; // saves from before versioning
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PicPair] Save data could not be read: " + e.Message);
                loaded = null;
                return false;
            }
        }

        public static void Save()
        {
            string json = JsonUtility.ToJson(Data);
            try
            {
                PlayerPrefs.SetString(Key, json);
                PlayerPrefs.Save();
            }
            catch (Exception e) { Debug.LogWarning("[PicPair] Could not save preferences: " + e.Message); }

            string tempPath = SaveFilePath + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SaveFilePath));
                File.WriteAllText(tempPath, json, new UTF8Encoding(false));
                if (File.Exists(SaveFilePath))
                {
                    try { File.Replace(tempPath, SaveFilePath, null); }
                    catch (NotSupportedException) { File.Delete(SaveFilePath); File.Move(tempPath, SaveFilePath); }
                }
                else File.Move(tempPath, SaveFilePath);
                RequestAndroidBackup();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PicPair] Could not write backup save file: " + e.Message);
                try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
            }
        }

        private static void RequestAndroidBackup()
        {
            if (Application.platform != RuntimePlatform.Android || Application.isEditor || Time.realtimeSinceStartup < nextAndroidBackupRequest) return;
            // Ask Android Auto Backup to schedule a fresh snapshot. The OS decides when it runs;
            // limiting this to once a minute avoids issuing a request for every gameplay checkpoint.
            nextAndroidBackupRequest = Time.realtimeSinceStartup + 60f;
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var backup = new AndroidJavaObject("android.app.backup.BackupManager", activity))
                    backup.Call("dataChanged");
            }
            catch (Exception e) { Debug.LogWarning("[PicPair] Could not request Android backup: " + e.Message); }
        }

        /// <summary>Put back a save taken with JsonUtility.ToJson (dev tools).</summary>
        public static void Restore(string json)
        {
            Data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
            Data.Migrate();
            Save();
        }

        public static void ResetProgress()
        {
            var d = Data;
            Data = new SaveData { sound = d.sound, music = d.music, haptics = d.haptics, language = d.language, photoSet = d.photoSet, theme = d.theme };
            Save();
        }

        public static void ClearPairRun()
        {
            Data.activePairRun = null;
            Save();
        }
    }
}
