using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>Makes the game: a phone build, and a test build for this computer that can play itself (see Tests/Play).</summary>
    public static class Build
    {
        const string Out = "Builds/";

        /// several jobs in one start of the editor:  -executeMethod Sapuwa.EditorTools.Build.Steps -steps WorldBuilder.Collisions,Build.TestPlayer
        public static void Steps()
        {
            var a = System.Environment.GetCommandLineArgs();
            foreach (string s in a[System.Array.IndexOf(a, "-steps") + 1].Split(','))
            {
                string[] p = s.Split('.');
                var t = System.Diagnostics.Stopwatch.StartNew();
                typeof(Build).Assembly.GetType("Sapuwa.EditorTools." + p[0], true).GetMethod(p[1]).Invoke(null, null);
                Debug.Log($"DATA step {s}: {t.Elapsed.TotalSeconds:0} s");
            }
        }

        [MenuItem("Sapuwa/Build/Test player (Linux)")]
        public static void TestPlayer()
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            Make(BuildTarget.StandaloneLinux64, Out + "Test/Sapuwa_Test.x86_64", BuildOptions.Development, "SAPUWA_PLAYTEST");
        }

        [MenuItem("Sapuwa/Build/Android APK")]
        public static void Android()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            Make(BuildTarget.Android, Out + "Sapuwa.apk", BuildOptions.CompressWithLz4HC);
        }

        static void Make(BuildTarget target, string file, BuildOptions options, params string[] defines)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { WorldBuilder.Scene }, locationPathName = file, target = target, options = options, extraScriptingDefines = defines,
            });
            var s = r.summary;
            Debug.Log($"DATA build {s.result} {target}: {s.totalSize / 1048576f:0.0} MB in {s.totalTime.TotalSeconds:0} s, {s.totalErrors} errors, {s.totalWarnings} warnings");
            foreach (var a in r.packedAssets.SelectMany(p => p.contents).GroupBy(c => c.sourceAssetPath).Select(g => (g.Key, size: g.Sum(c => (long)c.packedSize))).OrderByDescending(x => x.size).Take(25))
                Debug.Log($"DATA   {a.size / 1048576f,6:0.00} MB  {a.Key}");
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
