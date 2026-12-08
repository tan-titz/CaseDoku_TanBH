using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Turns CaseDoku's Firebase analytics (assembly CaseDoku.Firebase) on when the Firebase Analytics SDK is in the
// project and off when it is not, by the CASEDOKU_FIREBASE scripting define (Android, iOS, Standalone). Needed
// because Firebase is usually imported as a .unitypackage, which an asmdef's version define cannot see.
// If Firebase is removed and the build stops on CaseDoku.Firebase errors, delete CASEDOKU_FIREBASE by hand in
// Project Settings > Player > Scripting Define Symbols.
[InitializeOnLoad]
internal static class FirebaseDefine
{
    private const string Define = "CASEDOKU_FIREBASE";

    private static readonly NamedBuildTarget[] Targets =
        { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone };

    static FirebaseDefine() => EditorApplication.delayCall += Sync;

    private static void Sync()
    {
        bool installed = Type.GetType("Firebase.Analytics.FirebaseAnalytics, Firebase.Analytics") != null;
        foreach (NamedBuildTarget target in Targets)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out string[] defines);
            if (defines.Contains(Define) == installed) continue;
            string[] next = installed ? defines.Append(Define).ToArray() : defines.Where(d => d != Define).ToArray();
            PlayerSettings.SetScriptingDefineSymbols(target, next);
            Debug.Log($"[CaseDoku] Firebase Analytics {(installed ? "found" : "not found")}: {Define} {(installed ? "added to" : "removed from")} {target.TargetName}");
        }
    }
}
