using System;
using System.Collections.Generic;
using UnityEngine;

namespace PicPair.Services
{
    /// <summary>One cleared level, for the on-device leaderboard.</summary>
    [Serializable]
    public sealed class RunRecord
    {
        public int level, score, stars;
        public long ticks;
    }

    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int unlocked = 1;
        public List<int> stars = new List<int>();
        public List<int> scores = new List<int>();
        public bool sound = true;
        public bool music = true;
        public bool haptics = true;
        public int language = -1;
        public bool usePhotos = true;
        public string theme = "candy";
        public List<RunRecord> records = new List<RunRecord>();
        public List<int> seenTips = new List<int>();

        public int StarsOf(int level) => level - 1 < stars.Count && level >= 1 ? stars[level - 1] : 0;
        public int ScoreOf(int level) => level - 1 < scores.Count && level >= 1 ? scores[level - 1] : 0;

        public int TotalStars
        {
            get { int s = 0; foreach (var v in stars) s += v; return s; }
        }

        /// <returns>The run's 1-based place on the leaderboard, or 0 if it did not make it.</returns>
        public int Record(int level, int starCount, int score)
        {
            while (stars.Count < level) stars.Add(0);
            while (scores.Count < level) scores.Add(0);
            stars[level - 1] = Math.Max(stars[level - 1], starCount);
            scores[level - 1] = Math.Max(scores[level - 1], score);
            unlocked = Math.Max(unlocked, level + 1);
            var rec = new RunRecord { level = level, score = score, stars = starCount, ticks = DateTime.Now.Ticks };
            records.Add(rec);
            records.Sort((a, b) => b.score.CompareTo(a.score));
            if (records.Count > 50) records.RemoveRange(50, records.Count - 50);
            return records.IndexOf(rec) + 1;
        }
    }

    /// <summary>Progress and settings, stored as JSON in PlayerPrefs (local only).</summary>
    public static class SaveSystem
    {
        private const string Key = "picpair.save.v1";
        public static SaveData Data { get; private set; } = new SaveData();

        public static void Load()
        {
            try
            {
                var json = PlayerPrefs.GetString(Key, "");
                Data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PicPair] Save data unreadable, starting fresh: " + e.Message);
                Data = new SaveData();
            }
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static void ResetProgress()
        {
            var d = Data;
            Data = new SaveData { sound = d.sound, music = d.music, haptics = d.haptics, language = d.language, usePhotos = d.usePhotos, theme = d.theme };
            Save();
        }
    }
}
