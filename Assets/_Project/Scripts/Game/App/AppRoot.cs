using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using CaseDoku.Core;
using CaseDoku.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace CaseDoku.Game
{
    // The one place the app is put together.
    // Awake: skin, texts, content, saved progress and services (fast, synchronous).
    // Start: the boot steps behind the loading screen (S00), then Home. Each step is timed in the Console.
    // Real ad and store SDKs replace the offline services here, nowhere else (CreateAds, CreateStore).
    public class AppRoot : MonoBehaviour
    {
        // Windows created behind the loading screen so their first Show does not hitch.
        private static readonly UiName[] WarmWindows =
            { UiName.Main, UiName.Settings, UiName.HowToPlay, UiName.Hearts, UiName.Hints, UiName.GameScreen, UiName.Confirm, UiName.Failed, UiName.Solved, UiName.DailyReward, UiName.AdPreview };

        // Keeps the splash on screen long enough to read as a screen, not a flash.
        private const float MinimumSeconds = 0.8f;

        [SerializeField] private UIManager _ui;
        [SerializeField] private LoadingScreen _loading;
        [SerializeField] private Theme _theme;
        [SerializeField] private TextAsset _strings;
        [SerializeField] private TextAsset _stories;
        [SerializeField] private TextAsset[] _cases;   // bundled cases; later stories load through Addressables
        [SerializeField] private TextAsset[] _daily;   // the Daily pool (a year of cases); each is parsed only on its day
        [SerializeField] private GameController _flow;

        private AppServices _services;

        // For the editor debug menu.
        public AppServices Services => _services;
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        private void Awake()
        {
            Application.targetFrameRate = 60;
            // Unity's 10 px drag threshold is half a millimetre on a 450 ppi phone: a shaky tap on a chip would start
            // a drag and lose the tap. About 2 mm of travel makes it a drag (chips, scroll lists).
            var events = FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (events != null && Screen.dpi > 0f) events.pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt(Screen.dpi * 0.08f));
            _theme.Activate();
            Strings.Load(_strings.text);
            Analytics.SetSink(CreateAnalytics());

            var library = new CaseLibrary(
                CaseJson.ParseStories(_stories.text),
                _cases.Select(c => CaseJson.Parse(c.text)));

            _services = new AppServices(
                new FileSaveStore(Application.persistentDataPath),
                new SystemClock(),
                CreateAds(),
                CreateStore(),
                library,
                DailyPoolFrom(_daily),
                LeaderboardRegistry.Create()); // a server adapter registers here later; null = offline (own time only)

            SyncFeedback();
            _services.Settings.Changed += SyncFeedback;
            _ui.SetServices(_services);
            _loading.RefreshTexts();
            _loading.SetProgress(0.1f);
        }

        private void Start() => Boot(this.GetCancellationTokenOnDestroy()).Forget();

        private async UniTaskVoid Boot(CancellationToken token)
        {
            var log = new StringBuilder("[CaseDoku] Boot");
            Lap(log, "services");
            try
            {
                for (int i = 0; i < WarmWindows.Length; i++)
                {
                    await _ui.Prewarm(WarmWindows[i]);
                    _loading.SetProgress(0.1f + 0.6f * (i + 1) / WarmWindows.Length);
                    await UniTask.Yield(token);
                }
                Lap(log, "windows");

                await WarmFonts(token);
                Lap(log, "fonts");
            }
            catch (OperationCanceledException) { return; }
            catch (Exception e)
            {
                // A failed warm-up only costs a hitch later; still open the game.
                Debug.LogException(e);
            }

            _flow.Begin(_services);
            _loading.SetProgress(1f);
            Lap(log, "home");

            float wait = MinimumSeconds - (float)_clock.Elapsed.TotalSeconds;
            if (wait > 0f) await UniTask.Delay(TimeSpan.FromSeconds(wait), ignoreTimeScale: true, cancellationToken: token);
            await UniTask.WaitUntil(() => _loading.BarCaughtUp, cancellationToken: token);
            await _loading.Hide();
            Debug.Log(log.ToString());
        }

        // TMP draws glyphs into the font atlases the first time they appear; doing it here moves that cost
        // off the first frames of Home. Only the current language: switching later warms on demand.
        private async UniTask WarmFonts(CancellationToken token)
        {
            Lang lang = Locale.Current;
            string chars = Strings.AllText(lang) + "0123456789:/·×+-#%" +
                string.Concat(Catalog.Characters.Values.Select(c => c.Name.Get(lang)));
            TMPro.TMP_FontAsset[] fonts = _theme.FontsFor(lang).ToArray();
            for (int i = 0; i < fonts.Length; i++)
            {
                fonts[i].TryAddCharacters(chars);
                _loading.SetProgress(0.7f + 0.25f * (i + 1) / fonts.Length);
                await UniTask.Yield(token);
            }
        }

        // The real ads (LevelPlay or AdsKit) on devices when one is installed and its keys are set; the test ads in the
        // editor (unless the provider asks to run there too) and otherwise. The provider asks for Remove ads and the
        // level later, once the services exist.
        private IAdService CreateAds()
        {
            bool real = !Application.isEditor || AdRegistry.UseInEditor;
            IAdService provider = real ? AdRegistry.Create(new AdSettings
            {
                AdsRemoved = () => _services != null && _services.Shop.NoAds,
                Level = () => _services != null ? _services.TotalSolved : 0,
            }) : null;
            return provider ?? new PreviewAdService();
        }

        // Firebase on devices when it is installed; in the editor every event is printed to the Console instead.
        private static IAnalyticsSink CreateAnalytics()
        {
            bool real = !Application.isEditor || AnalyticsRegistry.UseInEditor;
            IAnalyticsSink sink = real ? AnalyticsRegistry.Create() : null;
            return sink ?? (Application.isEditor ? new ConsoleAnalyticsSink() : null);
        }

        // The real store (Unity IAP) on devices when it is installed; the offline store in the editor, so the debug
        // menu can drive purchases.
        private static IStoreService CreateStore()
        {
            IStoreService real = Application.isEditor ? null
                : StoreRegistry.Create(new StoreSettings { GooglePlayPublicKey = StoreConfig.GooglePlayPublicKey });
            return real ?? new OfflineStoreService();
        }

        private static DailyPool DailyPoolFrom(TextAsset[] files) =>
            new DailyPool(files
                .Where(f => DailyPool.TryParseId(f.name, out _, out _))
                .Select(f =>
                {
                    DailyPool.TryParseId(f.name, out Difficulty level, out int number);
                    return new DailyEntry(level, number, () => CaseJson.Parse(f.text));
                }));

        private void Lap(StringBuilder log, string step)
        {
            log.Append($" | {step} {_clock.ElapsedMilliseconds} ms");
        }

        private void OnDestroy()
        {
            if (_services != null) _services.Settings.Changed -= SyncFeedback;
        }

        private void SyncFeedback()
        {
            SoundPlayer.Muted = !_services.Settings.Sound;
            Haptics.Enabled = _services.Settings.Vibration;
        }
    }
}
