using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace PicPair.Boot
{
    /// <summary>
    /// First thing that runs. On Android it shows a loading screen, checks GitHub for a newer version and loads the
    /// game code. The game code (PicPair.Core + PicPair) is not compiled into the APK: it ships as DLL files that
    /// HybridCLR runs, so a code update is downloaded and used straight away with no reinstall ("patch").
    /// A change to native parts (plugins, engine, new packages) still needs a new APK, which the Android installer opens.
    /// In the editor and on Windows the game code is compiled in, so this only starts the game.
    /// </summary>
    public sealed class Boot : MonoBehaviour
    {
        public const string ManifestUrl = "https://github.com/Dev-GiaPhu/PicPair/releases/latest/download/version.json";
        private static readonly string[] HotAssemblies = { "PicPair.Core", "PicPair" };

        private const string PrefPatch = "picpair.patch", PrefPatchBase = "picpair.patch.base",
            PrefPatchName = "picpair.patch.name", PrefSkip = "picpair.update.skip", PrefPending = "picpair.patch.pending";

        [Serializable]
        private sealed class Manifest
        {
            public int code;            // newest APK build number
            public string version;      // its name, e.g. 1.3
            public string apk;          // its download URL
            public int patch;           // newest code patch for that APK (0 = none)
            public int patch_base;      // the APK build number the patch was built against
            public string patch_version;
            public string[] patch_files;
            public string notes_vi;
            public string notes_en;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (FindAnyObjectByType<Boot>() != null) return;
            var go = new GameObject("PicPairBoot");
            DontDestroyOnLoad(go);
            go.AddComponent<Boot>();
        }

        private static bool Android => Application.platform == RuntimePlatform.Android;
        private static string PatchDir => Path.Combine(Application.persistentDataPath, "patch");
        private static bool Vi;

        private Canvas canvas;
        private TextMeshProUGUI status, notes;
        private RectTransform bar;
        private Image fill;
        private GameObject buttons, eventSystem;
        private int choice = -1; // 0 later, 1 update, 2 skip

        private IEnumerator Start()
        {
            Application.targetFrameRate = 60;
            Vi = ReadLanguage();
            bool touring = Environment.GetCommandLineArgs().Contains("-picpair-shots");
            if (Android && !touring)
            {
                BuildUi();
                yield return null;
                yield return CheckForUpdates();
                SetStatus(Vi ? "Đang vào game..." : "Starting...");
                SetProgress(1f);
                yield return null;
            }
            if (eventSystem != null) DestroyImmediate(eventSystem); // the game makes its own
            bool patched = false;
            if (FindGameType() == null) yield return LoadGameCode(r => patched = r);
            Launch(patched);
            if (canvas != null) Destroy(canvas.gameObject, 0.3f);
        }

        // ---------------- update check ----------------

        private IEnumerator CheckForUpdates()
        {
            SetStatus(Vi ? "Đang kiểm tra phiên bản..." : "Checking for updates...");
            SetProgress(0.15f);
            using var req = UnityWebRequest.Get(ManifestUrl + "?t=" + DateTime.UtcNow.Ticks);
            req.timeout = 8;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) yield break; // offline: play the installed version
            Manifest m;
            try { m = JsonUtility.FromJson<Manifest>(req.downloadHandler.text); }
            catch { yield break; }
            if (m == null) yield break;

            int installed = InstalledCode();
            if (installed <= 0) yield break;
            string skip = PlayerPrefs.GetString(PrefSkip, "");
            string noteText = Vi ? m.notes_vi : m.notes_en;

            if (m.code > installed && !string.IsNullOrEmpty(m.apk))
            {
                string id = "apk" + m.code;
                if (skip == id) yield break;
                yield return Ask(string.Format(Vi ? "Có bản mới {0}. Bản này cần cài lại một lần (vẫn giữ tiến độ chơi)."
                                                  : "Version {0} is out. This one needs a quick reinstall (progress is kept).", m.version), noteText);
                if (choice == 2) { PlayerPrefs.SetString(PrefSkip, id); PlayerPrefs.Save(); }
                if (choice == 1) yield return DownloadApk(m);
                yield break;
            }

            if (m.patch_base == installed && m.patch > LocalPatch(installed) && m.patch_files != null && m.patch_files.Length > 0)
            {
                string id = "patch" + m.patch_base + "." + m.patch;
                if (skip == id) yield break;
                yield return Ask(string.Format(Vi ? "Có bản mới {0}." : "Version {0} is out.", m.patch_version), noteText);
                if (choice == 2) { PlayerPrefs.SetString(PrefSkip, id); PlayerPrefs.Save(); }
                if (choice == 1) yield return DownloadPatch(m);
            }
        }

        private IEnumerator Ask(string message, string noteText)
        {
            choice = -1;
            SetStatus(message);
            notes.text = noteText ?? "";
            bar.gameObject.SetActive(false);
            buttons.SetActive(true);
            while (choice < 0) yield return null;
            buttons.SetActive(false);
            notes.text = "";
            bar.gameObject.SetActive(true);
        }

        private IEnumerator DownloadPatch(Manifest m)
        {
            SetStatus(Vi ? "Đang cập nhật..." : "Updating...");
            string tmp = Path.Combine(PatchDir, "tmp");
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            Directory.CreateDirectory(tmp);
            for (int i = 0; i < m.patch_files.Length; i++)
            {
                string url = m.patch_files[i];
                string name = Path.GetFileName(new Uri(url).AbsolutePath);
                using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET)
                {
                    downloadHandler = new DownloadHandlerFile(Path.Combine(tmp, name)) { removeFileOnAbort = true },
                    timeout = 300
                };
                var op = req.SendWebRequest();
                while (!op.isDone) { SetProgress((i + req.downloadProgress) / m.patch_files.Length); yield return null; }
                if (req.result != UnityWebRequest.Result.Success)
                {
                    yield return Fail();
                    yield break;
                }
            }
            if (HotAssemblies.Any(a => !File.Exists(Path.Combine(tmp, a + ".dll.bytes"))))
            {
                yield return Fail();
                yield break;
            }
            foreach (var a in HotAssemblies)
            {
                string dst = Path.Combine(PatchDir, a + ".dll.bytes");
                if (File.Exists(dst)) File.Delete(dst);
                File.Move(Path.Combine(tmp, a + ".dll.bytes"), dst);
            }
            Directory.Delete(tmp, true);
            PlayerPrefs.SetInt(PrefPatch, m.patch);
            PlayerPrefs.SetInt(PrefPatchBase, m.patch_base);
            PlayerPrefs.SetString(PrefPatchName, m.patch_version);
            PlayerPrefs.DeleteKey(PrefPending);
            PlayerPrefs.Save();
            SetProgress(1f);
        }

        private IEnumerator DownloadApk(Manifest m)
        {
            SetStatus(Vi ? "Đang tải bản mới..." : "Downloading...");
            Directory.CreateDirectory(Path.Combine(Application.persistentDataPath, "updates"));
            string path = Path.Combine(Application.persistentDataPath, "updates", "PicPair.apk");
            if (File.Exists(path)) File.Delete(path);
            using var req = new UnityWebRequest(m.apk, UnityWebRequest.kHttpVerbGET)
            {
                downloadHandler = new DownloadHandlerFile(path) { removeFileOnAbort = true },
                timeout = 900
            };
            var op = req.SendWebRequest();
            while (!op.isDone) { SetProgress(req.downloadProgress); yield return null; }
            if (req.result != UnityWebRequest.Result.Success || !InstallApk(path)) yield return Fail();
        }

        private IEnumerator Fail()
        {
            SetStatus(Vi ? "Tải không được, chơi bản hiện tại nhé. Lần sau mở game sẽ thử lại." : "Download failed. Playing the current version; it will retry next time.");
            yield return new WaitForSecondsRealtime(2.5f);
        }

        private static bool InstallApk(string path)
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
                intent.Call<AndroidJavaObject>("addFlags", 0x00000001 | 0x10000000); // grant read | new task
                activity.Call("startActivity", intent);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PicPair] install: " + e.Message);
                return false;
            }
        }

        private static int InstalledCode()
        {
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

        /// <summary>The patch in use, if it was made for this APK (a new APK carries newer code itself).</summary>
        private static int LocalPatch(int installed) =>
            PlayerPrefs.GetInt(PrefPatchBase, -1) == installed ? PlayerPrefs.GetInt(PrefPatch, 0) : 0;

        // ---------------- loading the game code ----------------

        private IEnumerator LoadGameCode(Action<bool> done)
        {
            // AOT generic metadata, so the interpreted code can use generics of compiled assemblies (List<T> etc.).
            byte[] list = null;
            yield return ReadStreaming("hot/aot.txt", b => list = b);
            if (list != null)
            {
                foreach (var name in System.Text.Encoding.UTF8.GetString(list).Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0))
                {
                    byte[] bytes = null;
                    yield return ReadStreaming("hot/aot/" + name + ".bytes", b => bytes = b);
                    if (bytes != null) HybridCLR.RuntimeApi.LoadMetadataForAOTAssembly(bytes, HybridCLR.HomologousImageMode.SuperSet);
                }
            }

            int installed = Android ? InstalledCode() : 0;
            bool usePatch = installed > 0 && LocalPatch(installed) > 0
                            && HotAssemblies.All(a => File.Exists(Path.Combine(PatchDir, a + ".dll.bytes")));
            // A patch that crashed the game before it finished starting is dropped, so the game can always open.
            if (usePatch && PlayerPrefs.GetInt(PrefPending, 0) == 1)
            {
                Debug.LogWarning("[PicPair] last patch did not start; using the built-in code.");
                PlayerPrefs.DeleteKey(PrefPatch);
                PlayerPrefs.DeleteKey(PrefPending);
                PlayerPrefs.Save();
                usePatch = false;
            }

            var loaded = new List<byte[]>();
            foreach (var a in HotAssemblies)
            {
                byte[] bytes = null;
                if (usePatch) bytes = File.ReadAllBytes(Path.Combine(PatchDir, a + ".dll.bytes"));
                else yield return ReadStreaming("hot/" + a + ".dll.bytes", b => bytes = b);
                if (bytes == null) { Debug.LogError("[PicPair] missing game code " + a); break; }
                loaded.Add(bytes);
            }
            foreach (var bytes in loaded) Assembly.Load(bytes);
            if (usePatch)
            {
                PlayerPrefs.SetInt(PrefPending, 1);
                PlayerPrefs.Save();
            }
            done(usePatch);
        }

        private static IEnumerator ReadStreaming(string rel, Action<byte[]> got)
        {
            string path = Path.Combine(Application.streamingAssetsPath, rel);
            if (!path.Contains("://"))
            {
                got(File.Exists(path) ? File.ReadAllBytes(path) : null);
                yield break;
            }
            using var req = UnityWebRequest.Get(path);
            yield return req.SendWebRequest();
            got(req.result == UnityWebRequest.Result.Success ? req.downloadHandler.data : null);
        }

        private static Type FindGameType()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm.GetName().Name != "PicPair") continue;
                var t = asm.GetType("PicPair.UI.App");
                if (t != null) return t;
            }
            return null;
        }

        private void Launch(bool patched)
        {
            var app = FindGameType();
            if (app == null) { SetStatus("PicPair: game code missing"); return; }
            app.GetMethod("Boot", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, null);
            if (patched) StartCoroutine(MarkStarted());
        }

        /// <summary>The patched game ran for a while, so it is good: keep it.</summary>
        private static IEnumerator MarkStarted()
        {
            yield return new WaitForSecondsRealtime(8f);
            PlayerPrefs.DeleteKey(PrefPending);
            PlayerPrefs.Save();
        }

        private static bool ReadLanguage()
        {
            string save = PlayerPrefs.GetString("picpair.save.v1", "");
            if (save.Contains("\"language\":1")) return true;
            if (save.Contains("\"language\":0")) return false;
            return Application.systemLanguage == SystemLanguage.Vietnamese;
        }

        // ---------------- loading screen ----------------

        private void BuildUi()
        {
            var go = new GameObject("BootCanvas");
            DontDestroyOnLoad(go);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = eventSystem = new GameObject("BootEventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                    typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                es.transform.SetParent(go.transform);
            }

            var bg = Rect("Bg", go.transform);
            Stretch(bg);
            bg.gameObject.AddComponent<Image>().color = new Color32(47, 87, 184, 255);

            var logo = Label(go.transform, "PicPair", 150, new Vector2(0, 190));
            logo.fontStyle = FontStyles.Bold;
            logo.color = new Color32(255, 216, 77, 255);
            logo.outlineWidth = 0.2f;
            logo.outlineColor = new Color32(30, 40, 90, 255);

            status = Label(go.transform, "", 50, new Vector2(0, -20));
            status.rectTransform.sizeDelta = new Vector2(1500, 140);
            notes = Label(go.transform, "", 36, new Vector2(0, -130));
            notes.rectTransform.sizeDelta = new Vector2(1400, 110);
            notes.color = new Color(1, 1, 1, 0.8f);

            bar = Rect("Bar", go.transform);
            bar.anchoredPosition = new Vector2(0, -150);
            bar.sizeDelta = new Vector2(900, 40);
            bar.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.3f);
            var f = Rect("Fill", bar);
            f.anchorMin = Vector2.zero;
            f.anchorMax = new Vector2(0, 1);
            f.pivot = new Vector2(0, 0.5f);
            f.offsetMin = new Vector2(6, 6);
            f.offsetMax = new Vector2(6, -6);
            fill = f.gameObject.AddComponent<Image>();
            fill.color = new Color32(126, 217, 87, 255);

            var row = Rect("Buttons", go.transform);
            row.anchoredPosition = new Vector2(0, -300);
            row.sizeDelta = new Vector2(1500, 140);
            buttons = row.gameObject;
            MakeButton(row, Vi ? "Cập nhật" : "Update", new Color32(88, 196, 64, 255), new Vector2(-480, 0), () => choice = 1);
            MakeButton(row, Vi ? "Để sau" : "Later", new Color32(91, 150, 248, 255), new Vector2(0, 0), () => choice = 0);
            MakeButton(row, Vi ? "Bỏ qua bản này" : "Skip this version", new Color32(240, 110, 100, 255), new Vector2(480, 0), () => choice = 2);
            buttons.SetActive(false);
        }

        private void SetStatus(string s) { if (status != null) status.text = s; }

        private void SetProgress(float p)
        {
            if (fill == null) return;
            fill.rectTransform.sizeDelta = new Vector2((bar.rect.width - 12) * Mathf.Clamp01(p), fill.rectTransform.sizeDelta.y);
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI Label(Transform parent, string text, float size, Vector2 pos)
        {
            var rt = Rect("Text", parent);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(1500, size * 1.6f);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.raycastTarget = false;
            return t;
        }

        private static void MakeButton(Transform parent, string label, Color color, Vector2 pos, Action click)
        {
            var rt = Rect("Btn", parent);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(420, 130);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() => click());
            var t = Label(rt, label, 44, Vector2.zero);
            t.rectTransform.sizeDelta = new Vector2(400, 120);
            t.enableAutoSizing = true;
            t.fontSizeMin = 26;
            t.fontSizeMax = 44;
        }
    }
}
