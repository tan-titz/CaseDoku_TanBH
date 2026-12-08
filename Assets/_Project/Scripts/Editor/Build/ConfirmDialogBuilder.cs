using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// S17 and other yes/no popups. Texts come from ConfirmParam at runtime.
public static class ConfirmDialogBuilder
{
    public static ConfirmDialog Build()
    {
        RectTransform root = AddRect("ConfirmDialog", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<ConfirmDialog>();

        Color dimColor = T.colors.ink;
        dimColor.a = 0.78f;
        Image dim = AddImage("Dim", root, dimColor);
        dim.raycastTarget = true; // swallows taps on the screen underneath
        Stretch(dim.rectTransform);

        Image panel = AddImage("Panel", root, Color.white, T.Ui("popup"));
        Center(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 560));

        TextMeshProUGUI title = AddText("Title", panel.transform, FontRole.Title, 52, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(title, 30, 52);
        Place(title, 40, 50, 800, 70);
        Image underline = AddImage("Underline", panel.transform, T.colors.accent);
        Place(underline, 400, 130, 80, 6);
        TextMeshProUGUI body = AddText("Body", panel.transform, FontRole.Body, 34, T.colors.muted, TextAlignmentOptions.Center);
        body.textWrappingMode = TextWrappingModes.Normal;
        Place(body, 60, 170, 760, 150);

        Button ok = AddButton(panel.transform, "Ok", 40, 360, 390, 110, "btn_danger");
        TextMeshProUGUI okLabel = AddText("Label", ok.transform, FontRole.Title, 34, Color.white, TextAlignmentOptions.Center);
        Stretch(okLabel.rectTransform, 8, 6, 8, 0);
        AutoSize(okLabel, 20, 34);
        Button cancel = AddButton(panel.transform, "Cancel", 450, 360, 390, 110, "btn_secondary");
        TextMeshProUGUI cancelLabel = AddText("Label", cancel.transform, FontRole.Title, 34, T.colors.ink, TextAlignmentOptions.Center);
        Stretch(cancelLabel.rectTransform, 8, 6, 8, 0);
        AutoSize(cancelLabel, 20, 34);

        Button close = IconButton(panel.transform, "Close", 812, -28, 84, "close");

        WireWindow(window, UiName.Confirm, UiLayer.Popup, group, panel.rectTransform, UiAnimationType.Scale);
        Wire(window, "_title", title);
        Wire(window, "_body", body);
        Wire(window, "_ok", ok);
        Wire(window, "_okLabel", okLabel);
        Wire(window, "_cancel", cancel);
        Wire(window, "_cancelLabel", cancelLabel);
        Wire(window, "_close", close);
        return SavePrefab<ConfirmDialog>(root.gameObject, "ConfirmDialog");
    }
}
