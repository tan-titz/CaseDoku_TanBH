using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

// CaseDoku > Level Editor > Run in Unity: plays the Level Editor scene, then brings back the scene that was open
// (usually Main) when Play stops.
[InitializeOnLoad]
public static class LevelEditorMenu
{
    private const string ReturnKey = "CaseDoku.LevelEditor.ReturnScene";

    static LevelEditorMenu()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            string back = SessionState.GetString(ReturnKey, "");
            if (back == "") return;
            SessionState.EraseString(ReturnKey);
            if (File.Exists(back)) EditorSceneManager.OpenScene(back);
        };
    }

    [MenuItem("CaseDoku/Level Editor/Run in Unity", priority = 0)]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string current = EditorSceneManager.GetActiveScene().path;
        if (!File.Exists(LevelEditorBuilder.ScenePath)) LevelEditorBuilder.BuildScene();
        if (current != LevelEditorBuilder.ScenePath)
        {
            SessionState.SetString(ReturnKey, current);
            EditorSceneManager.OpenScene(LevelEditorBuilder.ScenePath);
        }
        EditorApplication.EnterPlaymode();
    }
}
