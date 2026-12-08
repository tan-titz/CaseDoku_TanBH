using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // Where analytics events go (Firebase on a device; the console in the editor). Values are string, long, double
    // or bool; the sink converts them for its SDK.
    public interface IAnalyticsSink
    {
        void Log(string name, IReadOnlyList<KeyValuePair<string, object>> parameters);

        // A fact about the player that every later event carries (Firebase user property: at most 24 characters in
        // the name, 36 in the value).
        void SetUserProperty(string name, string value);
    }

    // The real analytics (Firebase, assembly CaseDoku.Firebase) registers a factory here when it is in the build;
    // AppRoot asks for it and falls back to the console log. Same pattern as AdRegistry and StoreRegistry.
    public static class AnalyticsRegistry
    {
        private static Func<IAnalyticsSink> _factory;

        public static bool UseInEditor { get; private set; }

        public static void Register(Func<IAnalyticsSink> factory, bool useInEditor = false)
        {
            _factory = factory;
            UseInEditor = useInEditor;
        }

        public static IAnalyticsSink Create() => _factory?.Invoke();
    }

    // The one entry point for events. With no sink set (tests, before AppRoot) events are dropped.
    public static class Analytics
    {
        private static IAnalyticsSink _sink;

        public static void SetSink(IAnalyticsSink sink) => _sink = sink;

        public static void Log(string name, params (string key, object value)[] parameters)
        {
            if (_sink == null) return;
            var list = new List<KeyValuePair<string, object>>(parameters.Length);
            foreach ((string key, object value) in parameters) list.Add(new KeyValuePair<string, object>(key, value));
            _sink.Log(name, list);
        }

        public static void SetUserProperty(string name, string value) => _sink?.SetUserProperty(name, value ?? "");
    }

    // The game's events. Names and parameters follow Firebase's rules (snake_case, at most 40 characters, at most 25
    // parameters); level_start, level_end, tutorial_begin and tutorial_complete are Firebase's own recommended names.
    // Every case event carries level_name (the case id), level_version (CaseData.Version: changes when the case is
    // edited), story, difficulty, daily (1 for a Daily case) and attempt (the player's nth fresh start of this case).
    // These follow the level tables a live puzzle game keeps per level: plays, first-try wins, wins without hints,
    // quits, how far the board got before a loss or a quit, time, hints.
    public static class GameEvents
    {
        public const string LevelStart = "level_start";
        public const string LevelEnd = "level_end";
        public const string LevelQuit = "level_quit";
        public const string TutorialBegin = "tutorial_begin";
        public const string TutorialComplete = "tutorial_complete";
        public const string HintUsed = "hint_used";
        public const string AdRewarded = "ad_rewarded";
        public const string AdInterstitial = "ad_interstitial";
        public const string AdImpression = "ad_impression";
        public const string PurchaseGranted = "purchase_granted";
        public const string TutorialStep = "tutorial_step";
        public const string OutOfHints = "out_of_hints";
        public const string OutOfHearts = "out_of_hearts";
        public const string ShopOpen = "shop_open";

        // User properties.
        public const string SolvedTotal = "solved_total";
        public const string NoAds = "no_ads";

        // What the player did with an out-of popup.
        public const string ChoiceAd = "ad";
        public const string ChoiceBuy = "buy";
        public const string ChoiceClose = "close";

        // A case opens. resumed: a board the phone closed mid-play (same attempt as before).
        public static void CaseStarted(CaseData c, int attempt, bool resumed, bool guided)
        {
            if (guided) Analytics.Log(TutorialBegin);
            Analytics.Log(LevelStart, Case(c, attempt, ("resumed", resumed)));
        }

        // A Submit: success, or a wrong board (it costs a heart and the case goes on). submit: the nth Submit of this
        // attempt (1 with success = solved first time); wrong: the rule breaks found (0 on success).
        public static void CaseSubmitted(PuzzleState s, int attempt, bool success, int wrong, float seconds) =>
            Analytics.Log(LevelEnd, Case(s.Case, attempt, ("success", success), ("seconds", (long)seconds),
                ("hints_used", (long)s.HintsShown), ("submit", (long)s.Submits), ("progress", Progress(s)), ("wrong", (long)wrong)));

        // The player left the case from the gear menu, or replayed it (the board is lost).
        public static void CaseLeft(PuzzleState s, int attempt, float seconds) =>
            Analytics.Log(LevelQuit, Case(s.Case, attempt, ("seconds", (long)seconds), ("hints_used", (long)s.HintsShown),
                ("submits", (long)s.Submits), ("progress", Progress(s))));

        // The guided case put step n of count on screen (1-based), to see where new players stop.
        public static void GuideStep(int step, int count) =>
            Analytics.Log(TutorialStep, ("step", (long)step), ("steps", (long)count));

        public static void GuideFinished() => Analytics.Log(TutorialComplete);

        // An out-of popup closed; choice: ChoiceAd, ChoiceBuy or ChoiceClose.
        public static void OutOfHintsClosed(string choice) => Analytics.Log(OutOfHints, ("choice", choice));

        public static void OutOfHeartsClosed(string choice) => Analytics.Log(OutOfHearts, ("choice", choice));

        public static void ShopOpened() => Analytics.Log(ShopOpen);

        // The player's standing, sent at start and when it changes.
        public static void Player(int solvedTotal, bool noAds)
        {
            Analytics.SetUserProperty(SolvedTotal, solvedTotal.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Analytics.SetUserProperty(NoAds, noAds ? "1" : "0");
        }

        public static void HintRevealed(CaseData c, int attempt, int index) =>
            Analytics.Log(HintUsed, Case(c, attempt, ("hint_index", (long)index)));

        public static void RewardedAd(string placement, AdResult result) =>
            Analytics.Log(AdRewarded, ("placement", placement), ("result", Name(result)));

        public static void InterstitialAd(string placement, AdResult result) =>
            Analytics.Log(AdInterstitial, ("placement", placement), ("result", Name(result)));

        // A paid product was granted (first time for this transaction; restores of owned items count too).
        public static void Purchase(string productId) => Analytics.Log(PurchaseGranted, ("product_id", productId));

        // Ad revenue from the mediation SDK, with Firebase's ad_impression parameters. value is in USD.
        public static void Impression(string platform, string source, string format, string unit, double value) =>
            Analytics.Log(AdImpression, ("ad_platform", platform), ("ad_source", source ?? ""), ("ad_format", format ?? ""),
                ("ad_unit_name", unit ?? ""), ("value", value), ("currency", "USD"));

        // How full the board was, 0-100: the people placed out of those to place (the victim is placed by the case).
        public static long Progress(PuzzleState s)
        {
            int toPlace = s.Case.Suspects.Length - 1;
            return toPlace <= 0 ? 0 : (long)s.PlayerPlaced * 100 / toPlace;
        }

        private static (string, object)[] Case(CaseData c, int attempt, params (string, object)[] more)
        {
            var all = new List<(string, object)>
            {
                ("level_name", c.CaseId),
                ("level_version", c.Version ?? ""),
                ("story", c.StoryId ?? ""),
                ("difficulty", c.Difficulty ?? ""),
                ("daily", DailyPool.IsDaily(c)),
                ("attempt", (long)attempt),
            };
            all.AddRange(more);
            return all.ToArray();
        }

        private static string Name(AdResult result) =>
            result == AdResult.Rewarded ? "rewarded" : result == AdResult.Closed ? "closed" : "failed";
    }
}
