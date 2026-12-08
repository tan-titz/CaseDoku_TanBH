using System;
using CaseDoku.Core;
using CaseDoku.Game;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// S11 Shop tab (Skin A frame "S11 Shop"), built into the Shop page of the menu shell. Sections stack in a vertical
// scroll (like Stats), so a hidden Stories section (nothing left to unlock) lets the packs move up and screens shorter
// than the skin's still reach the Hearts. Pack numbers come from ShopCatalog.
public static class ShopPageBuilder
{
    public static ShopPage Build(RectTransform page)
    {
        var view = page.gameObject.AddComponent<ShopPage>();
        var catalog = new ShopCatalog(Array.Empty<StoryData>());
        HeaderView header = Header(page, back: false, hints: true, lead: true);

        // Remove ads in the header's first slot, its caption under it.
        Button removeAdsButton = IconButton(page, "RemoveAds", 40, 90, 96, "noads");
        TextMeshProUGUI caption = AddText("Caption", removeAdsButton.transform, FontRole.BodyBold, 26, T.colors.ink,
            TextAlignmentOptions.Top, "shop.remove_ads");
        AutoSize(caption, 16, 26);
        Place(caption, -40, 100, 176, 34);
        ProductButton removeAds = Product(removeAdsButton.gameObject, ShopCatalog.RemoveAdsId, removeAdsButton, null, dim: false);

        ScrollRect scroll = AddScrollView("Sections", page);
        Stretch((RectTransform)scroll.transform, 0, 0, 0, 232); // below the captions under the header buttons
        Transform column = scroll.content;
        column.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 120); // the selected tab's raised tile pokes 54 px above the bar

        // Starter pack (P40): one wide card, hidden once bought.
        RectTransform starter = MainWindowBuilder.Section(column, "Starter", "shop.starter", 300, out _);
        ProductButton starterPack = StarterCard(starter, catalog.Starter);

        // Stories: a sideways row of locked stories (cards are made at runtime from the template).
        RectTransform stories = MainWindowBuilder.Section(column, "Stories", "shop.stories", 484, out _);
        ScrollRect row = SidewaysScroll(stories, 84, 380);
        ShopStoryCard template = BuildStoryCard(row.content);

        // Hint packs: the rewarded ad, then six packs in two rows.
        RectTransform hints = MainWindowBuilder.Section(column, "HintPacks", "shop.hint_packs", 700, out _);
        Button ad = AddButton(hints, "Ad", 60, 90, 960, 96, "card_paper2");
        Icon(ad.transform, "tv", 24, 24, 48, T.colors.ink);
        TextMeshProUGUI adLabel = AddText("Label", ad.transform, FontRole.BodyBold, 32, T.colors.ink, TextAlignmentOptions.MidlineLeft, "shop.hint_ad");
        AutoSize(adLabel, 20, 32);
        Place(adLabel, 90, 0, 600, 96);
        TextMeshProUGUI adsLeft = AddText("AdsLeft", ad.transform, FontRole.Body, 26, T.colors.muted, TextAlignmentOptions.MidlineRight);
        AutoSize(adsLeft, 16, 26);
        Place(adsLeft, 700, 0, 230, 96);
        var packs = new UnityEngine.Object[catalog.HintPacks.Count + catalog.HeartPacks.Count];
        for (int i = 0; i < catalog.HintPacks.Count; i++)
            packs[i] = HintPack(hints, catalog.HintPacks[i], 60 + i % 3 * 328, 214 + i / 3 * 236);

        // Hearts: refill, unlimited 1 hour, unlimited 24 hours.
        RectTransform hearts = MainWindowBuilder.Section(column, "Hearts", "shop.hearts", 280, out _);
        (string icon, Color color, string key)[] heartDefs =
        {
            ("heart", T.colors.heart, "shop.refill"), ("infinity", T.colors.accent, "shop.hour"), ("infinity", T.colors.accent, "shop.day"),
        };
        for (int i = 0; i < catalog.HeartPacks.Count; i++)
        {
            Image card = Card(hearts, "Pack_" + catalog.HeartPacks[i].Id, 60 + i * 328, 84, 304, 170, "card");
            Button b = MakeButton(card);
            Icon(card.transform, heartDefs[i].icon, 20, 20, 40, heartDefs[i].color);
            TextMeshProUGUI title = AddText("Title", card.transform, FontRole.Title, 34, T.colors.ink, TextAlignmentOptions.Center, heartDefs[i].key);
            AutoSize(title, 20, 34);
            Place(title, 60, 26, 224, 50);
            packs[catalog.HintPacks.Count + i] = Product(card.gameObject, catalog.HeartPacks[i].Id, b, PricePill(card.transform, 100));
        }

        Wire(view, "_header", header);
        Wire(view, "_removeAds", removeAds);
        Wire(view, "_starterSection", starter.gameObject);
        Wire(view, "_starter", starterPack);
        Wire(view, "_storiesSection", stories.gameObject);
        Wire(view, "_storyRoot", row.content);
        Wire(view, "_storyTemplate", template);
        Wire(view, "_ad", ad);
        Wire(view, "_adsLeft", adsLeft);
        WireArray(view, "_packs", packs);
        WireArray(view, "_sections", new UnityEngine.Object[] { starter, stories, hints, hearts });
        return view;
    }

    // Puts a ProductButton on `go` for that product (empty id: set at runtime). dim: fades while there is nothing to buy.
    public static ProductButton Product(GameObject go, string productId, Button button, TextMeshProUGUI price,
        string priceKey = "", string ownedKey = "", bool dim = true)
    {
        var view = go.AddComponent<ProductButton>();
        WireString(view, "_productId", productId ?? "");
        Wire(view, "_button", button);
        if (price != null) Wire(view, "_price", price);
        WireString(view, "_priceKey", priceKey);
        WireString(view, "_ownedKey", ownedKey);
        if (dim) Wire(view, "_group", go.GetComponent<CanvasGroup>() ?? go.AddComponent<CanvasGroup>());
        return view;
    }

    // A small red tag naming the pack's badge, its width fitted to the text; null when the pack has none.
    public static Image Badge(Transform parent, ProductBadge badge, float size)
    {
        if (badge == ProductBadge.None) return null;
        Image tag = AddImage("Badge", parent, Color.white, T.Ui("tag"));
        tag.rectTransform.sizeDelta = new Vector2(100, size + 14);
        TextMeshProUGUI label = AddText("Label", tag.transform, FontRole.Label, size, T.colors.surface, TextAlignmentOptions.Center,
            badge == ProductBadge.Popular ? "shop.popular" : "shop.best_value");
        label.rectTransform.sizeDelta = new Vector2(80, size + 14);
        return tag;
    }

    // Six of these: bulb, the count, HINTS, the price; the best-value pack sits on darker paper.
    private static ProductButton HintPack(Transform parent, ProductDef p, float x, float y)
    {
        Image card = Card(parent, "Pack_" + p.Id, x, y, 304, 212, p.Badge == ProductBadge.BestValue ? "card_paper2" : "card");
        Button b = MakeButton(card);
        Icon(card.transform, "bulb", 20, 20, 36, T.colors.bulb);
        TextMeshProUGUI count = AddText("Count", card.transform, FontRole.Title, 64, T.colors.ink, TextAlignmentOptions.Center);
        count.text = p.Hints.ToString();
        Place(count, 0, 22, 304, 88);
        TextMeshProUGUI word = AddText("Word", card.transform, FontRole.Label, 27, T.colors.muted, TextAlignmentOptions.Center, "shop.hints");
        word.characterSpacing = 8;
        Place(word, 0, 104, 304, 34);
        TextMeshProUGUI price = PricePill(card.transform, 146);
        Image badge = Badge(card.transform, p.Badge, 23);
        if (badge != null)
        {
            FitWidth(badge.gameObject, 8);
            Center(badge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(100, 36));
        }
        return Product(card.gameObject, p.Id, b, price);
    }

    // Gold-edged card: what the pack gives (hints, unlimited hearts), a ONE TIME tag, the price on the right.
    private static ProductButton StarterCard(Transform parent, ProductDef p)
    {
        Image card = Card(parent, "Pack_" + p.Id, 60, 90, 960, 190, "card_paper2");
        Button b = MakeButton(card);
        Image edge = AddImage("Edge", card.transform, T.colors.sel, T.Ui("round_white"));
        Place(edge, 0, 0, 16, 190);
        Icon(card.transform, "bulb", 44, 34, 52, T.colors.bulb);
        TextMeshProUGUI hints = AddText("Hints", card.transform, FontRole.Title, 44, T.colors.ink, TextAlignmentOptions.MidlineLeft);
        hints.text = "+" + p.Hints;
        Place(hints, 108, 30, 180, 60);
        TextMeshProUGUI hintsWord = AddText("HintsWord", card.transform, FontRole.Label, 24, T.colors.muted, TextAlignmentOptions.MidlineLeft, "shop.hints");
        Place(hintsWord, 108, 88, 180, 30);
        Icon(card.transform, "infinity", 300, 34, 52, T.colors.accent);
        TextMeshProUGUI hour = AddText("Hearts", card.transform, FontRole.Title, 44, T.colors.ink, TextAlignmentOptions.MidlineLeft, "shop.hour");
        AutoSize(hour, 24, 44);
        Place(hour, 364, 30, 220, 60);
        TextMeshProUGUI heartsWord = AddText("HeartsWord", card.transform, FontRole.Label, 24, T.colors.muted, TextAlignmentOptions.MidlineLeft, "shop.unlimited_hearts");
        AutoSize(heartsWord, 14, 24);
        Place(heartsWord, 364, 88, 240, 30);
        TextMeshProUGUI once = AddText("Once", card.transform, FontRole.BodyItalic, 24, T.colors.muted, TextAlignmentOptions.MidlineLeft, "shop.starter_once");
        AutoSize(once, 14, 24);
        Place(once, 44, 134, 560, 36);
        Image pill = AddImage("Price", card.transform, T.colors.ink, T.Ui("round_white"));
        Place(pill, 650, 62, 270, 66);
        TextMeshProUGUI price = AddText("Value", pill.transform, FontRole.Title, 38, T.colors.surface, TextAlignmentOptions.Center);
        AutoSize(price, 20, 38);
        Stretch(price.rectTransform, 6, 2, 6, 0);
        Image tag = AddImage("Tag", card.transform, Color.white, T.Ui("tag"));
        Place(tag, 690, 16, 190, 40);
        TextMeshProUGUI tagLabel = AddText("Label", tag.transform, FontRole.Label, 20, T.colors.surface, TextAlignmentOptions.Center, "shop.starter_tag");
        AutoSize(tagLabel, 12, 20);
        Stretch(tagLabel.rectTransform, 6, 0, 6, 0);
        return Product(card.gameObject, p.Id, b, price);
    }

    // The ink price bar at the bottom of a pack card.
    private static TextMeshProUGUI PricePill(Transform card, float y)
    {
        Image pill = AddImage("Price", card, T.colors.ink, T.Ui("round_white"));
        Place(pill, 40, y, 224, 48);
        TextMeshProUGUI price = AddText("Value", pill.transform, FontRole.Title, 32, T.colors.surface, TextAlignmentOptions.Center);
        AutoSize(price, 18, 32);
        Stretch(price.rectTransform, 6, 2, 6, 0);
        return price;
    }

    private static ScrollRect SidewaysScroll(RectTransform parent, float y, float height)
    {
        RectTransform rect = AddRect("Row", parent);
        Place(rect, 0, y, 1080, height);
        var scroll = rect.gameObject.AddComponent<NestedScrollRect>();
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        Image viewport = AddImage("Viewport", rect, Color.clear);
        viewport.raycastTarget = true;
        Stretch(viewport.rectTransform);
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = AddRect("Content", viewport.transform);
        content.anchorMin = new Vector2(0f, 0f);
        content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 0.5f);
        content.offsetMin = content.offsetMax = Vector2.zero;
        var row = content.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(60, 60, 0, 0);
        row.spacing = 40;
        row.childAlignment = TextAnchor.UpperLeft;
        row.childControlWidth = row.childControlHeight = false;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport.rectTransform;
        scroll.content = content;
        return scroll;
    }

    // Story card template (inactive): cover cropped to a wide strip, EXCLUSIVE tag, name, Unlock button.
    private static ShopStoryCard BuildStoryCard(Transform parent)
    {
        Image card = AddImage("StoryCardTemplate", parent, Color.white, T.Ui("card"));
        card.rectTransform.sizeDelta = new Vector2(680, 366);
        var view = card.gameObject.AddComponent<ShopStoryCard>();

        RectTransform strip = AddRect("CoverStrip", card.transform);
        Place(strip, 20, 20, 640, 220);
        strip.gameObject.AddComponent<RectMask2D>();
        Image cover = AddImage("Cover", strip, Color.white);
        Stretch(cover.rectTransform);
        var fit = cover.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        Sprite sample = T.Cover("nextdoor");
        fit.aspectRatio = sample != null ? sample.rect.width / sample.rect.height : 16f / 9f;
        Image frame = AddImage("Frame", strip, T.colors.ink, T.Ui("frame_white"));
        Stretch(frame.rectTransform);

        Image exclusive = AddImage("Exclusive", card.transform, Color.white, T.Ui("tag"));
        Place(exclusive, 32, 30, 190, 42);
        TextMeshProUGUI exclusiveLabel = AddText("Label", exclusive.transform, FontRole.Label, 20, T.colors.surface,
            TextAlignmentOptions.Center, "shop.exclusive");
        AutoSize(exclusiveLabel, 16, 26);
        Stretch(exclusiveLabel.rectTransform, 6, 0, 6, 0);

        TextMeshProUGUI name = AddText("Name", card.transform, FontRole.Title, 40, T.colors.ink, TextAlignmentOptions.MidlineLeft);
        AutoSize(name, 22, 40);
        Place(name, 28, 268, 340, 70);
        Button unlock = AddButton(card.transform, "Unlock", 390, 274, 262, 66, "btn_gold");
        TextMeshProUGUI unlockLabel = AddText("Label", unlock.transform, FontRole.BodyBold, 28, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(unlockLabel, 16, 28);
        Stretch(unlockLabel.rectTransform, 10, 6, 10, 0);
        ProductButton buy = Product(unlock.gameObject, "", unlock, unlockLabel, priceKey: "shop.unlock");

        Wire(view, "_cover", cover);
        Wire(view, "_exclusive", exclusive.gameObject);
        Wire(view, "_name", name);
        Wire(view, "_buy", buy);
        return view;
    }
}
