using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CaseDoku.LevelEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Plays one case in the game scene (Main) on a copy of the save, which is put back when Play stops:
//   CaseDoku > Play > Play case...   pick any case, draft or Daily case by id;
//   the Level Editor's Play in Unity  writes Library/LevelEditorPlay.json and calls LevelEditorApp.PlayCaseFile.
// GameController.Begin opens the case (SessionState key below) straight away, skipping Home, Resume and the guide.
[InitializeOnLoad]
public static class PlayCase
{
    public const string CaseKey = "CaseDoku.PlayCase.Json";      // read once by GameController in Play mode
    private const string PendingKey = "CaseDoku.PlayCase.Pending"; // waiting for Play mode to stop first
    private const string MainScene = "Assets/_Project/Scenes/Main.unity";

    static PlayCase()
    {
        LevelEditorApp.PlayCaseFile = Play;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetString(PendingKey, "") != "")
                EditorApplication.delayCall += StartPending;
        };
    }

    public static void Play(string casePath)
    {
        SessionState.SetString(PendingKey, File.ReadAllText(casePath));
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false; // EnteredEditMode starts it
        else StartPending();
    }

    private static void StartPending()
    {
        string json = SessionState.GetString(PendingKey, "");
        SessionState.EraseString(PendingKey);
        if (json == "" || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorSceneManager.GetActiveScene().path != MainScene)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(MainScene);
        }
        SessionState.SetString(CaseKey, json);
        PlayButtons.PlayWithSaveCopy();
    }

    [MenuItem("CaseDoku/Play/Play case…", priority = 2)]
    private static void OpenWindow() => EditorWindow.GetWindow<PlayCaseWindow>(true, "Play case", true);

    [MenuItem("CaseDoku/Play/Play case…", true)]
    private static bool CanOpen() => !EditorApplication.isPlayingOrWillChangePlaymode;
}

// The case list for CaseDoku > Play > Play case...: type part of an id, click a case.
public class PlayCaseWindow : EditorWindow
{
    private string _query = "";
    private Vector2 _scroll;
    private List<string> _files;

    private void OnEnable()
    {
        string project = Path.Combine(Application.dataPath, "_Project");
        _files = new[] { "Data/Cases", "Dev/Drafts", "Data/Daily" }
            .Select(f => Path.Combine(project, f))
            .Where(Directory.Exists)
            .SelectMany(d => Directory.GetFiles(d, "*.json").OrderBy(f => f, StringComparer.Ordinal))
            .ToList();
        minSize = new Vector2(360, 420);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Plays the case in Main on a copy of your save.", EditorStyles.wordWrappedMiniLabel);
        GUI.SetNextControlName("query");
        _query = EditorGUILayout.TextField("Case id", _query);
        EditorGUI.FocusTextInControl("query");
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        int shown = 0;
        foreach (string f in _files)
        {
            string id = Path.GetFileNameWithoutExtension(f);
            if (_query != "" && id.IndexOf(_query, StringComparison.OrdinalIgnoreCase) < 0) continue;
            string folder = Path.GetFileName(Path.GetDirectoryName(f));
            if (GUILayout.Button(folder == "Cases" ? id : $"{id}   ({folder.ToLowerInvariant()})", EditorStyles.miniButton))
            {
                Close();
                PlayCase.Play(f);
                GUIUtility.ExitGUI();
            }
            if (++shown >= 200) break;
        }
        EditorGUILayout.EndScrollView();
    }
}
