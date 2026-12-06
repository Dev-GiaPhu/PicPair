using System.Collections.Generic;
using PicPair.Game;
using PicPair.Images;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PicPair.UI
{
    /// <summary>
    /// Entry point. Builds the whole app from code at startup (any scene works), owns navigation,
    /// dialogs and toasts.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public static App I { get; private set; }

        public RectTransform ScreensRoot { get; private set; }
        public RectTransform DialogRoot { get; private set; }
        public RectTransform OverlayRoot { get; private set; }
        public RectTransform CanvasRect { get; private set; }
        public PhotoStore Photos { get; private set; }

        public MenuScreen Menu { get; private set; }
        public LevelMapScreen Levels { get; private set; }
        public GameScreen Game { get; private set; }
        public PhotosScreen PhotosPage { get; private set; }

        private ScreenBase current;
        private readonly List<Dialog> dialogs = new List<Dialog>();
        private RawImage bgPattern;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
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

            Photos = new PhotoStore();
            Photos.Load();

            EnsureEventSystem();
            AudioFx.Create(transform);
            AudioFx.RefreshMusic();
            BuildUi();

            if (Arg("-picpair-shots") is string shots) { Application.runInBackground = true; touring = true; StartCoroutine(Screenshots(shots)); }
        }

        private GameObject canvasGo;

        private void BuildUi()
        {
            EnsureCamera();
            BuildCanvas();
            Menu = ScreenBase.Create<MenuScreen>(ScreensRoot);
            Levels = ScreenBase.Create<LevelMapScreen>(ScreensRoot);
            Game = ScreenBase.Create<GameScreen>(ScreensRoot);
            PhotosPage = ScreenBase.Create<PhotosScreen>(ScreensRoot);
            current = null;
            Show(Menu, false);
        }

        /// <summary>Switch the visual style: the whole UI is rebuilt with the new sprites.</summary>
        public void ApplyTheme(string id)
        {
            SaveSystem.Data.theme = id;
            SaveSystem.Save();
            Art.SetTheme(id);
            dialogs.Clear();
            AudioFx.MusicDuck(false);
            if (canvasGo != null) Destroy(canvasGo);
            BuildUi();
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
            var added = new List<Photo>();
            if (photoIdx >= 0 && photoIdx + 1 < args.Length)
            {
                var tex = ImageUtil.LoadFile(args[photoIdx + 1]);
                if (tex != null && Photos.Add(tex, out _)) added.Add(Photos.Photos[Photos.Photos.Count - 1]);
                if (tex != null) Destroy(tex);
            }
            string P(string n) => System.IO.Path.Combine(folder, n + ".png");
            int savedUnlocked = SaveSystem.Data.unlocked;
            SaveSystem.Data.unlocked = Mathf.Max(savedUnlocked, 24);
            yield return wait;
            ScreenCapture.CaptureScreenshot(P("01_menu"));
            yield return wait;
            if (!quick)
            {
                Show(Levels);
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("02_levels"));
                yield return wait;
            }
            SaveSystem.Data.seenTips.Add(1);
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
            }
            if (!quick)
            {
                Show(PhotosPage);
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("13_photos"));
                yield return wait;
                App.I.Confirm(Loc.T("reset_confirm"), null);
                yield return wait;
                ScreenCapture.CaptureScreenshot(P("14_confirm"));
                yield return wait;
            }
            foreach (var p in added) Photos.Delete(p);
            SaveSystem.ResetProgress();
            SaveSystem.Data.seenTips.Clear();
            SaveSystem.Save();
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
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            CanvasRect = (RectTransform)go.transform;

            // Background: solid + scrolling pattern + vignette.
            var bg = UIKit.Img(CanvasRect, Art.Ui("white"), "BG", false, Art.Theme.Background);
            bg.preserveAspect = false;
            bg.rectTransform.Stretch();
            var patRt = UIKit.Rect("Pattern", CanvasRect).Stretch();
            bgPattern = patRt.gameObject.AddComponent<RawImage>();
            var pat = Art.Ui("bg_pattern");
            if (pat != null) bgPattern.texture = pat.texture;
            bgPattern.raycastTarget = false;
            var vig = UIKit.Img(CanvasRect, Art.Ui("vignette"), "Vignette", false, new Color(1, 1, 1, 0.9f));
            vig.preserveAspect = false;
            vig.rectTransform.Stretch();

            var safe = UIKit.Rect("Safe", CanvasRect).Stretch();
            safe.gameObject.AddComponent<SafeArea>();
            ScreensRoot = UIKit.Rect("Screens", safe).Stretch();
            DialogRoot = UIKit.Rect("Dialogs", CanvasRect).Stretch();
            OverlayRoot = UIKit.Rect("Overlay", CanvasRect).Stretch();
        }

        private void Update()
        {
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

        public void OpenLevel(int level)
        {
            Show(Game);
            Game.StartLevel(level);
        }

        // ------------------------------------------------------------ dialogs & toasts

        internal void Register(Dialog d) => dialogs.Add(d);
        internal void Unregister(Dialog d) => dialogs.Remove(d);
        public bool HasDialog => dialogs.Count > 0;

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
            if (paused && !touring) { SaveSystem.Save(); Game?.AutoPause(); }
        }

        private void OnApplicationQuit() => SaveSystem.Save();
    }
}
