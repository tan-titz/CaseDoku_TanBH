using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S24 error states, shared by every screen that sells something or shows a rewarded ad.
    public static class Notices
    {
        // A purchase that did not go through: one OK popup saying why (PurchaseNotice). Granted and Cancelled say nothing.
        public static void Purchase(PurchaseResult result)
        {
            var keys = PurchaseNotice.For(result);
            if (keys != null) Show(keys.Value.title, keys.Value.body);
        }

        // A rewarded ad that was ready but did not play. Closing it early is the player's choice: nothing to say.
        public static void Ad(AdResult result)
        {
            if (result == AdResult.Failed) Show("ad.none_title", "ad.none_body");
        }

        // A rewarded-ad button: tappable only when an ad can play; while the SDK has none loaded, it dims and its note
        // says "Ad not available" in place of the usual line.
        public static void AdButton(Button button, TMP_Text note, AdsService ads, string placement, string usual)
        {
            AdOffer offer = ads.Offer(placement);
            button.interactable = offer == AdOffer.Ready;
            note.text = offer == AdOffer.NotLoaded ? Strings.Get("ad.not_available") : usual;
            // The ad buttons have no tint transition, so a button that cannot play fades instead.
            CanvasGroup fade = button.GetComponent<CanvasGroup>();
            if (fade == null) fade = button.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = offer == AdOffer.Ready || offer == AdOffer.Busy ? 1f : 0.45f;
        }

        private static void Show(string titleKey, string bodyKey) =>
            UIManager.Instance.Show(UiName.Confirm, new ConfirmParam
            {
                Title = Strings.Get(titleKey),
                Body = Strings.Get(bodyKey),
                Ok = Strings.Get("common.ok"),
            });
    }
}
