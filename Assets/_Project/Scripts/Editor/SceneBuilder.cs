using System.Collections.Generic;
using System.Linq;
using CaseDoku.Core;
using CaseDoku.Game;
using CaseDoku.UI;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static UiKit;

// CaseDoku > Build Scene: builds every UI prefab (one builder per screen under Editor/Build), registers the
// windows in Addressables and creates the Main scene. Prefabs and scene are outputs of these files:
// change the look in the builders, not by hand in the prefabs.
public static class SceneBuilder
{
    private const string ScenePath = "Assets/_Project/Scenes/Main.unity";
    private const string CaseFolder = "Assets/_Project/Data/Cases";
    private const string DailyFolder = "Assets/_Project/Data/Daily";
    private const string StringsPath = "Assets/_Project/Data/Strings.csv";
    private const string StoriesPath = "Assets/_Project/Data/Stories.json";
    private const string SfxFolder = "Assets/_Project/Audio/Sfx";
    private const string MusicFile = "Assets/_Project/Audio/Music/bgm_placeholder.ogg";

    [MenuItem("CaseDoku/Build Scene")]
    public static void BuildScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("CaseDoku", "Stop Play mode before building the scene.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        AssetDatabase.Refresh();
        SkinBuilder.Build(false); // new sprites and fonts land in the Theme
        Theme theme = AssetDatabase.LoadAssetAtPath<Theme>(SkinBuilder.ThemePath);

        var strings = AssetDatabase.LoadAssetAtPath<TextAsset>(StringsPath);
        Strings.Load(strings.text); // prefab texts show the English string in the editor
        Begin(theme);
        EnsureFolder("Assets/_Project/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CellView cell = BoardPrefabBuilder.BuildCell();
        ChipView chip = BoardPrefabBuilder.BuildChip();
        ClueRowView clueRow = BoardPrefabBuilder.BuildClueRow();
        HintChipView hintChip = BoardPrefabBuilder.BuildHintChip();
        UIBaseWindow[] windows =
        {
            MainWindowBuilder.Build(),
            MenuPopupBuilder.BuildSettings(),
            HowToPlayBuilder.Build(),
            TutorialBuilder.Build(),
            MenuPopupBuilder.BuildHearts(),
            MenuPopupBuilder.BuildHints(),
            MenuPopupBuilder.BuildDailyReward(),
            MenuPopupBuilder.BuildRankUp(),
            CollectionBuilder.BuildCollection(),
            CollectionBuilder.BuildNewSuspect(),
            StoryPopupBuilder.BuildPlot(),
            StoryPopupBuilder.BuildNewStory(),
            GameScreenBuilder.Build(cell, chip, clueRow, hintChip),
            GameScreenBuilder.BuildMenu(),
            ResultScreenBuilder.Build(cell, false),
            ResultScreenBuilder.Build(cell, true),
            ConfirmDialogBuilder.Build(),
            MenuPopupBuilder.BuildAdPreview(),
        };
        RegisterWindows(windows);

        BuildSceneObjects(theme, strings);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("<color=green><b>[CaseDoku] Scene built:</b></color> " + ScenePath + " - press Play.");
    }

    // The Input System package's DefaultInputActions asset: its UI map, plus the action references the importer makes
    // for each action (what the module's Inspector does when an asset is picked; that editor class is internal).
    private const string UiActionsPath = "Packages/com.unity.inputsystem/InputSystem/Plugins/PlayerInput/DefaultInputActions.inputactions";

    private static void AssignUiActions(InputSystemUIInputModule module)
    {
        var refs = AssetDatabase.LoadAllAssetsAtPath(UiActionsPath).OfType<InputActionReference>().ToList();
        InputActionReference Find(string action) => refs.First(r => r.action.actionMap.name == "UI" && r.action.name == action);
        module.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(UiActionsPath);
        module.point = Find("Point");
        module.leftClick = Find("Click");
        module.rightClick = Find("RightClick");
        module.middleClick = Find("MiddleClick");
        module.scrollWheel = Find("ScrollWheel");
        module.move = Find("Navigate");
        module.submit = Find("Submit");
        module.cancel = Find("Cancel");
        module.trackedDevicePosition = Find("TrackedDevicePosition");
        module.trackedDeviceOrientation = Find("TrackedDeviceOrientation");
    }

    private static void BuildSceneObjects(Theme theme, TextAsset strings)
    {
        var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var camera = cameraGo.AddComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = theme.colors.bg;
        cameraGo.transform.position = new Vector3(0f, 0f, -10f);
        cameraGo.AddComponent<AudioListener>();

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
        // The package's own UI actions asset, as when the module is added in the Inspector. Not AssignDefaultActions():
        // it keeps a runtime-made asset in a static that the new scene unloads, so a second Build Scene in a row threw.
        var module = eventSystem.AddComponent<InputSystemUIInputModule>();
        AssignUiActions(module);

        var uiRoot = new GameObject("UIRoot", typeof(RectTransform));
        var canvas = uiRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = uiRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f; // width fixed; taller phones get a taller clue notebook
        uiRoot.AddComponent<GraphicRaycaster>();

        Image background = AddImage("Background", uiRoot.transform, theme.colors.bg);
        Stretch(background.rectTransform);
        RectTransform windowLayer = AddRect("WindowLayer", uiRoot.transform);
        Stretch(windowLayer);
        // Screens stay clear of the camera cut-out and gesture bar; popups keep the whole screen so their dim covers it.
        windowLayer.gameObject.AddComponent<SafeAreaFitter>();
        RectTransform popupLayer = AddRect("PopupLayer", uiRoot.transform);
        Stretch(popupLayer);
        RectTransform fxLayer = AddRect("FxLayer", uiRoot.transform); // rewards flying between windows
        Stretch(fxLayer);
        fxLayer.gameObject.AddComponent<RewardFly>();
        LoadingScreen loading = LoadingScreenBuilder.Build(uiRoot.transform); // last child: above every layer

        var uiManager = new GameObject("UIManager").AddComponent<UIManager>();
        Wire(uiManager, "_windowLayer", windowLayer);
        Wire(uiManager, "_popupLayer", popupLayer);

        BuildSoundPlayer();

        var flow = new GameObject("GameController").AddComponent<GameController>();
        var app = new GameObject("AppRoot").AddComponent<AppRoot>();
        WireArray(app, "_cases", JsonFiles(CaseFolder));
        WireArray(app, "_daily", JsonFiles(DailyFolder));
        Wire(app, "_stories", AssetDatabase.LoadAssetAtPath<TextAsset>(StoriesPath));
        Wire(app, "_ui", uiManager);
        Wire(app, "_loading", loading);
        Wire(app, "_theme", theme);
        Wire(app, "_strings", strings);
        Wire(app, "_flow", flow);
    }

    private static TextAsset[] JsonFiles(string folder) =>
        AssetDatabase.IsValidFolder(folder)
            ? AssetDatabase.FindAssets("t:TextAsset", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".json"))
                .OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .ToArray()
            : new TextAsset[0];

    private static void BuildSoundPlayer()
    {
        // Files are loudness-matched when they are added (taps about -20 dB, feedback -19, big moments -16),
        // so Volume only fine-tunes. Haptic: the vibration that goes with the sound. Where each file came from: Audio/SOURCES.md.
        var sounds = new (Sfx id, float volume, float jitter, bool duck, Haptic haptic, string[] files)[]
        {
            (Sfx.Click, 1f, 0.04f, false, Haptic.None, new[] { "click" }),
            (Sfx.Chip, 1f, 0.05f, false, Haptic.None, new[] { "chip_pick" }),
            (Sfx.Tool, 1f, 0.03f, false, Haptic.None, new[] { "tool_switch" }),
            (Sfx.Mark, 1f, 0.06f, false, Haptic.Light, new[] { "mark_pencil_1", "mark_pencil_2", "mark_pencil_3", "mark_pencil_4" }),
            (Sfx.Unmark, 1f, 0.05f, false, Haptic.None, new[] { "unmark" }),
            (Sfx.Place, 1f, 0.05f, false, Haptic.Light, new[] { "character_place" }),
            (Sfx.Wrong, 1f, 0.03f, false, Haptic.Medium, new[] { "mark_wrong" }),
            (Sfx.Hint, 1f, 0f, false, Haptic.Light, new[] { "use_hint" }),
            (Sfx.Board, 1f, 0f, false, Haptic.None, new[] { "board_enter" }),
            (Sfx.CaseOpen, 1f, 0.04f, false, Haptic.None, new[] { "case_open" }),
            (Sfx.HardCase, 1f, 0f, true, Haptic.Heavy, new[] { "hard_case" }),
            (Sfx.Win, 1f, 0f, true, Haptic.Success, new[] { "win_1", "win_2" }),
            (Sfx.Fail, 1f, 0f, true, Haptic.Failure, new[] { "fail" }),
            (Sfx.PopupOpen, 0.8f, 0.03f, false, Haptic.None, new[] { "popup_open" }),
            (Sfx.PopupClose, 0.8f, 0.03f, false, Haptic.None, new[] { "popup_close" }),
            (Sfx.Reward, 1f, 0f, false, Haptic.None, new[] { "reward" }),
            (Sfx.RewardLand, 1f, 0.05f, false, Haptic.Light, new[] { "reward_land" }),
            (Sfx.Gift, 1f, 0f, false, Haptic.Medium, new[] { "gift_open" }),
            (Sfx.Purchase, 1f, 0f, true, Haptic.Medium, new[] { "purchase" }),
            (Sfx.Unlock, 1f, 0f, true, Haptic.Medium, new[] { "unlock" }),
            (Sfx.NewChapter, 1f, 0f, true, Haptic.Medium, new[] { "new_chapter" }),
            (Sfx.Streak, 1f, 0f, true, Haptic.Medium, new[] { "streak_up" }),
        };

        var go = new GameObject("SoundPlayer");
        var player = go.AddComponent<SoundPlayer>();
        var so = new SerializedObject(player);
        SerializedProperty entries = Require(so, "_sounds");
        entries.arraySize = 0;
        foreach (var s in sounds)
        {
            entries.InsertArrayElementAtIndex(entries.arraySize);
            SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
            entry.FindPropertyRelative("Id").intValue = (int)s.id;
            entry.FindPropertyRelative("Volume").floatValue = s.volume;
            entry.FindPropertyRelative("PitchJitter").floatValue = s.jitter;
            entry.FindPropertyRelative("DucksMusic").boolValue = s.duck;
            entry.FindPropertyRelative("Haptic").intValue = (int)s.haptic;
            SerializedProperty clips = entry.FindPropertyRelative("Clips");
            clips.arraySize = s.files.Length;
            for (int i = 0; i < s.files.Length; i++)
                clips.GetArrayElementAtIndex(i).objectReferenceValue = LoadClip(SfxFolder + "/" + s.files[i] + ".wav");
        }
        Require(so, "_music").objectReferenceValue = LoadClip(MusicFile);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static AudioClip LoadClip(string path)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogWarning("[CaseDoku] Missing sound " + path);
        return clip;
    }

    // UIManager loads a window by its UiName, so that is each prefab's Addressables address.
    private static void RegisterWindows(IEnumerable<UIBaseWindow> windows)
    {
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
        AddressableAssetGroup group = settings.DefaultGroup;

        // Drop entries whose prefab no longer exists.
        foreach (AddressableAssetEntry stale in group.entries.Where(e => string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(e.guid))).ToList())
            group.RemoveAssetEntry(stale);

        foreach (UIBaseWindow window in windows)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(window));
            settings.CreateOrMoveEntry(guid, group).address = window.UiName.ToString();
        }
        EditorUtility.SetDirty(group);
        EditorUtility.SetDirty(settings);
    }

    private static void AddSceneToBuildSettings(string path)
    {
        var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(path, true) };
        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            if (existing.path != path && System.IO.File.Exists(existing.path)) scenes.Add(existing);
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
