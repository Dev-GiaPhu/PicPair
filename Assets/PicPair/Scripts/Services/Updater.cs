using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace PicPair.Services
{
    /// <summary>
    /// In-game updates for the Android build (the game is installed by hand, not from a store). Each release puts
    /// PicPair.apk and version.json on the GitHub repo's latest release. On launch the game reads version.json;
    /// when it names a newer build, the player can download the APK and the system installer opens it.
    /// Progress and settings stay, because the new APK has the same package name and signature.
    /// </summary>
    public static class Updater
    {
        public const string ManifestUrl = "https://github.com/Dev-GiaPhu/PicPair/releases/latest/download/version.json";

        [Serializable]
        public sealed class Release
        {
            public int code;
            public string version;
            public string apk;
            public string notes_vi;
            public string notes_en;

            public string Notes => Loc.Current == Lang.Vi ? notes_vi : notes_en;
        }

        public static bool Supported => Application.platform == RuntimePlatform.Android;

        /// <summary>The installed build number (Android versionCode), 0 when unknown.</summary>
        public static int CurrentCode
        {
            get
            {
                if (!Supported) return 0;
                try
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    using var pm = activity.Call<AndroidJavaObject>("getPackageManager");
                    using var info = pm.Call<AndroidJavaObject>("getPackageInfo", Application.identifier, 0);
                    return info.Get<int>("versionCode");
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[PicPair] versionCode: " + e.Message);
                    return 0;
                }
            }
        }

        /// <summary>Calls <paramref name="found"/> with the latest release if it is newer than this build.</summary>
        public static IEnumerator Check(Action<Release> found)
        {
            using var req = UnityWebRequest.Get(ManifestUrl + "?t=" + DateTime.UtcNow.Ticks);
            req.timeout = 15;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) yield break; // offline or no release yet: try next launch
            Release rel;
            try { rel = JsonUtility.FromJson<Release>(req.downloadHandler.text); }
            catch { yield break; }
            if (rel == null || string.IsNullOrEmpty(rel.apk)) yield break;
            int current = CurrentCode;
            if (current > 0 && rel.code > current) found(rel);
        }

        private static string ApkPath => Path.Combine(Application.persistentDataPath, "updates", "PicPair.apk");

        /// <summary>Downloads the APK, reporting 0..1, then opens the installer. done(false) on failure.</summary>
        public static IEnumerator Download(Release rel, Action<float> progress, Action<bool> done)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            if (File.Exists(ApkPath)) File.Delete(ApkPath);
            using var req = new UnityWebRequest(rel.apk, UnityWebRequest.kHttpVerbGET)
            {
                downloadHandler = new DownloadHandlerFile(ApkPath) { removeFileOnAbort = true },
                timeout = 600
            };
            var op = req.SendWebRequest();
            while (!op.isDone)
            {
                progress(req.downloadProgress);
                yield return null;
            }
            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("[PicPair] update download: " + req.error);
                done(false);
                yield break;
            }
            progress(1f);
            done(Install(ApkPath));
        }

        /// <summary>Hands the APK to the Android package installer (the player confirms "Install").</summary>
        private static bool Install(string path)
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var context = activity.Call<AndroidJavaObject>("getApplicationContext");
                using var file = new AndroidJavaObject("java.io.File", path);
                using var provider = new AndroidJavaClass("androidx.core.content.FileProvider");
                using var uri = provider.CallStatic<AndroidJavaObject>("getUriForFile", context, Application.identifier + ".updates", file);
                using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW");
                intent.Call<AndroidJavaObject>("setDataAndType", uri, "application/vnd.android.package-archive");
                // FLAG_GRANT_READ_URI_PERMISSION | FLAG_ACTIVITY_NEW_TASK
                intent.Call<AndroidJavaObject>("addFlags", 0x00000001 | 0x10000000);
                activity.Call("startActivity", intent);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PicPair] update install: " + e.Message);
                return false;
            }
        }
    }
}
