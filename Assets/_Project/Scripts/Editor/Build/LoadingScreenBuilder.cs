using CaseDoku.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// S00 Loading (Skin A frame 147:2). Built straight into the scene, on top of every UI layer,
// because it must show before Addressables and the windows are ready.
public static class LoadingScreenBuilder
{
    private const string SplashPath = "Assets/_Project/Art/Splash/splash_house.png";

    public static LoadingScreen Build(Transform uiRoot)
    {
        RectTransform root = AddRect("LoadingScreen", uiRoot);
        Stretch(root);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var view = root.gameObject.AddComponent<LoadingScreen>();

        Image bg = AddImage("Background", root, T.colors.ink);
        bg.raycastTarget = true; // nothing underneath can be tapped while loading
        Stretch(bg.rectTransform);

        // The art covers any screen shape without stretching; scaled 4% to hide the generated paper border.
        Image art = AddImage("Splash", root, Color.white, AssetDatabase.LoadAssetAtPath<Sprite>(SplashPath));
        Center(art.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080, 1920));
        var fitter = art.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 768f / 1376f;
        art.rectTransform.localScale = Vector3.one * 1.04f;

        // Logo plate at the top, progress in the dark band at the bottom.
        RectTransform top = AddRect("Top", root);
        top.anchorMin = top.anchorMax = top.pivot = new Vector2(0.5f, 1f);
        top.sizeDelta = new Vector2(1080, 440);
        top.anchoredPosition = Vector2.zero;
        Image plate = AddImage("LogoPlate", top, T.colors.bg, T.Ui("card_white"));
        Place(plate, 140, 150, 800, 260 + ShadowOf("card_white"));
        Image clip = AddImage("Clip", plate.transform, T.colors.folderDk, T.Ui("pill_white"));
        Place(clip, 330, 18, 140, 14);
        TextMeshProUGUI logo = AddText("Logo", plate.transform, FontRole.Title, 120, T.colors.ink, TextAlignmentOptions.Center);
        logo.text = "CASEDOKU";
        Place(logo, 0, 40, 800, 140);
        TextMeshProUGUI tagline = AddText("Tagline", plate.transform, FontRole.Label, 26, T.colors.ink2, TextAlignmentOptions.Center, "home.tagline");
        tagline.characterSpacing = 8;
        AutoSize(tagline, 14, 26);
        Place(tagline, 20, 190, 760, 40);

        RectTransform bottom = AddRect("Bottom", root);
        bottom.anchorMin = bottom.anchorMax = bottom.pivot = new Vector2(0.5f, 0f);
        bottom.sizeDelta = new Vector2(1080, 184);
        bottom.anchoredPosition = Vector2.zero;
        Image track = AddImage("Track", bottom, T.colors.paper2, T.Ui("card_flat"));
        Place(track, 140, 0, 800, 40);
        RectTransform fillArea = AddRect("FillArea", track.transform);
        Stretch(fillArea, 4, 4, 4, 4);
        Image fill = AddImage("Fill", fillArea, T.colors.sel, T.Ui("pill_white"));
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = new Vector2(0f, 1f);
        fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        TextMeshProUGUI status = AddText("Status", bottom, FontRole.BodyItalic, 30, T.colors.bg, TextAlignmentOptions.Center, "loading.status");
        Place(status, 0, 62, 1080, 44);

        Wire(view, "_group", group);
        Wire(view, "_fill", fill.rectTransform);
        WireArray(view, "_texts", new Object[] { tagline.GetComponent<SkinText>(), status.GetComponent<SkinText>(), logo.GetComponent<SkinText>() });
        return view;
    }
}
