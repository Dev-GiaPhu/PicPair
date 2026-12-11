using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using PicPair.Game;
using PicPair.Images;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Networking;

namespace PicPair.UI
{
    /// <summary>
    /// Entry point. Builds the whole app from code at startup (any scene works), owns navigation,
    /// dialogs and toasts.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public const string PicturePackCatalogUrl = "https://raw.githubusercontent.com/Dev-GiaPhu/PicPair/main/PublicPacks/catalog.json";
        public static App I { get; private set; }

        public RectTransform ScreensRoot { get; private set; }
        public RectTransform DialogRoot { get; private set; }
        public RectTransform FxRoot { get; private set; }
        public RectTransform OverlayRoot { get; private set; }
        public ScreenBase CurrentScreen => current;
        public RectTransform CanvasRect { get; private set; }
        public PhotoStore Photos { get; private set; }

        public MenuScreen Menu { get; private set; }
        public LevelMapScreen Levels { get; private set; }
        public GameScreen Game { get; private set; }
        public Match3Screen Match3 { get; private set; }
        public BlockScreen Blocks { get; private set; }
        public PhotosScreen PhotosPage { get; private set; }

        private ScreenBase current;
        private readonly List<Dialog> dialogs = new List<Dialog>();
        private readonly Dictionary<string, List<Action<string>>> picturePackDownloads = new Dictionary<string, List<Action<string>>>(StringComparer.OrdinalIgnoreCase);
        private RawImage bgPattern;

        public event Action<string> PicturePackDownloadStateChanged;
        public bool IsPicturePackDownloading(string id) => !string.IsNullOrEmpty(id) && picturePackDownloads.ContainsKey(id);

        private void NotifyPicturePackDownloadStateChanged(string id)
        {
            var listeners = PicturePackDownloadStateChanged;
            if (listeners == null) return;
            foreach (Action<string> listener in listeners.GetInvocationList())
            {
                try { listener(id); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>Called by PicPair.Boot once the game code is loaded.</summary>
        public static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("PicPair");
            go.AddComponent<App>();
        }

        private void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Input.multiTouchEnabled = false;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            SaveSystem.Load();
            Loc.Init(SaveSystem.Data.language < 0 ? Loc.SystemDefault : (Lang)SaveSystem.Data.language);
            Art.SetTheme(SaveSystem.Data.theme);

            // Dev overrides (not saved): -picpair-lang vi|en, -picpair-theme <id>
            var args = System.Environment.GetCommandLineArgs();
            string Arg(string name) { int i = System.Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            if (Arg("-picpair-lang") is string lang) Loc.Init(lang == "vi" ? Lang.Vi : Lang.En);
            if (Arg("-picpair-theme") is string theme) Art.SetTheme(theme);

            Photos = new PhotoStore { LegacySetName = Loc.T("photo_set_n", 1) };
            Photos.Load();
            Pictures.LoadInstalledPacks();
            if (SaveSystem.Data.photoSet == "?")
            {
                // First run after photo sets were added: keep using the old photos if the player had any.
                SaveSystem.Data.photoSet = Photos.Sets.Count > 0 ? Photos.Sets[0].Id : "";
                SaveSystem.Save();
            }

            EnsureEventSystem();
            AudioFx.Create(transform);
            AudioFx.RefreshMusic();
            BuildUi();

            if (Arg("-picpair-shots") is string shots) { Application.runInBackground = true; touring = true; StartCoroutine(Screenshots(shots)); }
        }

        private GameObject canvasGo;
        private const int MinWindowW = 1024, MinWindowH = 600;

        /// <summary>Desktop: a window dragged smaller than 1024x600 snaps back, so nothing gets cramped.</summary>
        private void KeepMinimumWindow()
        {
            if (Application.isMobilePlatform || Application.isEditor || Screen.fullScreenMode != FullScreenMode.Windowed) return;
            if (Screen.width >= MinWindowW && Screen.height >= MinWindowH) return;
            Screen.SetResolution(Mathf.Max(Screen.width, MinWindowW), Mathf.Max(Screen.height, MinWindowH), FullScreenMode.Windowed);
        }

        private void BuildUi()
        {
            EnsureCamera();
            BuildCanvas();
            Menu = ScreenBase.Create<MenuScreen>(ScreensRoot);
            Levels = ScreenBase.Create<LevelMapScreen>(ScreensRoot);
            Game = ScreenBase.Create<GameScreen>(ScreensRoot);
            Match3 = ScreenBase.Create<Match3Screen>(ScreensRoot);
            Blocks = ScreenBase.Create<BlockScreen>(ScreensRoot);
            PhotosPage = ScreenBase.Create<PhotosScreen>(ScreensRoot);
            Tween.PauseWhen = IsPausedTarget;
            current = null;
            Show(Menu, false);
        }

        /// <summary>Switch the visual style: the whole UI is rebuilt with the new sprites.</summary>
        public void ApplyTheme(string id)
        {
            bool resumePair = current == Game && SaveSystem.Data.activePairRun != null;
            if (resumePair) Game.SaveCheckpoint();
            SaveSystem.Data.theme = id;
            SaveSystem.Save();
            Art.SetTheme(id);
            dialogs.Clear();
            AudioFx.MusicDuck(false);
            if (canvasGo != null) Destroy(canvasGo);
            BuildUi();
            if (resumePair)
            {
                Show(Game, false);
                Game.ResumeSavedRun();
            }
        }

        /// <summary>Dev aid: "-picpair-shots &lt;folder&gt;" walks through the screens and saves PNGs, then quits.
        /// "-picpair-quick" only captures the menu, a game board and a dialog.</summary>
        private System.Collections.IEnumerator Screenshots(string folder)
        {
            System.IO.Directory.CreateDirectory(folder);
            var wait = new WaitForSecondsRealtime(1.4f);
            var args = System.Environment.GetCommandLineArgs();
            bool quick = System.Array.IndexOf(args, "-picpair-quick") >= 0;
            int photoIdx = System.Array.IndexOf(args, "-picpair-photo");
            var d = SaveSystem.Data;
            string backup = JsonUtility.ToJson(d); // the tour must not change the real save
            // Real mouse/touch input is ignored during the tour, so a click on the window can't change the shots.
            if (EventSystem.current != null) EventSystem.current.enabled = false;
            PhotoSet tourSet = null;
            if (photoIdx >= 0 && photoIdx + 1 < args.Length)
            {
                var tex = ImageUtil.LoadFile(args[photoIdx + 1]);
                if (tex != null)
                {
                    tourSet = Photos.CreateSet("Tour");
                    Photos.Add(tourSet, tex, out _);
                    Destroy(tex);
                    d.photoSet = tourSet.Id;
                }
            }
            string P(string n) => System.IO.Path.Combine(folder, n + ".png");
            d.pair.unlocked = Mathf.Max(d.pair.unlocked, 24);
            d.match3.unlocked = Mathf.Max(d.match3.unlocked, 12);
            yield return wait;
            ScreenCapture.CaptureScreenshot(P("01_menu"));
            yield return wait;
            if (!quick)
            {
                ShowLevels(GameMode.Pair);
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("02_levels"));
                yield return wait;
                SetPickerDialog.Open(GameMode.Match3);
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("16_picker"));
                yield return wait;
                CloseAllDialogs();
            }
            d.seenTips.Add(1);
            OpenLevel(7);
            yield return new WaitForSecondsRealtime(2.5f);
            ScreenCapture.CaptureScreenshot(P("03_game"));
            yield return wait;
            if (!quick)
            {
                Game.DebugPlayOneMatch();
                yield return new WaitForSecondsRealtime(0.12f);
                ScreenCapture.CaptureScreenshot(P("04_match"));
                yield return wait;
                Game.DebugHint();
                Game.DebugSelectAny();
                yield return new WaitForSecondsRealtime(0.5f);
                ScreenCapture.CaptureScreenshot(P("05_hint"));
                yield return wait;
                Game.DebugPause();
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("06_pause"));
                yield return wait;
                CloseAllDialogs();
                yield return new WaitForSecondsRealtime(0.5f);
                OpenLevel(23);
                yield return new WaitForSecondsRealtime(2.5f);
                ScreenCapture.CaptureScreenshot(P("07_phase"));
                yield return wait;
                CloseAllDialogs();
                yield return new WaitForSecondsRealtime(0.5f);
                ScreenCapture.CaptureScreenshot(P("08_level23"));
                yield return wait;
            }

            // Swap 3: first level shows the how-to tip, then a collect level and an ice level.
            OpenLevel(GameMode.Match3, 1);
            yield return new WaitForSecondsRealtime(2.5f);
            ScreenCapture.CaptureScreenshot(P("17_m3_tip"));
            yield return wait;
            CloseAllDialogs();
            d.seenTips.Add(201);
            if (!quick)
            {
                // New obstacles and specials: each one's first-time tip, then the board.
                foreach (var (lv, name) in new[] { (3, "lock"), (6, "ice"), (4, "specials") })
                {
                    OpenLevel(GameMode.Match3, lv);
                    yield return new WaitForSecondsRealtime(2.6f);
                    ScreenCapture.CaptureScreenshot(P("20_m3_" + name + "_tip"));
                    yield return wait;
                    CloseAllDialogs();
                    yield return new WaitForSecondsRealtime(0.8f);
                    ScreenCapture.CaptureScreenshot(P("20_m3_" + name + "_board"));
                    yield return wait;
                }
                Match3.DebugSpecials();
                yield return new WaitForSecondsRealtime(0.6f);
                ScreenCapture.CaptureScreenshot(P("20_m3_specials_on_board"));
                yield return wait;
                foreach (var kind in new[] { Core.M3Special.LineH, Core.M3Special.Bomb, Core.M3Special.Rainbow })
                {
                    while (Match3.DebugBusy) yield return null;
                    yield return new WaitForSecondsRealtime(0.5f);
                    Match3.DebugBlast(kind);
                    yield return new WaitForSecondsRealtime(0.14f);
                    ScreenCapture.CaptureScreenshot(P("20_m3_blast_" + kind));
                    yield return new WaitForSecondsRealtime(1f);
                }
                foreach (var lv in new[] { 24, 27 })
                {
                    // later levels: thick ice blocks and gold double locks
                    OpenLevel(GameMode.Match3, lv);
                    yield return new WaitForSecondsRealtime(2.6f);
                    ScreenCapture.CaptureScreenshot(P("20_m3_level" + lv));
                    yield return wait;
                }
            }
            d.seenTips.Add(204);
            d.seenTips.Add(205);
            d.seenTips.Add(206);

            // Block mode: first-time tip, a fresh game, a drag with the clear preview, the clear, pause, game over.
            OpenLevel(GameMode.Block, 1);
            yield return new WaitForSecondsRealtime(2.4f);
            ScreenCapture.CaptureScreenshot(P("30_block_tip"));
            yield return wait;
            CloseAllDialogs();
            yield return new WaitForSecondsRealtime(1.0f);
            ScreenCapture.CaptureScreenshot(P("31_block_start"));
            yield return wait;
            if (!quick)
            {
                Blocks.DebugSetup();
                yield return wait;
                Blocks.DebugHover();
                yield return new WaitForSecondsRealtime(0.5f);
                ScreenCapture.CaptureScreenshot(P("32_block_preview"));
                yield return wait;
                Blocks.DebugDrop();
                yield return new WaitForSecondsRealtime(0.16f);
                ScreenCapture.CaptureScreenshot(P("33_block_clear"));
                yield return new WaitForSecondsRealtime(1.2f);
                ScreenCapture.CaptureScreenshot(P("34_block_after"));
                yield return wait;
                Blocks.OnBack();
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("35_block_pause"));
                yield return wait;
                CloseAllDialogs();
                yield return new WaitForSecondsRealtime(0.5f);
                Blocks.DebugGameOver();
                yield return new WaitForSecondsRealtime(2.8f);
                ScreenCapture.CaptureScreenshot(P("36_block_over"));
                yield return wait;
                CloseAllDialogs();
                LeaderboardDialog.LastMode = GameMode.Block;
                Dialog.Create<LeaderboardDialog>();
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("37_block_leaderboard"));
                yield return wait;
                CloseAllDialogs();
                Show(Menu);
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("38_menu_after"));
                yield return wait;
            }
            OpenLevel(GameMode.Match3, 5);
            yield return new WaitForSecondsRealtime(2.5f);
            ScreenCapture.CaptureScreenshot(P("18_m3_collect"));
            yield return wait;
            if (!quick)
            {
                Match3.DebugPlayMove();
                yield return new WaitForSecondsRealtime(0.3f);
                ScreenCapture.CaptureScreenshot(P("19_m3_move"));
                // Settings opened mid-cascade: the board must hold still and effects stay under the dialog.
                Dialog.Create<SettingsDialog>();
                yield return new WaitForSecondsRealtime(1.5f);
                ScreenCapture.CaptureScreenshot(P("19b_m3_settings_mid_move"));
                yield return new WaitForSecondsRealtime(0.2f);
                CloseAllDialogs();
                yield return new WaitForSecondsRealtime(2.5f);
                OpenLevel(GameMode.Match3, 9);
                yield return new WaitForSecondsRealtime(2.5f);
                ScreenCapture.CaptureScreenshot(P("20_m3_level9"));
                yield return wait;
                Match3.DebugWin();
                yield return new WaitForSecondsRealtime(2.6f);
                ScreenCapture.CaptureScreenshot(P("21_m3_win"));
                yield return wait;
                CloseAllDialogs();
                ShowLevels(GameMode.Match3);
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("22_m3_levels"));
                yield return wait;
                OpenLevel(7);
                yield return new WaitForSecondsRealtime(2.5f);
            }

            Dialog.Create<SettingsDialog>();
            yield return wait;
            ScreenCapture.CaptureScreenshot(P("09_settings"));
            yield return wait;
            CloseAllDialogs();
            yield return new WaitForSecondsRealtime(0.5f);
            if (!quick)
            {
                Dialog.Create<ThemeDialog>();
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("10_themes"));
                yield return wait;
                CloseAllDialogs();
                yield return new WaitForSecondsRealtime(0.5f);
                Game.DebugLose();
                yield return new WaitForSecondsRealtime(2.5f);
                ScreenCapture.CaptureScreenshot(P("11_lose"));
                yield return wait;
                CloseAllDialogs();
                OpenLevel(7);
                yield return new WaitForSecondsRealtime(2.5f);
            }
            Game.DebugWin();
            yield return new WaitForSecondsRealtime(2.5f);
            ScreenCapture.CaptureScreenshot(P("12_win"));
            yield return wait;
            CloseAllDialogs();
            if (!quick)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                Dialog.Create<LeaderboardDialog>();
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("15_leaderboard"));
                yield return wait;
                CloseAllDialogs();
                Show(PhotosPage);
                if (tourSet != null) PhotosPage.DebugShow(tourSet);
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("13_photos"));
                yield return wait;
                NameDialog.Open("new_set", "Gia đình", null);
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("14_name"));
                yield return wait;
                CloseAllDialogs();
            }
            if (tourSet != null) Photos.DeleteSet(tourSet);
            SaveSystem.Restore(backup);
            Application.Quit();
        }

        private static void EnsureCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                DontDestroyOnLoad(go);
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Art.Theme.Background;
            // Without a listener nothing is heard at all (the scene camera has none).
            if (FindFirstObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            DontDestroyOnLoad(go);
        }

        private void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            canvasGo = go;
            go.transform.SetParent(transform, false);
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            // Scale so the layout always has at least 1080 units of height and 1440 of width (4:3): wide
            // screens get extra width, narrow windows shrink the whole UI instead of cutting it off.
            var scaler = go.AddComponent<CanvasScaler>();
            var layout = PicPair.Game.GameUILayoutProfile.Load();
            if (layout != null) layout.Configure(scaler);
            else
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }
            go.AddComponent<GraphicRaycaster>();
            CanvasRect = (RectTransform)go.transform;

            // Background: solid + scrolling pattern + vignette.
            var bg = UIKit.Img(CanvasRect, Art.Ui("white"), "BG", false, Art.Theme.Background);
            bg.preserveAspect = false;
            bg.rectTransform.Stretch();
            if (Art.Theme.Light && Art.Ui("bg_soft") is Sprite soft)
            {
                // Light styles: pastel blobs, no pattern or vignette.
                var blobs = UIKit.Img(CanvasRect, soft, "Blobs", false);
                blobs.preserveAspect = false;
                blobs.rectTransform.Stretch();
                bgPattern = null;
            }
            else
            {
                var patRt = UIKit.Rect("Pattern", CanvasRect).Stretch();
                bgPattern = patRt.gameObject.AddComponent<RawImage>();
                var pat = Art.Ui("bg_pattern");
                if (pat != null) bgPattern.texture = pat.texture;
                bgPattern.raycastTarget = false;
                var vig = UIKit.Img(CanvasRect, Art.Ui("vignette"), "Vignette", false, new Color(1, 1, 1, 0.9f));
                vig.preserveAspect = false;
                vig.rectTransform.Stretch();
            }

            var safe = UIKit.Rect("Safe", CanvasRect).Stretch();
            safe.gameObject.AddComponent<SafeArea>();
            ScreensRoot = UIKit.Rect("Screens", safe).Stretch();
            FxRoot = UIKit.Rect("Fx", CanvasRect).Stretch();
            DialogRoot = UIKit.Rect("Dialogs", CanvasRect).Stretch();
            OverlayRoot = UIKit.Rect("Overlay", CanvasRect).Stretch();
        }

        private void Update()
        {
            KeepMinimumWindow();
            if (bgPattern != null && bgPattern.texture != null)
            {
                var size = CanvasRect.rect.size;
                float tile = 512f;
                float t = Time.unscaledTime * 0.012f;
                bgPattern.uvRect = new Rect(t, t * 0.6f, size.x / tile, size.y / tile);
            }

            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
                Back();
        }

        /// <summary>Android back / Escape.</summary>
        public void Back()
        {
            if (dialogs.Count > 0)
            {
                var top = dialogs[dialogs.Count - 1];
                if (top.Dismissable) top.Close();
                return;
            }
            current?.OnBack();
        }

        // ------------------------------------------------------------ navigation

        public void Show(ScreenBase screen, bool animate = true)
        {
            if (current == screen) return;
            var old = current;
            current = screen;
            if (old != null) old.Hide(animate);
            screen.Show(animate);
        }

        public void OpenLevel(int level) => OpenLevel(GameMode.Pair, level);

        public void ResumePairRun()
        {
            if (SaveSystem.Data.activePairRun == null) return;
            CloseAllDialogs();
            LeaderboardDialog.LastMode = GameMode.Pair;
            Show(Game);
            Game.ResumeSavedRun();
        }

        public void RequestPlayMode(GameMode mode)
        {
            if (mode == GameMode.Pair && SaveSystem.Data.activePairRun != null)
                ContinueRunDialog.Open(mode);
            else
                SetPickerDialog.Open(mode);
        }

        public void FetchPicturePackCatalog(Action<RemotePicturePackCatalog, string> completed)
        {
            StartCoroutine(FetchPicturePackCatalogRoutine(completed));
        }

        private IEnumerator FetchPicturePackCatalogRoutine(Action<RemotePicturePackCatalog, string> completed)
        {
            using (var request = UnityWebRequest.Get(PicturePackCatalogUrl))
            {
                request.timeout = 20;
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    completed?.Invoke(null, request.error ?? "Network error");
                    yield break;
                }
                RemotePicturePackCatalog catalog;
                try { catalog = JsonUtility.FromJson<RemotePicturePackCatalog>(request.downloadHandler.text); }
                catch (Exception e) { completed?.Invoke(null, e.Message); yield break; }
                if (catalog == null || catalog.packs == null) { completed?.Invoke(null, "Invalid catalog"); yield break; }
                var clean = new List<RemotePicturePackEntry>();
                var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in catalog.packs)
                    if (item != null && Pictures.IsValidPackId(item.id) && IsGithubRawUrl(item.manifestUrl) && ids.Add(item.id)) clean.Add(item);
                catalog.packs = clean.ToArray();
                completed?.Invoke(catalog, null);
            }
        }

        public void FetchPicturePackPreview(RemotePicturePackEntry entry, Action<Texture2D> completed)
        {
            if (entry == null || !IsGithubRawUrl(entry.manifestUrl))
            {
                completed?.Invoke(null);
                return;
            }
            StartCoroutine(FetchPicturePackPreviewRoutine(entry, completed));
        }

        private IEnumerator FetchPicturePackPreviewRoutine(RemotePicturePackEntry entry, Action<Texture2D> completed)
        {
            PicturePackManifest manifest = null;
            using (var request = UnityWebRequest.Get(entry.manifestUrl))
            {
                request.timeout = 20;
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try { manifest = JsonUtility.FromJson<PicturePackManifest>(request.downloadHandler.text); }
                    catch (Exception e) { Debug.LogWarning("[PicPair] Invalid pack preview manifest: " + e.Message); }
                }
            }
            if (manifest == null || manifest.id != entry.id || manifest.imageFiles == null || manifest.imageFiles.Length == 0)
            {
                completed?.Invoke(null);
                yield break;
            }

            string image = manifest.previewImage;
            bool listed = false;
            if (Pictures.IsSafeAssetPath(image, "image"))
                foreach (string candidate in manifest.imageFiles) if (string.Equals(candidate, image, StringComparison.Ordinal)) { listed = true; break; }
            if (!listed) image = manifest.imageFiles[0];
            if (!Pictures.IsSafeAssetPath(image, "image")) { completed?.Invoke(null); yield break; }
            string url;
            try { url = new Uri(new Uri(entry.manifestUrl), image.Replace('\\', '/')).AbsoluteUri; }
            catch { completed?.Invoke(null); yield break; }
            if (!IsGithubRawUrl(url)) { completed?.Invoke(null); yield break; }

            using (var request = UnityWebRequestTexture.GetTexture(url))
            {
                request.timeout = 20;
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("[PicPair] Could not load expansion pack preview: " + request.error);
                    completed?.Invoke(null);
                    yield break;
                }
                completed?.Invoke(DownloadHandlerTexture.GetContent(request));
            }
        }

        public void DownloadPicturePack(RemotePicturePackEntry entry, Action<string> completed)
        {
            if (entry == null || !Pictures.IsValidPackId(entry.id) || !IsGithubRawUrl(entry.manifestUrl))
            {
                completed?.Invoke(Loc.T("pack_invalid"));
                return;
            }
            if (Pictures.HasInstalledPack(entry.id))
            {
                completed?.Invoke(null);
                return;
            }
            if (picturePackDownloads.TryGetValue(entry.id, out var waiting))
            {
                if (completed != null) waiting.Add(completed);
                return;
            }

            var callbacks = new List<Action<string>>();
            if (completed != null) callbacks.Add(completed);
            picturePackDownloads[entry.id] = callbacks;
            NotifyPicturePackDownloadStateChanged(entry.id);
            StartCoroutine(DownloadPicturePackManagedRoutine(entry));
        }

        private IEnumerator DownloadPicturePackManagedRoutine(RemotePicturePackEntry entry)
        {
            string error = null;
            bool finished = false;
            yield return DownloadPicturePackCore(entry, result => { error = result; finished = true; });
            if (!finished) error = Loc.T("pack_download_error");

            if (picturePackDownloads.TryGetValue(entry.id, out var callbacks))
            {
                picturePackDownloads.Remove(entry.id);
                NotifyPicturePackDownloadStateChanged(entry.id);
                foreach (var callback in callbacks.ToArray())
                {
                    try { callback?.Invoke(error); }
                    catch (Exception e) { Debug.LogException(e); }
                }
            }
        }

        private IEnumerator DownloadPicturePackCore(RemotePicturePackEntry entry, Action<string> completed)
        {
            if (entry == null || !Pictures.IsValidPackId(entry.id) || !IsGithubRawUrl(entry.manifestUrl))
            {
                completed?.Invoke(Loc.T("pack_invalid"));
                yield break;
            }

            string manifestJson;
            PicturePackManifest manifest;
            using (var request = UnityWebRequest.Get(entry.manifestUrl))
            {
                request.timeout = 30;
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success) { completed?.Invoke(request.error); yield break; }
                manifestJson = request.downloadHandler.text;
            }
            try { manifest = JsonUtility.FromJson<PicturePackManifest>(manifestJson); }
            catch (Exception e) { completed?.Invoke(e.Message); yield break; }
            if (manifest == null || manifest.id != entry.id || !Pictures.IsValidPackId(manifest.id) || manifest.imageFiles == null || manifest.imageFiles.Length < 2 || manifest.imageFiles.Length > 60)
            {
                completed?.Invoke(Loc.T("pack_invalid"));
                yield break;
            }

            string temp = Path.Combine(Pictures.PacksFolder, "." + entry.id + "_download");
            string final = Path.Combine(Pictures.PacksFolder, entry.id);
            string backup = final + "_previous";
            try
            {
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
                Directory.CreateDirectory(temp);
            }
            catch (Exception e) { completed?.Invoke(e.Message); yield break; }

            var files = new List<string>();
            foreach (string image in manifest.imageFiles)
            {
                if (!Pictures.IsSafeAssetPath(image, "image")) { TryDeletePackDirectory(temp); completed?.Invoke(Loc.T("pack_invalid")); yield break; }
                if (!files.Contains(image)) files.Add(image);
            }
            if (!string.IsNullOrWhiteSpace(manifest.previewImage))
            {
                bool previewListed = false;
                if (Pictures.IsSafeAssetPath(manifest.previewImage, "image"))
                    foreach (string image in manifest.imageFiles) if (string.Equals(image, manifest.previewImage, StringComparison.Ordinal)) { previewListed = true; break; }
                if (!previewListed) { TryDeletePackDirectory(temp); completed?.Invoke(Loc.T("pack_invalid")); yield break; }
            }
            if (manifest.audio != null)
            {
                foreach (string sound in new[] { manifest.audio.match, manifest.audio.mismatch, manifest.audio.select })
                {
                    if (string.IsNullOrWhiteSpace(sound)) continue;
                    if (!Pictures.IsSafeAssetPath(sound, "audio")) { TryDeletePackDirectory(temp); completed?.Invoke(Loc.T("pack_invalid")); yield break; }
                    if (!files.Contains(sound)) files.Add(sound);
                }
            }

            foreach (string relative in files)
            {
                string url;
                try { url = new Uri(new Uri(entry.manifestUrl), relative.Replace('\\', '/')).AbsoluteUri; }
                catch (Exception e) { TryDeletePackDirectory(temp); completed?.Invoke(e.Message); yield break; }
                if (!IsGithubRawUrl(url)) { TryDeletePackDirectory(temp); completed?.Invoke(Loc.T("pack_invalid")); yield break; }
                byte[] bytes;
                using (var request = UnityWebRequest.Get(url))
                {
                    request.timeout = 45;
                    yield return request.SendWebRequest();
                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        TryDeletePackDirectory(temp);
                        completed?.Invoke(request.error);
                        yield break;
                    }
                    bytes = request.downloadHandler.data;
                }
                if (bytes == null || bytes.Length == 0 || bytes.Length > 20 * 1024 * 1024)
                {
                    TryDeletePackDirectory(temp);
                    completed?.Invoke(Loc.T("pack_invalid"));
                    yield break;
                }
                string local = Path.GetFullPath(Path.Combine(temp, relative.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar)));
                if (!local.StartsWith(Path.GetFullPath(temp) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    TryDeletePackDirectory(temp);
                    completed?.Invoke(Loc.T("pack_invalid"));
                    yield break;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(local));
                File.WriteAllBytes(local, bytes);
            }
            File.WriteAllText(Path.Combine(temp, "pack.json"), manifestJson);

            try
            {
                if (Directory.Exists(backup)) Directory.Delete(backup, true);
                if (Directory.Exists(final)) Directory.Move(final, backup);
                Directory.Move(temp, final);
                Pictures.LoadInstalledPacks();
                if (!Pictures.HasInstalledPack(entry.id)) throw new InvalidDataException("Pack has no readable pictures.");
                TryDeletePackDirectory(backup);
                completed?.Invoke(null);
            }
            catch (Exception e)
            {
                try
                {
                    if (Directory.Exists(final)) Directory.Delete(final, true);
                    if (Directory.Exists(backup) && !Directory.Exists(final)) Directory.Move(backup, final);
                }
                catch (Exception restoreError) { Debug.LogException(restoreError); }
                try { Pictures.LoadInstalledPacks(); }
                catch (Exception reloadError) { Debug.LogException(reloadError); }
                TryDeletePackDirectory(temp);
                completed?.Invoke(e.Message);
            }
        }

        private static void TryDeletePackDirectory(string path)
        {
            try { if (Directory.Exists(path)) Directory.Delete(path, true); }
            catch (Exception e) { Debug.LogWarning("[PicPair] Could not clean up pack folder " + path + ": " + e.Message); }
        }

        private static bool IsGithubRawUrl(string url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
                string.Equals(uri.Host, "raw.githubusercontent.com", StringComparison.OrdinalIgnoreCase);
        }

        public void OpenLevel(GameMode mode, int level)
        {
            LeaderboardDialog.LastMode = mode;
            if (mode == GameMode.Block)
            {
                Show(Blocks);
                Blocks.NewGame();
            }
            else if (mode == GameMode.Match3)
            {
                Show(Match3);
                Match3.StartLevel(level);
            }
            else
            {
                Show(Game);
                Game.StartLevel(level);
            }
        }

        public void ShowLevels(GameMode mode)
        {
            Levels.Mode = mode;
            if (current == Levels) Levels.Refresh();
            Show(Levels);
        }

        // ------------------------------------------------------------ dialogs & toasts

        internal void Register(Dialog d) => dialogs.Add(d);
        internal void Unregister(Dialog d) => dialogs.Remove(d);
        public bool HasDialog => dialogs.Count > 0;

        /// <summary>True while a dialog covers a game screen: board animations, cascades and effects wait.</summary>
        public bool GameplayPaused => dialogs.Count > 0 && current != null && (current == Game || current == Match3 || current == Blocks);

        private bool IsPausedTarget(object target)
        {
            if (!GameplayPaused) return false;
            Transform t = target is Component c ? (c ? c.transform : null) : target is GameObject g ? (g ? g.transform : null) : null;
            return t != null && (t.IsChildOf(current.transform) || t.IsChildOf(FxRoot));
        }

        public void CloseAllDialogs()
        {
            foreach (var d in dialogs.ToArray()) d.Close();
        }

        public void Toast(string text, Color? color = null)
        {
            var root = UIKit.Rect("Toast", OverlayRoot).Place(new Vector2(0.5f, 1f), new Vector2(0, 80), new Vector2(900, 100));
            var bg = UIKit.Img(root, Art.Ui("pill_dark"), "BG", true);
            bg.rectTransform.Stretch();
            var t = UIKit.Text(root, text, 40, color ?? Color.white, Art.SoftMaterial);
            t.rectTransform.Stretch(30, 30, 0, 6);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = false;
            root.sizeDelta = new Vector2(Mathf.Max(420, t.preferredWidth + 90), 100);
            root.MoveTo(new Vector2(0, -90), 0.35f, Ease.OutBack);
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.FadeTo(0f, 0.4f, Ease.InQuad, () => Destroy(root.gameObject), 1.8f);
        }

        public void Confirm(string message, System.Action onYes)
        {
            var d = Dialog.Create<ConfirmDialog>();
            d.Setup(message, onYes);
        }

        private bool touring;

        private void OnApplicationPause(bool paused)
        {
            if (paused && !touring) { if (Game != null) Game.SaveCheckpoint(); SaveSystem.Save(); if (Game != null) Game.AutoPause(); if (Match3 != null) Match3.AutoPause(); if (Blocks != null) Blocks.AutoPause(); }
        }

        private void OnApplicationQuit() { if (Game != null) Game.SaveCheckpoint(); SaveSystem.Save(); }
    }
}
