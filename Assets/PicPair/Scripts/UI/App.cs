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

            Photos = new PhotoStore();
            Photos.Load();

            EnsureCamera();
            EnsureEventSystem();
            BuildCanvas();
            AudioFx.Create(transform);
            AudioFx.RefreshMusic();

            Menu = ScreenBase.Create<MenuScreen>(ScreensRoot);
            Levels = ScreenBase.Create<LevelMapScreen>(ScreensRoot);
            Game = ScreenBase.Create<GameScreen>(ScreensRoot);
            PhotosPage = ScreenBase.Create<PhotosScreen>(ScreensRoot);
            Show(Menu, false);

            var args = System.Environment.GetCommandLineArgs();
            int shotIdx = System.Array.IndexOf(args, "-picpair-shots");
            if (shotIdx >= 0 && shotIdx + 1 < args.Length) StartCoroutine(Screenshots(args[shotIdx + 1]));
        }

        /// <summary>Dev aid: "-picpair-shots &lt;folder&gt;" walks through the screens and saves PNGs, then quits.</summary>
        private System.Collections.IEnumerator Screenshots(string folder)
        {
            System.IO.Directory.CreateDirectory(folder);
            var wait = new WaitForSecondsRealtime(1.6f);
            var args = System.Environment.GetCommandLineArgs();
            int photoIdx = System.Array.IndexOf(args, "-picpair-photo");
            var added = new List<Photo>();
            if (photoIdx >= 0 && photoIdx + 1 < args.Length)
            {
                var tex = ImageUtil.LoadFile(args[photoIdx + 1]);
                if (tex != null && Photos.Add(tex, out _)) added.Add(Photos.Photos[Photos.Photos.Count - 1]);
                if (tex != null) Destroy(tex);
            }
            yield return wait;
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "1_menu.png"));
            yield return wait;
            Show(Levels);
            yield return wait;
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "2_levels.png"));
            yield return wait;
            SaveSystem.Data.seenTips.Add(1);
            OpenLevel(7);
            yield return new WaitForSecondsRealtime(2.5f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "3_game.png"));
            yield return wait;
            Game.DebugPlayOneMatch();
            yield return new WaitForSecondsRealtime(0.12f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "4_match.png"));
            yield return wait;
            Game.DebugHint();
            Game.DebugSelectAny();
            yield return new WaitForSecondsRealtime(0.5f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "5_hint.png"));
            yield return wait;
            OpenLevel(23);
            yield return new WaitForSecondsRealtime(2.5f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "6_level23.png"));
            yield return wait;
            CloseAllDialogs();
            yield return new WaitForSecondsRealtime(0.5f);
            Dialog.Create<SettingsDialog>();
            yield return wait;
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "7_settings.png"));
            yield return wait;
            CloseAllDialogs();
            yield return new WaitForSecondsRealtime(0.5f);
            Game.DebugWin();
            yield return new WaitForSecondsRealtime(2.5f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "8_win.png"));
            yield return wait;
            CloseAllDialogs();
            Show(PhotosPage);
            yield return wait;
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "9_photos.png"));
            yield return wait;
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
            cam.backgroundColor = new Color32(47, 87, 184, 255);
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
            var bg = UIKit.Img(CanvasRect, Art.Ui("white"), "BG", false, new Color32(47, 87, 184, 255));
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

        private void OnApplicationPause(bool paused)
        {
            if (paused) { SaveSystem.Save(); Game?.AutoPause(); }
        }

        private void OnApplicationQuit() => SaveSystem.Save();
    }
}
