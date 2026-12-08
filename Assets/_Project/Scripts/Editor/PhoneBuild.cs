using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// CaseDoku > Build > Android APK: a clean test build for a phone (no development watermark, debug keystore).
// Steps: switch to Android if needed (the build resumes by itself after the domain reload), clean and rebuild the
// Addressables content, then build the player from scratch into Builds/Android/CaseDoku_<date>.apk.
// Batch mode (Unity closed): Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod PhoneBuild.BuildApkBatch
[InitializeOnLoad]
public static class PhoneBuild
{
    private const string Scene = "Assets/_Project/Scenes/Main.unity";
    private const string DefaultPackage = "com.casedoku.game";
    private const string PendingKey = "CaseDoku.PhoneBuild.Pending";

    static PhoneBuild()
    {
        if (!SessionState.GetBool(PendingKey, false)) return;
        SessionState.EraseBool(PendingKey);
        EditorApplication.delayCall += () => Build();
    }

    [MenuItem("CaseDoku/Build/Android APK")]
    public static void BuildApk()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            SessionState.SetBool(PendingKey, true);
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                SessionState.EraseBool(PendingKey);
                Debug.LogError("[PhoneBuild] Could not switch to Android. Is the Android module installed?");
            }
            return; // resumes in the static constructor after the reload
        }
        Build();
    }

    public static void BuildApkBatch()
    {
        string path = Build();
        if (path == null) EditorApplication.Exit(1);
    }

    private static string Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            Debug.LogError("[PhoneBuild] Active build target is not Android.");
            return null;
        }

        if (string.IsNullOrEmpty(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)))
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, DefaultPackage);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = false;

        AddressableAssetSettings.CleanPlayerContent();
        AddressableAssetSettings.BuildPlayerContent(out var content);
        if (!string.IsNullOrEmpty(content.Error))
        {
            Debug.LogError("[PhoneBuild] Addressables build failed: " + content.Error);
            return null;
        }

        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Android"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, $"CaseDoku_{DateTime.Now:yyyyMMdd_HHmm}.apk");

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = path,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.CleanBuildCache,
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"[PhoneBuild] Build {report.summary.result}: {report.summary.totalErrors} error(s).");
            return null;
        }
        Debug.Log($"[PhoneBuild] OK {path} ({report.summary.totalSize / (1024f * 1024f):0.0} MB, {report.summary.totalTime:mm\\:ss})");
        if (!Application.isBatchMode) EditorUtility.RevealInFinder(path);
        return path;
    }
}
