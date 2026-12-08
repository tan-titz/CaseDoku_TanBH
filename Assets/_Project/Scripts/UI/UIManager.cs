using System;
using System.Collections.Generic;
using CaseDoku.Core;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;

namespace CaseDoku.UI
{
    // Central UI controller.
    // - Maintains a back-stack of open windows (like Android's activity back stack).
    // - Call UIManager.Instance.Show(UiName.X) from anywhere to open a screen.
    // - Call UIManager.Instance.Hide(UiName.X) or Back() to close the top window.
    //
    // Window prefabs are Addressables whose address is the UiName ("GameScreen", "Settings", ...).
    // A prefab is loaded the first time its window is needed and then kept for the rest of the game.
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Layer Roots (drag from scene hierarchy)")]
        [SerializeField] private Transform _windowLayer;   // full-screen windows
        [SerializeField] private Transform _popupLayer;    // dialogs / drawers on top

        // ── Internal state ─────────────────────────────────────────────────
        private readonly Dictionary<UiName, UIBaseWindow> _prefabs = new();
        private readonly Dictionary<UiName, UIBaseWindow> _cache   = new();
        private readonly List<UIBaseWindow>               _open    = new(); // oldest first; the last one is on top
        private readonly Queue<(UiName name, object param)> _queue  = new();
        private UiName _queuedOpen = UiName.None;
        private AppServices _services;

        // ──────────────────────────────────────────────────────────────────
        #region Unity Events

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            // Mobile back button (Android back / desktop Escape via the new Input System)
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && _open.Count > 0)
                _open[_open.Count - 1].OnBack();
        }

        #endregion

        // ──────────────────────────────────────────────────────────────────
        #region Public API

        // True while any popup is open. Gameplay uses it to stop its timers.
        public bool HasOpenPopup
        {
            get
            {
                foreach (UIBaseWindow window in _open)
                    if (window.Layer == UiLayer.Popup) return true;
                return false;
            }
        }

        // Called once by AppRoot before any window is shown; every window receives these services.
        public void SetServices(AppServices services)
        {
            _services = services;
        }

        // Loads window prefabs in the background so that their first Show does not hitch.
        // Optional: Show loads whatever was not preloaded, it just blocks for a moment to do so.
        public async UniTask Preload(params UiName[] names)
        {
            foreach (UiName name in names)
            {
                if (_prefabs.ContainsKey(name)) continue;

                try
                {
                    GameObject asset = await Addressables.LoadAssetAsync<GameObject>(name.ToString()).ToUniTask();
                    if (this == null) return; // the scene was closed while loading
                    Register(name, asset);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[UIManager] Could not preload {name}: {e.Message}");
                }
            }
        }

        // Loads a window prefab and creates its instance now, hidden, so its first Show is instant.
        // Used behind the loading screen.
        public async UniTask Prewarm(UiName name)
        {
            await Preload(name);
            if (this == null || _cache.ContainsKey(name)) return;
            UIBaseWindow window = GetOrCreate(name);
            if (window != null && !_open.Contains(window)) window.gameObject.SetActive(false);
        }

        // Show a window by name. Optionally pass data to OnShow(param).
        public UIBaseWindow Show(UiName name, object param = null)
        {
            UIBaseWindow window = GetOrCreate(name);
            if (window == null) return null;

            // A window that is already open moves to the top instead of stacking twice.
            _open.Remove(window);
            _open.Add(window);
            window.Show(param);
            return window;
        }

        // Hide a specific window and remove it from the stack.
        public void Hide(UiName name)
        {
            if (!_cache.TryGetValue(name, out UIBaseWindow window)) return;
            if (!_open.Remove(window)) return;

            window.Hide();
            if (name == _queuedOpen) ShowNextQueued();
        }

        // Popups that must not overlap (after Solved: new suspect, rank up, Daily reward, plot, new story) open one
        // at a time, in the order they were queued; the next opens when the previous one closes.
        public void Enqueue(UiName name, object param = null)
        {
            _queue.Enqueue((name, param));
            if (_queuedOpen == UiName.None) ShowNextQueued();
        }

        private void ShowNextQueued()
        {
            _queuedOpen = UiName.None;
            if (_queue.Count == 0) return;
            (UiName name, object param) = _queue.Dequeue();
            _queuedOpen = name;
            if (Show(name, param) == null) ShowNextQueued();
        }

        // Close whatever window is currently on top.
        public void Back()
        {
            if (_open.Count == 0) return;
            Hide(_open[_open.Count - 1].UiName);
        }

        // The window on top of the stack (the last one shown that is still open), or null.
        public UIBaseWindow Top => _open.Count > 0 ? _open[_open.Count - 1] : null;

        // Check if a window is currently open. A window playing its closing animation no longer counts.
        public bool IsShowing(UiName name)
        {
            return _cache.TryGetValue(name, out var w) && _open.Contains(w);
        }

        #endregion

        // ──────────────────────────────────────────────────────────────────
        #region Internal Helpers

        private UIBaseWindow GetOrCreate(UiName name)
        {
            // Return cached instance if already instantiated
            if (_cache.TryGetValue(name, out UIBaseWindow cached)) return cached;

            UIBaseWindow prefab = GetPrefab(name);
            if (prefab == null) return null;

            // Each window prefab says which layer it belongs to
            Transform parent = prefab.Layer == UiLayer.Popup ? _popupLayer : _windowLayer;
            UIBaseWindow instance = Instantiate(prefab, parent, false);

            RectTransform rect = instance.transform as RectTransform;
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                rect.localScale = Vector3.one;
            }

            instance.Init(_services);

            _cache[name] = instance;
            return instance;
        }

        private UIBaseWindow GetPrefab(UiName name)
        {
            if (_prefabs.TryGetValue(name, out UIBaseWindow prefab)) return prefab;

            // Not preloaded: load it right now. Local content, so the wait is short.
            GameObject asset = Addressables.LoadAssetAsync<GameObject>(name.ToString()).WaitForCompletion();
            return Register(name, asset);
        }

        private UIBaseWindow Register(UiName name, GameObject asset)
        {
            UIBaseWindow prefab = asset != null ? asset.GetComponent<UIBaseWindow>() : null;
            if (prefab == null)
            {
                Debug.LogWarning($"[UIManager] No window prefab with the address '{name}'. Run CaseDoku > Build Scene.");
                return null;
            }

            _prefabs[name] = prefab;
            return prefab;
        }

        #endregion
    }
}
