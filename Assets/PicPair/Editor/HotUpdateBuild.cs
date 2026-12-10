using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HybridCLR;
using HybridCLR.Commands;
using HybridCLR.Installer;
using HybridCLR.Settings;
using UnityEditor;
using UnityEngine;

namespace PicPair.EditorTools
{
    /// <summary>
    /// Android builds run the game code (PicPair.Core + PicPair) through HybridCLR, so code updates ("patches")
    /// download in the game with no reinstall. See PicPair.Boot.Boot for the phone side.
    /// </summary>
    public static class HotUpdateBuild
    {
        public static readonly string[] HotAssemblies = { "PicPair.Core", "PicPair" };
        private const string HotDir = "Assets/StreamingAssets/hot";

        /// <summary>Settings + the one-time HybridCLR install (a patched copy of il2cpp under HybridCLRData/).</summary>
        public static void Ensure(bool enable)
        {
            var s = HybridCLRSettings.instance;
            s.enable = enable;
            s.hotUpdateAssemblies = HotAssemblies;
            s.hybridclrRepoURL = "https://github.com/focus-creative-games/hybridclr";
            s.il2cppPlusRepoURL = "https://github.com/focus-creative-games/il2cpp_plus";
            HybridCLRSettings.Save();
            if (!enable) return;
            var installer = new InstallerController();
            if (!installer.HasInstalledHybridCLR())
            {
                Debug.Log("[PicPair] Installing HybridCLR...");
                installer.InstallDefaultHybridCLR();
            }
        }

        /// <summary>Generates what HybridCLR needs and puts the game code + AOT metadata in StreamingAssets/hot.</summary>
        public static void PrepareAndroid()
        {
            Ensure(true);
            PrebuildCommand.GenerateAll();
            var target = BuildTarget.Android;
            CompileDllCommand.CompileDll(target, false);
            if (Directory.Exists(HotDir)) Directory.Delete(HotDir, true);
            Directory.CreateDirectory(HotDir + "/aot");
            string hot = SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target);
            foreach (var a in HotAssemblies)
                File.Copy($"{hot}/{a}.dll", $"{HotDir}/{a}.dll.bytes", true);

            string refs = File.ReadAllText(Path.Combine(Application.dataPath, HybridCLRSettings.instance.outputAOTGenericReferenceFile));
            var block = Regex.Match(refs, @"PatchedAOTAssemblyList\s*=\s*new List<string>\s*\{(.*?)\}", RegexOptions.Singleline).Groups[1].Value;
            var aot = Regex.Matches(block, "\"([^\"]+\\.dll)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
            string stripped = SettingsUtil.GetAssembliesPostIl2CppStripDir(target);
            var copied = aot.Where(d => File.Exists($"{stripped}/{d}")).ToList();
            foreach (var d in copied) File.Copy($"{stripped}/{d}", $"{HotDir}/aot/{d}.bytes", true);
            File.WriteAllText($"{HotDir}/aot.txt", string.Join("\n", copied));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[PicPair] Hot code ready: " + string.Join(", ", HotAssemblies) + "; AOT metadata: " + string.Join(", ", copied));
        }

        /// <summary>Compiles only the game code, for a patch on top of the current APK.</summary>
        public static string[] CompilePatch(string outDir)
        {
            Ensure(true);
            CompileDllCommand.CompileDll(BuildTarget.Android, false);
            string hot = SettingsUtil.GetHotUpdateDllsOutputDirByTarget(BuildTarget.Android);
            if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
            Directory.CreateDirectory(outDir);
            return HotAssemblies.Select(a =>
            {
                File.Copy($"{hot}/{a}.dll", $"{outDir}/{a}.dll.bytes", true);
                return a + ".dll.bytes";
            }).ToArray();
        }
    }
}
