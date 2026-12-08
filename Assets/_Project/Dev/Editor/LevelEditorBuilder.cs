using System.Collections.Generic;
using System.Linq;
using CaseDoku.Core;
using CaseDoku.Game;
using CaseDoku.LevelEditor;
using CaseDoku.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static UiKit;

// CaseDoku > Level Editor > Build Scene: the Level Editor scene (Figma page "Level Editor (tool)", LE01-LE03), laid out
// on a 1920 x 1080 canvas with the game's skin. Like the game scene it is an output of this file: change the layout
// here, not in the scene. The scene is not in the game's build list: the tool runs only in the Editor.
public static class LevelEditorBuilder
{
    public const string ScenePath = "Assets/_Project/Dev/Scenes/LevelEditor.unity";
    private const string CellPrefabPath = PrefabFolder + "/CellView.prefab";

    private static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

    [MenuItem("CaseDoku/Level Editor/Build Scene", priority = 20)]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("CaseDoku", "Stop Play mode before building the Level Editor scene.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildScene();
        Debug.Log("<color=green><b>[CaseDoku] Level Editor scene built:</b></color> " + ScenePath + " - press Play.");
    }

    // Builds without asking about unsaved scenes (Build asks first).
    public static void BuildScene()
    {
        Theme theme = AssetDatabase.LoadAssetAtPath<Theme>(SkinBuilder.ThemePath);
        if (theme == null || theme.body == null) { SkinBuilder.Build(false); theme = AssetDatabase.LoadAssetAtPath<Theme>(SkinBuilder.ThemePath); }
        EnsureFolder("Assets/_Project/Dev/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // Loaded after NewScene, which unloads assets nothing references yet.
        theme = AssetDatabase.LoadAssetAtPath<Theme>(SkinBuilder.ThemePath);
        Begin(theme);
        CellView cell = AssetDatabase.LoadAssetAtPath<CellView>(CellPrefabPath);
        if (cell == null) cell = BoardPrefabBuilder.BuildCell();
        RectTransform root = SceneRoot(theme);
        var app = new GameObject("LevelEditor").AddComponent<LevelEditorApp>();
        Wire(app, "_theme", theme);

        TopBar(root, app);
        LeftPanel(root, app);
        Centre(root, app, cell);
        RightPanel(root, app);
        OpenDialog(root, app);
        Wire(app, "_menu", Menu(root));

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
    }

    private static RectTransform SceneRoot(Theme theme)
    {
        var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var camera = cameraGo.AddComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = theme.colors.bg;
        cameraGo.transform.position = new Vector3(0f, 0f, -10f);

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
        var module = eventSystem.AddComponent<InputSystemUIInputModule>();
        const string actions = "Packages/com.unity.inputsystem/InputSystem/Plugins/PlayerInput/DefaultInputActions.inputactions";
        var refs = AssetDatabase.LoadAllAssetsAtPath(actions).OfType<InputActionReference>().ToList();
        InputActionReference Find(string a) => refs.First(r => r.action.actionMap.name == "UI" && r.action.name == a);
        module.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(actions);
        module.point = Find("Point");
        module.leftClick = Find("Click");
        module.rightClick = Find("RightClick");
        module.middleClick = Find("MiddleClick");
        module.scrollWheel = Find("ScrollWheel");
        module.move = Find("Navigate");
        module.submit = Find("Submit");
        module.cancel = Find("Cancel");

        var uiRoot = new GameObject("UIRoot", typeof(RectTransform));
        uiRoot.layer = LayerMask.NameToLayer("UI");
        var canvas = uiRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = uiRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f; // a desktop window: keep the height, wider windows get side margins
        uiRoot.AddComponent<GraphicRaycaster>();

        Image background = AddImage("Background", uiRoot.transform, theme.colors.bg);
        Stretch(background.rectTransform);
        // Everything is laid out on a 1920 x 1080 page centred in the window.
        RectTransform page = AddRect("Page", uiRoot.transform);
        Center(page, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        return page;
    }

    // ── Top bar and banner ──

    private static void TopBar(RectTransform root, LevelEditorApp app)
    {
        Image bar = AddImage("TopBar", root, T.colors.ink);
        Place(bar, 0, 0, 1920, 72);
        Text(bar.transform, "Logo", "CaseDoku", FontRole.Title, 34, T.colors.surface, 24, 12, 180, 48);
        Text(bar.transform, "Tool", "Level Editor", FontRole.BodyBold, 27, T.colors.sel, 210, 16, 200, 40);

        Button caseButton = AddButton(bar.transform, "CaseButton", 400, 12, 420, 48, "card_flat");
        TextMeshProUGUI caseName = Text(caseButton.transform, "Name", "", FontRole.Label, 23, T.colors.ink, 16, 0, 360, 48);
        Chevron(caseButton.transform, 388, 18, 14, T.colors.ink);
        Wire(app, "_caseButton", caseButton);
        Wire(app, "_caseName", caseName);

        Wire(app, "_openButton", TopButton(bar.transform, "Open", "Open…", "magnifier", 838, 130));
        Wire(app, "_newButton", TopButton(bar.transform, "New", "New", null, 980, 96));
        Wire(app, "_duplicate", TopButton(bar.transform, "Duplicate", "Duplicate", null, 1088, 148));
        Wire(app, "_undo", TopButton(bar.transform, "Undo", null, "undo", 1252, 56));
        Button redo = TopButton(bar.transform, "Redo", null, "undo", 1316, 56);
        var redoIcon = (RectTransform)redo.transform.Find("Icon");
        CenterPivot(redoIcon);
        redoIcon.localScale = new Vector3(-1f, 1f, 1f);
        Wire(app, "_redo", redo);
        Wire(app, "_reload", TopButton(bar.transform, "Reload", "Reload", "refresh", 1386, 120));
        Wire(app, "_save", TopButton(bar.transform, "Save", "Save", "check", 1520, 124, "btn_gold"));
        Wire(app, "_play", TopButton(bar.transform, "Play", "Play in Unity", "play", 1660, 236));
    }

    private static Button TopButton(Transform parent, string name, string label, string icon, float x, float w, string key = "card_flat")
    {
        Button b = AddButton(parent, name, x, 12, w, 48, key);
        float textX = 0f;
        if (icon != null)
        {
            float ix = label == null ? (w - 26) / 2f : 16f;
            Icon(b.transform, icon, ix, 11, 26, T.colors.ink);
            textX = 46f;
        }
        if (label != null)
        {
            TextMeshProUGUI t = Text(b.transform, "Label", label, FontRole.BodyBold, 22, T.colors.ink, textX, 0, w - textX, 48);
            t.alignment = icon == null ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        }
        return b;
    }

    // ── Left: brushes, rooms, items ──

    private static void LeftPanel(RectTransform root, LevelEditorApp app)
    {
        Image panel = Card(root, "Left", 24, 138, 400, 900, "card");
        Transform p = panel.transform;
        Caption(p, "BRUSH", 18, 14);
        string[] names = { "Room", "Item", "Person", "Erase" };
        string[] icons = { "home", "bag", "person", "eraser" };
        var brushes = new List<Object>();
        for (int i = 0; i < 4; i++)
        {
            Button b = AddButton(p, names[i], 18 + i * 92, 40, 84, 70, "card");
            Icon(b.transform, icons[i], 28, 8, 28, T.colors.ink);
            Text(b.transform, "Label", names[i], FontRole.BodyBold, 17, T.colors.ink, 0, 40, 84, 26).alignment = TextAlignmentOptions.Center;
            brushes.Add(b);
        }
        WireArray(app, "_brushButtons", brushes);

        Caption(p, "ROOMS IN THIS CASE", 18, 130);
        RectTransform rooms = AddRect("Rooms", p);
        Place(rooms, 18, 156, 364, 312);
        Wire(app, "_roomList", rooms);
        Wire(app, "_roomTemplate", RoomTemplate(rooms));
        Button addRoom = MakeButton(AddImage("AddRoom", p, Clear), press: false);
        Place(addRoom, 18, 470, 200, 34);
        Text(addRoom.transform, "Label", "+ Add room", FontRole.BodyBold, 20, T.colors.accent, 4, 0, 196, 34);
        Wire(app, "_addRoom", addRoom);

        Wire(app, "_lowerCaption", Caption(p, "ITEMS", 18, 512));
        ScrollRect items = Scroll(p, "Items", 18, 538, 372, 318);
        Wire(app, "_itemsView", items.gameObject);
        Wire(app, "_itemGrid", items.content);
        Wire(app, "_itemTemplate", ItemTemplate(items.content));

        ScrollRect people = Scroll(p, "People", 18, 538, 364, 318);
        Wire(app, "_peopleView", people.gameObject);
        Wire(app, "_peopleList", people.content);
        Wire(app, "_personTemplate", PersonTemplate(people.content));
        Button addPerson = MakeButton(AddImage("AddPerson", people.transform, Clear), press: false);
        Place(addPerson, 0, 326, 220, 30);
        Text(addPerson.transform, "Label", "+ Add person", FontRole.BodyBold, 20, T.colors.accent, 4, 0, 216, 30);
        Wire(app, "_addPerson", addPerson);

        // The legend belongs to the item grid (it hides with it when the Person brush shows the cast).
        Legend(items.transform, 0, 326, "floor", T.colors.blue);
        Legend(items.transform, 118, 326, "seat", T.colors.green);
        Legend(items.transform, 222, 326, "blocks the cell", T.colors.accent);
    }

    private static GameObject RoomTemplate(RectTransform parent)
    {
        RectTransform row = TopRow("RoomRow", parent, 46);
        Image back = AddImage("Back", row, Color.white, T.Ui("card_flat"));
        Stretch(back.rectTransform);
        MakeButton(back, press: false);
        Image swatch = AddImage("Swatch", row, Color.white);
        Place(swatch, 8, 7, 32, 32);
        MakeButton(swatch, press: false);
        Input(row, "Name", 44, 5, 134, 36, FontRole.BodyBold, 19, T.colors.ink, false, "Name");
        Input(row, "NameVi", 176, 5, 124, 36, FontRole.Body, 16, T.colors.muted, true, "Tên");
        TextMeshProUGUI cells = Text(row, "Cells", "", FontRole.Body, 17, T.colors.muted, 296, 0, 58, 46);
        cells.alignment = TextAlignmentOptions.MidlineRight;
        IconOnly(row, "Delete", "close", 334, 9, 28, T.colors.accent);
        return row.gameObject;
    }

    private static GameObject PersonTemplate(RectTransform parent)
    {
        RectTransform row = TopRow("PersonRow", parent, 46);
        Image back = AddImage("Back", row, Color.white, T.Ui("card_flat"));
        Stretch(back.rectTransform);
        MakeButton(back, press: false);
        Image face = AddImage("Face", row, Color.white);
        face.preserveAspect = true;
        Place(face, 8, 4, 38, 38);
        Button name = MakeButton(AddImage("Name", row, Clear), press: false);
        Place(name, 52, 0, 170, 46);
        Text(name.transform, "Text", "", FontRole.BodyBold, 20, T.colors.ink, 0, 0, 170, 46);
        TextMeshProUGUI where = Text(row, "Where", "", FontRole.Body, 17, T.colors.muted, 196, 0, 128, 46);
        where.alignment = TextAlignmentOptions.MidlineRight;
        IconOnly(row, "Delete", "close", 330, 9, 28, T.colors.accent);
        return row.gameObject;
    }

    private static Button ItemTemplate(RectTransform parent)
    {
        Image tile = AddImage("ItemTile", parent, Color.white, T.Ui("card_flat"));
        Place(tile, 0, 0, 54, 54);
        Button b = MakeButton(tile, press: false);
        Image item = AddImage("Item", tile.transform, Color.white);
        item.preserveAspect = true;
        Place(item, 5, 5, 44, 44);
        Image dot = AddImage("Dot", tile.transform, Color.white, T.Ui("circle_white"));
        Place(dot, 40, 40, 10, 10);
        return b;
    }

    private static void Legend(Transform p, float x, float y, string label, Color color)
    {
        Image dot = AddImage("Dot", p, color, T.Ui("circle_white"));
        Place(dot, x, y + 8, 10, 10);
        Text(p, "Legend", label, FontRole.Body, 17, T.colors.muted, x + 16, y, 200, 26);
    }

    // ── Centre: title, board, help, teaser, status ──

    private static void Centre(RectTransform root, LevelEditorApp app, CellView cell)
    {
        TextMeshProUGUI title = Text(root, "Title", "", FontRole.Title, 34, T.colors.ink, 440, 110, 816, 52);
        title.alignment = TextAlignmentOptions.Center;
        Wire(app, "_title", title);

        RectTransform area = AddRect("BoardArea", root);
        Place(area, 478, 170, 740, 740);
        BoardView board = BoardPrefabBuilder.AddBoard(area, cell, 0, 740);
        Wire(app, "_board", board);

        RectTransform ghosts = AddRect("Ghosts", area);
        Stretch(ghosts);
        Wire(app, "_ghosts", ghosts);
        Wire(app, "_ghostTemplate", GhostTemplate(ghosts));
        Image hit = AddImage("Input", area, Clear);
        hit.raycastTarget = true;
        Stretch(hit.rectTransform);
        var input = hit.gameObject.AddComponent<BoardInput>();
        Wire(input, "_board", board);
        Wire(app, "_input", input);

        Image alt = AddImage("AltBar", root, T.colors.accent, T.Ui("pill_white"));
        Place(alt, 528, 116, 640, 46);
        Wire(app, "_altBar", alt.gameObject);
        TextMeshProUGUI altText = Text(alt.transform, "Text", "", FontRole.BodyBold, 20, T.colors.surface, 44, 0, 552, 46);
        altText.alignment = TextAlignmentOptions.Center;
        AutoSize(altText, 14, 20);
        Wire(app, "_altText", altText);
        Button prev = IconOnly(alt.transform, "Prev", "chevR", 10, 9, 28, T.colors.surface);
        prev.transform.Find("Icon").localScale = new Vector3(-1f, 1f, 1f);
        Wire(app, "_altPrev", prev);
        Wire(app, "_altNext", IconOnly(alt.transform, "Next", "chevR", 602, 9, 28, T.colors.surface));

        TextMeshProUGUI help = Text(root, "Help", "Left-click: paint   ·   Right-click: pick what is under the cursor   ·   Drag: paint a line",
            FontRole.Body, 19, T.colors.muted, 440, 918, 816, 30);
        help.alignment = TextAlignmentOptions.Center;

        Image teaser = Card(root, "Teaser", 470, 952, 760, 92, "card_flat");
        Caption(teaser.transform, "TEASER", 16, 12);
        Wire(app, "_teaserEn", Input(teaser.transform, "En", 110, 4, 640, 40, FontRole.BodyItalic, 20, T.colors.ink, false, "One line in English"));
        Wire(app, "_teaserVi", Input(teaser.transform, "Vi", 110, 46, 640, 40, FontRole.Body, 19, T.colors.ink2, true, "Một câu tiếng Việt"));

        Image status = AddImage("StatusBar", root, T.colors.paper2);
        Place(status, 0, 1050, 1920, 30);
        Wire(app, "_status", Text(status.transform, "Text", "", FontRole.Body, 17, T.colors.muted, 24, 0, 1872, 30));
    }

    // ── Right: check, clues, hints ──

    private static void RightPanel(RectTransform root, LevelEditorApp app)
    {
        Image check = Card(root, "Check", 1272, 138, 624, 250, "card");
        Caption(check.transform, "CHECK", 18, 14);
        Image live = AddImage("LiveDot", check.transform, T.colors.green, T.Ui("circle_white"));
        Place(live, 548, 20, 12, 12);
        Text(check.transform, "Live", "live", FontRole.BodyBold, 18, T.colors.green, 566, 12, 50, 28);
        var panel = check.gameObject.AddComponent<CheckPanel>();
        Image bar = AddImage("Verdict", check.transform, T.colors.green, T.Ui("round_white"));
        Place(bar, 16, 42, 592, 46);
        Image icon = Icon(bar.transform, "check", 14, 10, 26, T.colors.surface);
        TextMeshProUGUI verdict = Text(bar.transform, "Text", "", FontRole.BodyBold, 21, T.colors.surface, 50, 0, 536, 46);
        AutoSize(verdict, 15, 21);
        ScrollRect lines = Scroll(check.transform, "Lines", 16, 96, 600, 146);
        Wire(panel, "_verdictBar", bar);
        Wire(panel, "_verdictIcon", icon);
        Wire(panel, "_verdict", verdict);
        Wire(panel, "_lines", lines.content);
        Wire(panel, "_lineTemplate", CheckLineTemplate(lines.content));
        Wire(app, "_check", panel);

        Image clues = Card(root, "Clues", 1272, 404, 624, 560, "card");
        Wire(app, "_tabClues", SmallButton(clues.transform, "TabClues", "Clues", 16, 12, 100));
        Wire(app, "_tabHints", SmallButton(clues.transform, "TabHints", "Hints", 122, 12, 100));
        Button suggest = SmallButton(clues.transform, "Suggest", "Suggest", 330, 12, 136);
        Icon(suggest.transform, "bulb", 12, 9, 22, T.colors.ink);
        suggest.transform.Find("Label").GetComponent<RectTransform>().offsetMin += new Vector2(18f, 0f);
        Wire(app, "_suggest", suggest);
        Button add = SmallButton(clues.transform, "AddClue", "+ Clue", 476, 12, 132);
        Wire(app, "_addClue", add);
        Wire(app, "_addClueLabel", add.transform.Find("Label").GetComponent<TextMeshProUGUI>());
        ScrollRect list = Scroll(clues.transform, "List", 8, 58, 608, 494);
        Wire(app, "_clueList", list.content);
        Wire(app, "_clueTemplate", ClueTemplate(list.content));
        Wire(app, "_chipTemplate", ChipTemplate(list.content));

        Image hints = Card(root, "Hints", 1272, 978, 624, 64, "card");
        Caption(hints.transform, "HINTS", 18, 8);
        Wire(app, "_hintSummary", Text(hints.transform, "Summary", "", FontRole.Body, 18, T.colors.ink, 18, 30, 420, 28));
        Button regenerate = SmallButton(hints.transform, "Regenerate", "Regenerate", 446, 12, 162);
        Icon(regenerate.transform, "refresh", 12, 9, 22, T.colors.ink);
        regenerate.transform.Find("Label").GetComponent<RectTransform>().offsetMin += new Vector2(18f, 0f);
        Wire(app, "_regenerate", regenerate);
    }

    private static void RightIcon(Button b, float top)
    {
        var r = (RectTransform)b.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 1f);
        r.anchoredPosition = new Vector2(-12f, -top);
    }

    private static Button SmallButton(Transform parent, string name, string label, float x, float y, float w)
    {
        Button b = AddButton(parent, name, x, y, w, 40, "card");
        TextMeshProUGUI t = Text(b.transform, "Label", label, FontRole.BodyBold, 19, T.colors.ink, 0, 0, w, 40);
        t.alignment = TextAlignmentOptions.Center;
        Stretch(t.rectTransform);
        return b;
    }

    private static GameObject CheckLineTemplate(RectTransform parent)
    {
        RectTransform row = TopRow("Line", parent, 34);
        Image icon = AddImage("Icon", row, T.colors.green);
        icon.preserveAspect = true;
        Place(icon, 2, 6, 22, 22);
        Text(row, "Label", "", FontRole.BodyBold, 20, T.colors.ink, 36, 0, 160, 34);
        TextMeshProUGUI text = Text(row, "Text", "", FontRole.Body, 20, T.colors.ink, 200, 0, 400, 34);
        text.textWrappingMode = TextWrappingModes.Normal;
        Stretch(text.rectTransform, 200, 0, 0, 0); // a long message wraps and the row grows (CheckPanel)
        return row.gameObject;
    }

    private static GameObject ClueTemplate(RectTransform parent)
    {
        RectTransform row = TopRow("ClueRow", parent, 120);
        Image back = AddImage("Back", row, Clear, T.Ui("round_white"));
        Stretch(back.rectTransform, 0, 2, 0, 2);
        MakeButton(back, press: false);
        Image portrait = AddImage("Portrait", row, T.colors.paper2, T.Ui("circle_white"));
        Place(portrait, 12, 10, 56, 56);
        Image face = AddImage("Face", portrait.transform, Color.white);
        face.preserveAspect = true;
        Stretch(face.rectTransform, 2, 0, 2, 2);
        RectTransform chips = AddRect("Chips", row);
        chips.anchorMin = new Vector2(0f, 1f);
        chips.anchorMax = new Vector2(1f, 1f);
        chips.pivot = new Vector2(0f, 1f);
        chips.offsetMin = new Vector2(80f, -10f);
        chips.offsetMax = new Vector2(-50f, -10f);
        TextMeshProUGUI en = Text(row, "En", "", FontRole.Body, 21, T.colors.ink, 80, 50, 400, 28);
        en.textWrappingMode = TextWrappingModes.Normal;
        StretchX(en.rectTransform, 80, 50);
        TextMeshProUGUI vi = ViText(row, "Vi", "", 17, T.colors.muted, 80, 78, 400, 22);
        vi.textWrappingMode = TextWrappingModes.Normal;
        StretchX(vi.rectTransform, 80, 50);
        // The right column: delete, another wording, add a part.
        RightIcon(IconOnly(row, "Delete", "close", 0, 0, 30, T.colors.muted), 12f);
        RightIcon(IconOnly(row, "Reword", "refresh", 0, 0, 30, T.colors.ink2), 46f);
        Button addPart = MakeButton(AddImage("AddPart", row, Clear), press: false);
        Place(addPart, 0, 0, 30, 30);
        TextMeshProUGUI plus = Text(addPart.transform, "Label", "+", FontRole.Title, 28, T.colors.ink2, 0, 0, 30, 30);
        plus.alignment = TextAlignmentOptions.Center;
        plus.overflowMode = TextOverflowModes.Overflow;
        RightIcon(addPart, 80f);
        return row.gameObject;
    }

    private static Button ChipTemplate(RectTransform parent)
    {
        Image chip = AddImage("Chip", parent, Color.white, T.Ui("card_flat"));
        Place(chip, 0, 0, 120, 36);
        Button b = MakeButton(chip, press: false);
        Text(chip.transform, "Text", "", FontRole.BodyBold, 19, T.colors.ink, 12, 0, 300, 36);
        Image arrow = AddImage("Arrow", chip.transform, T.colors.ink, T.Icon("chevR"));
        arrow.preserveAspect = true;
        arrow.rectTransform.anchorMin = arrow.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        arrow.rectTransform.sizeDelta = new Vector2(13f, 13f);
        arrow.rectTransform.anchoredPosition = new Vector2(-16f, 0f);
        arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
        return b;
    }

    // ── Open case dialog (LE02) ──

    private static readonly (string name, string caption, float x, float w)[] Columns =
    {
        ("Case", "CASE", 16, 400), ("Grid", "GRID", 430, 80), ("Clues", "CLUES", 520, 80), ("Solutions", "SOLUTIONS", 610, 120),
        ("Rounds", "ROUNDS", 740, 100), ("Status", "STATUS", 850, 200), ("Modified", "MODIFIED", 1070, 150),
    };

    private static void OpenDialog(RectTransform root, LevelEditorApp app)
    {
        Image dim = AddImage("OpenDialog", root, new Color(T.colors.ink.r, T.colors.ink.g, T.colors.ink.b, 0.45f));
        dim.raycastTarget = true;
        Stretch(dim.rectTransform);
        Wire(app, "_dialog", dim.gameObject);
        Image panel = AddImage("Panel", dim.transform, Color.white, T.Ui("popup"));
        Place(panel, 300, 100, 1320, 890);
        Transform p = panel.transform;

        Text(p, "Title", "OPEN CASE", FontRole.Title, 46, T.colors.ink, 40, 18, 600, 72);
        Image underline = AddImage("Underline", p, T.colors.accent, T.Ui("round_white"));
        Place(underline, 42, 88, 64, 6);
        Wire(app, "_dialogClose", IconOnly(p, "Close", "close", 1244, 22, 48, T.colors.ink));

        RectTransform stories = AddRect("Stories", p);
        Place(stories, 40, 118, 620, 44);
        Wire(app, "_storyTabs", stories);
        Button storyTab = SmallButton(stories, "StoryTab", "Story", 0, 0, 140);
        ((RectTransform)storyTab.transform).sizeDelta = new Vector2(140f, 44f);
        Wire(app, "_storyTabTemplate", storyTab);

        string[] levels = { "All", "Easy", "Medium", "Hard" };
        float[] widths = { 64, 86, 112, 86 };
        var levelTabs = new List<Object>();
        float lx = 660;
        for (int i = 0; i < levels.Length; i++)
        {
            levelTabs.Add(SmallButton(p, "Level" + levels[i], levels[i], lx, 118, widths[i]));
            lx += widths[i] + 8;
        }
        WireArray(app, "_levelTabs", levelTabs);
        TMP_InputField search = Input(p, "Search", 1054, 118, 226, 44, FontRole.BodyItalic, 19, T.colors.ink, false, "Search id or teaser…");
        search.image.color = Color.white;
        ColorBlock sc = search.colors;
        sc.normalColor = T.colors.surface;
        search.colors = sc;
        Wire(app, "_search", search);

        Image header = AddImage("Header", p, T.colors.paper2, T.Ui("round_white"));
        Place(header, 40, 180, 1240, 38);
        foreach (var col in Columns)
            Text(header.transform, col.name, col.caption, FontRole.Label, 16, T.colors.muted, col.x, 0, col.w, 38);
        ScrollRect rows = Scroll(p, "Rows", 40, 222, 1240, 430);
        Wire(app, "_rows", rows.content);
        Wire(app, "_rowTemplate", CaseRowTemplate(rows.content));
        Wire(app, "_listInfo", Text(p, "Info", "", FontRole.BodyItalic, 18, T.colors.muted, 40, 656, 1240, 30));

        Image rule = AddImage("Rule", p, T.colors.line);
        Place(rule, 40, 694, 1240, 2);
        Caption(p, "NEW CASE", 40, 708);
        Text(p, "BlankLabel", "Blank board", FontRole.BodyBold, 22, T.colors.ink, 40, 744, 160, 48);
        var blank = new List<Object>();
        for (int i = 0; i < 3; i++)
        {
            int n = 5 + i;
            blank.Add(SmallButton(p, $"Blank{n}", $"{n}×{n}", 196 + i * 100, 748, 88));
        }
        WireArray(app, "_blank", blank);
        Image split = AddImage("Split", p, T.colors.line);
        Place(split, 506, 748, 2, 44);
        Text(p, "GenerateLabel", "Generate", FontRole.BodyBold, 22, T.colors.ink, 530, 744, 120, 48);
        Button level = SmallButton(p, "GenLevel", "Medium", 650, 748, 160);
        level.transform.Find("Label").GetComponent<RectTransform>().offsetMax = new Vector2(-24f, 0f);
        Chevron(level.transform, 132, 13, 14, T.colors.ink);
        Wire(app, "_genLevel", level);
        Wire(app, "_genLevelLabel", level.transform.Find("Label").GetComponent<TextMeshProUGUI>());
        Text(p, "SeedLabel", "seed", FontRole.Body, 20, T.colors.muted, 826, 744, 50, 48);
        TMP_InputField seed = Input(p, "Seed", 878, 750, 110, 40, FontRole.BodyBold, 20, T.colors.ink, false, "random");
        seed.contentType = TMP_InputField.ContentType.IntegerNumber;
        ColorBlock seedColors = seed.colors;
        seedColors.normalColor = T.colors.surface;
        seed.colors = seedColors;
        Wire(app, "_genSeed", seed);
        Button generate = AddButton(p, "Generate", 1004, 746, 176, 46, "btn_gold");
        Icon(generate.transform, "bulb", 16, 11, 24, T.colors.ink);
        Text(generate.transform, "Label", "Generate 1", FontRole.BodyBold, 21, T.colors.ink, 48, 0, 124, 46);
        Wire(app, "_generate", generate);

        TextMeshProUGUI note = Text(p, "Note", "Generated cases have one solution, are solvable by deduction and come with hints. You can still edit them before saving.",
            FontRole.Body, 18, T.colors.muted, 40, 806, 700, 60);
        note.textWrappingMode = TextWrappingModes.Normal;
        Button cancel = AddButton(p, "Cancel", 900, 812, 170, 52, "card");
        Text(cancel.transform, "Label", "Cancel", FontRole.BodyBold, 22, T.colors.ink, 0, 0, 170, 52).alignment = TextAlignmentOptions.Center;
        Wire(app, "_dialogCancel", cancel);
        Button open = AddButton(p, "Open", 1090, 812, 190, 52, "btn_primary");
        Text(open.transform, "Label", "Open", FontRole.BodyBold, 22, T.colors.surface, 0, 0, 190, 52).alignment = TextAlignmentOptions.Center;
        Wire(app, "_dialogOpen", open);
    }

    private static Button CaseRowTemplate(RectTransform parent)
    {
        RectTransform row = TopRow("CaseRow", parent, 40);
        Image back = AddImage("Back", row, Color.white, T.Ui("round_white"));
        Stretch(back.rectTransform);
        Object.DestroyImmediate(back.gameObject);
        Image image = row.gameObject.AddComponent<Image>();
        image.sprite = T.Ui("round_white");
        image.type = Image.Type.Sliced;
        image.color = Clear;
        Button b = MakeButton(image, press: false);
        foreach (var col in Columns)
        {
            float x = col.name == "Status" ? col.x + 30 : col.x;
            TextMeshProUGUI t = Text(row, col.name, "", col.name == "Case" ? FontRole.Label : FontRole.Body, 20, T.colors.ink, x, 0, col.w, 40);
            if (col.name == "Modified") t.color = T.colors.muted;
        }
        Image icon = AddImage("StatusIcon", row, T.colors.green, T.Icon("check"));
        icon.preserveAspect = true;
        Place(icon, Columns[5].x, 9, 22, 22);
        return b;
    }

    // ── Dropdown menu ──

    private static PickMenu Menu(RectTransform page)
    {
        RectTransform root = AddRect("Menu", page.parent);
        Stretch(root);
        var menu = root.gameObject.AddComponent<PickMenu>();
        Image blocker = AddImage("Blocker", root, Clear);
        Stretch(blocker.rectTransform);
        Button close = MakeButton(blocker, press: false);

        Image panel = AddImage("Panel", root, Color.white, T.Ui("popup"));
        Place(panel, 0, 0, 360, 400);
        RectTransform viewport = AddRect("Viewport", panel.transform);
        Stretch(viewport, 8, 8, 8, 8);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image hit = viewport.gameObject.AddComponent<Image>();
        hit.color = Clear;
        RectTransform content = AddRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        var scroll = panel.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        scroll.viewport = viewport;
        scroll.content = content;

        RectTransform header = TopRow("Header", content, 32);
        Text(header, "Text", "", FontRole.Label, 16, T.colors.muted, 12, 4, 300, 28);

        RectTransform option = TopRow("Option", content, 38);
        Image optionBack = AddImage("Back", option, Clear);
        Stretch(optionBack.rectTransform);
        Button optionButton = MakeButton(optionBack, press: false);
        optionButton.transition = Selectable.Transition.ColorTint;
        var colors = optionButton.colors;
        colors.normalColor = Clear;
        colors.highlightedColor = new Color(T.colors.sel.r, T.colors.sel.g, T.colors.sel.b, 0.35f);
        colors.pressedColor = T.colors.sel;
        colors.selectedColor = Clear;
        optionButton.colors = colors;
        optionBack.color = Color.white;
        Image selected = AddImage("Selected", option, T.colors.sel, T.Ui("round_white"));
        Stretch(selected.rectTransform, 2, 2, 2, 2);
        TextMeshProUGUI text = Text(option, "Text", "", FontRole.Body, 20, T.colors.ink, 14, 0, 280, 38);
        StretchX(text.rectTransform, 14, 40);
        Image check = AddImage("Check", option, T.colors.ink, T.Icon("check"));
        check.preserveAspect = true;
        check.rectTransform.anchorMin = check.rectTransform.anchorMax = check.rectTransform.pivot = new Vector2(1f, 0.5f);
        check.rectTransform.sizeDelta = new Vector2(20f, 20f);
        check.rectTransform.anchoredPosition = new Vector2(-12f, 0f);
        // The option template's button is on the row itself, so the row is what the menu clones.
        Button rowButton = option.gameObject.AddComponent<Button>();
        rowButton.targetGraphic = optionBack;
        rowButton.transition = Selectable.Transition.ColorTint;
        rowButton.colors = colors;
        Object.DestroyImmediate(optionButton);

        TextMeshProUGUI footer = Text(panel.transform, "Footer", "", FontRole.BodyItalic, 17, T.colors.muted, 16, 0, 320, 36);
        footer.rectTransform.anchorMin = new Vector2(0f, 0f);
        footer.rectTransform.anchorMax = new Vector2(1f, 0f);
        footer.rectTransform.pivot = new Vector2(0.5f, 0f);
        footer.rectTransform.offsetMin = new Vector2(16f, 8f);
        footer.rectTransform.offsetMax = new Vector2(-16f, 44f);

        Wire(menu, "_root", root.gameObject);
        Wire(menu, "_blocker", close);
        Wire(menu, "_panel", panel.rectTransform);
        Wire(menu, "_content", content);
        Wire(menu, "_viewport", viewport);
        Wire(menu, "_headerTemplate", header.gameObject);
        Wire(menu, "_optionTemplate", rowButton);
        Wire(menu, "_footer", footer);
        return menu;
    }

    // ── Helpers ──

    internal static TextMeshProUGUI Text(Transform parent, string name, string text, FontRole role, float size, Color color,
        float x, float y, float w, float h)
    {
        TextMeshProUGUI t = AddText(name, parent, role, size, color, TextAlignmentOptions.MidlineLeft);
        t.text = text;
        t.overflowMode = TextOverflowModes.Ellipsis;
        Place(t, x, y, w, h);
        return t;
    }

    // Vietnamese lines keep the Vietnamese font whatever the tool's language (the skin's English fonts lack the marks).
    internal static TextMeshProUGUI ViText(Transform parent, string name, string text, float size, Color color, float x, float y, float w, float h)
    {
        TextMeshProUGUI t = Text(parent, name, text, FontRole.Body, size, color, x, y, w, h);
        Object.DestroyImmediate(t.GetComponent<SkinText>());
        t.font = T.Font(FontRole.Body, Lang.Vi);
        return t;
    }

    internal static TextMeshProUGUI Caption(Transform parent, string text, float x, float y) =>
        Text(parent, "Caption", text, FontRole.Label, 17, T.colors.muted, x, y, 360, 24);

    // A one-line text field. It looks like plain text until hovered or focused; vi fields use the Vietnamese font.
    internal static TMP_InputField Input(Transform parent, string name, float x, float y, float w, float h, FontRole role, float size,
        Color color, bool vi, string placeholder)
    {
        Image back = AddImage(name, parent, Color.white, T.Ui("round_white"));
        back.raycastTarget = true;
        Place(back, x, y, w, h);
        RectTransform area = AddRect("TextArea", back.transform);
        Stretch(area, 8, 0, 8, 0);
        area.gameObject.AddComponent<RectMask2D>();
        TextMeshProUGUI text = AddText("Text", area, role, size, color, TextAlignmentOptions.MidlineLeft);
        Stretch(text.rectTransform);
        TextMeshProUGUI hint = AddText("Placeholder", area, FontRole.BodyItalic, size, T.colors.line, TextAlignmentOptions.MidlineLeft);
        hint.text = placeholder;
        Stretch(hint.rectTransform);
        if (vi)
            foreach (TextMeshProUGUI t in new[] { text, hint })
            {
                Object.DestroyImmediate(t.GetComponent<SkinText>());
                t.font = T.Font(FontRole.Body, Lang.Vi);
            }
        var field = back.gameObject.AddComponent<TMP_InputField>();
        field.textViewport = area;
        field.textComponent = text;
        field.placeholder = hint;
        field.fontAsset = text.font;
        field.pointSize = size;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.richText = false;
        field.caretColor = T.colors.ink;
        field.customCaretColor = true;
        field.selectionColor = new Color(T.colors.sel.r, T.colors.sel.g, T.colors.sel.b, 0.5f);
        field.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = field.colors;
        colors.normalColor = Clear;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.7f);
        colors.selectedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.fadeDuration = 0.05f;
        field.colors = colors;
        return field;
    }

    private static GameObject GhostTemplate(RectTransform parent)
    {
        RectTransform g = AddRect("Ghost", parent);
        g.anchorMin = g.anchorMax = g.pivot = new Vector2(0.5f, 0.5f);
        Image fade = AddImage("Fade", g, new Color(T.colors.surface.r, T.colors.surface.g, T.colors.surface.b, 0.65f));
        Stretch(fade.rectTransform);
        Image face = AddImage("Face", g, new Color(1f, 1f, 1f, 0.85f));
        face.preserveAspect = true;
        Stretch(face.rectTransform, 12, 16, 12, 6);
        Image frame = AddImage("Frame", g, T.colors.accent, T.Ui("frame_white"));
        Stretch(frame.rectTransform, 3, 3, 3, 3);
        Image tag = AddImage("Tag", g, T.colors.accent, T.Ui("tag"));
        tag.rectTransform.anchorMin = new Vector2(0.08f, 0f);
        tag.rectTransform.anchorMax = new Vector2(0.92f, 0f);
        tag.rectTransform.pivot = new Vector2(0.5f, 0f);
        tag.rectTransform.sizeDelta = new Vector2(0f, 24f);
        tag.rectTransform.anchoredPosition = new Vector2(0f, 6f);
        TextMeshProUGUI label = AddText("Text", tag.transform, FontRole.Label, 14, T.colors.surface, TextAlignmentOptions.Center);
        label.text = "solution 2";
        Stretch(label.rectTransform);
        return g.gameObject;
    }

    internal static Button IconOnly(Transform parent, string name, string icon, float x, float y, float s, Color color)
    {
        Image hit = AddImage(name, parent, Clear);
        Place(hit, x, y, s, s);
        Button b = MakeButton(hit, press: false);
        Image i = AddImage("Icon", hit.transform, color, T.Icon(icon));
        i.preserveAspect = true;
        Stretch(i.rectTransform, 4, 4, 4, 4);
        return b;
    }

    internal static void Chevron(Transform parent, float x, float y, float s, Color color)
    {
        Image arrow = Icon(parent, "chevR", x, y, s, color);
        arrow.name = "Chevron";
        arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        arrow.rectTransform.anchoredPosition += new Vector2(s / 2f, -s / 2f);
        arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
    }

    // A row template: full width of its list, given height, placed by code from the top.
    internal static RectTransform TopRow(string name, Transform parent, float h)
    {
        RectTransform row = AddRect(name, parent);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.sizeDelta = new Vector2(0f, h);
        row.anchoredPosition = Vector2.zero;
        return row;
    }

    internal static void StretchX(RectTransform rect, float left, float right)
    {
        float y = rect.anchoredPosition.y, h = rect.sizeDelta.y;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.offsetMin = new Vector2(left, y - h);
        rect.offsetMax = new Vector2(-right, y);
    }

    // A vertical scroll list whose content height is set by code (rows are placed from the top).
    internal static ScrollRect Scroll(Transform parent, string name, float x, float y, float w, float h)
    {
        RectTransform rect = AddRect(name, parent);
        Place(rect, x, y, w, h);
        var scroll = rect.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        Image viewport = AddImage("Viewport", rect, Clear);
        viewport.raycastTarget = true;
        Stretch(viewport.rectTransform);
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform content = AddRect("Content", viewport.transform);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = new Vector2(0f, h);
        scroll.viewport = viewport.rectTransform;
        scroll.content = content;
        return scroll;
    }
}
