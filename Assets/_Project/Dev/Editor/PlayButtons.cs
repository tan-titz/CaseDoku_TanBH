using System.IO;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

// Two Play buttons next to Unity's own (also under CaseDoku/Play):
//   New player - plays with no save, as on a fresh install (tutorial, first case free). The real save is moved to
//                Library/CaseDokuSaveBackup first and put back when Play stops, or on the next editor start if Unity
//                closed during play.
//   My save    - plays with the save as it is.
[InitializeOnLoad]
public static class PlayButtons
{
    private const string NewPlayerPath = "CaseDoku/Play New Player";
    private const string MySavePath = "CaseDoku/Play My Save";
    private const string PendingKey = "CaseDoku.PlayButtons.RestorePending"; // EditorPrefs: survives a crash
    private static readonly string[] SaveFiles = { "progress.json", "progress.json.bak", "progress.json.tmp" };

    private static string SaveFolder => Application.persistentDataPath;
    private static string BackupFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/CaseDokuSaveBackup"));

    static PlayButtons()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        // Unity closed while a new-player run was playing: the real save is still in the backup.
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) RestoreSave();
        };
    }

    [MainToolbarElement(NewPlayerPath, defaultDockPosition = MainToolbarDockPosition.Middle)]
    private static MainToolbarElement NewPlayerButton() =>
        new MainToolbarButton(new MainToolbarContent("New player", "Play with no save, as on a fresh install. Your save comes back when Play stops."),
            PlayAsNewPlayer) { enabled = !EditorApplication.isPlaying };

    [MainToolbarElement(MySavePath, defaultDockPosition = MainToolbarDockPosition.Middle)]
    private static MainToolbarElement MySaveButton() =>
        new MainToolbarButton(new MainToolbarContent("My save", "Play with the current save."),
            PlayWithMySave) { enabled = !EditorApplication.isPlaying };

    [MenuItem("CaseDoku/Play/New player (no save)", priority = 0)]
    private static void PlayAsNewPlayer()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorPrefs.GetBool(PendingKey)) RestoreSave(); // never stack backups over a real save
        Directory.CreateDirectory(BackupFolder);
        foreach (string name in SaveFiles)
        {
            string from = Path.Combine(SaveFolder, name);
            string to = Path.Combine(BackupFolder, name);
            if (File.Exists(to)) File.Delete(to);
            if (File.Exists(from)) File.Move(from, to);
        }
        EditorPrefs.SetBool(PendingKey, true);
        Debug.Log("[CaseDoku] Playing as a new player; your save is kept in " + BackupFolder);
        EditorApplication.isPlaying = true;
    }

    // Plays on a copy of the save (PlayCase: a case from the Level Editor): the real save comes back when Play stops.
    public static void PlayWithSaveCopy()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorPrefs.GetBool(PendingKey)) RestoreSave();
        Directory.CreateDirectory(BackupFolder);
        foreach (string name in SaveFiles)
        {
            string from = Path.Combine(SaveFolder, name);
            string to = Path.Combine(BackupFolder, name);
            if (File.Exists(to)) File.Delete(to);
            if (File.Exists(from)) File.Copy(from, to);
        }
        EditorPrefs.SetBool(PendingKey, true);
        EditorApplication.isPlaying = true;
    }

    [MenuItem("CaseDoku/Play/My save", priority = 1)]
    private static void PlayWithMySave()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.isPlaying = true;
    }

    [MenuItem("CaseDoku/Play/New player (no save)", true)]
    [MenuItem("CaseDoku/Play/My save", true)]
    private static bool CanPlay() => !EditorApplication.isPlayingOrWillChangePlaymode;

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredEditMode) RestoreSave();
        if (change == PlayModeStateChange.EnteredPlayMode || change == PlayModeStateChange.EnteredEditMode)
        {
            MainToolbar.Refresh(NewPlayerPath);
            MainToolbar.Refresh(MySavePath);
        }
    }

    // Drops the new player's save and puts the real one back.
    private static void RestoreSave()
    {
        if (!EditorPrefs.GetBool(PendingKey)) return;
        foreach (string name in SaveFiles)
        {
            string live = Path.Combine(SaveFolder, name);
            string kept = Path.Combine(BackupFolder, name);
            if (File.Exists(live)) File.Delete(live);
            if (File.Exists(kept)) File.Move(kept, live);
        }
        EditorPrefs.DeleteKey(PendingKey);
        Debug.Log("[CaseDoku] Your save is back.");
    }
}
