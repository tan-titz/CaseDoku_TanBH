using System.Collections.Generic;
using CaseDoku.Core;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using UnityEngine;

namespace CaseDoku.Tracking
{
    public static class FirebaseSettings
    {
        // true: the editor sends to Firebase too (needs google-services-desktop.json, made from google-services.json).
        // Keep false: the editor prints every event to the Console instead.
        public static readonly bool UseInEditor = false;
    }

    // Registers Firebase as the analytics sink when this assembly is built (only with the Firebase Analytics SDK
    // installed: Editor/FirebaseDefine.cs sets CASEDOKU_FIREBASE when it finds it).
    internal static class FirebaseBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Register() => AnalyticsRegistry.Register(FirebaseAnalyticsSink.Create, FirebaseSettings.UseInEditor);
    }

    // CaseDoku's events (Core GameEvents) to Firebase Analytics. Firebase's own events (first_open, session_start,
    // screen_view, in_app_purchase...) are collected by the SDK itself. The app is set up by google-services.json
    // (Android) / GoogleService-Info.plist (iOS) in Assets, so there is no key in code.
    internal sealed class FirebaseAnalyticsSink : IAnalyticsSink
    {
        private const int MaxWaiting = 200;

        // Events and user properties sent before Firebase has checked its dependencies wait here (the first ones
        // come at start).
        private readonly Queue<System.Action> _waiting = new Queue<System.Action>();

        private bool _ready;
        private bool _failed;

        public static IAnalyticsSink Create()
        {
            var sink = new FirebaseAnalyticsSink();
            sink.Start();
            return sink;
        }

        private void Start()
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled || task.Result != DependencyStatus.Available)
                {
                    Debug.LogError("[CaseDoku] Firebase is not available: " +
                                   (task.IsFaulted ? task.Exception?.ToString() : task.Result.ToString()));
                    _failed = true;
                    _waiting.Clear();
                    return;
                }
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                _ready = true;
                Debug.Log("[CaseDoku] Firebase ready");
                while (_waiting.Count > 0) _waiting.Dequeue()();
            });
        }

        public void Log(string name, IReadOnlyList<KeyValuePair<string, object>> parameters) =>
            Run(() => Send(name, parameters));

        public void SetUserProperty(string name, string value) =>
            Run(() => FirebaseAnalytics.SetUserProperty(name, value.Length > 36 ? value.Substring(0, 36) : value));

        private void Run(System.Action send)
        {
            if (_failed) return;
            if (_ready) send();
            else if (_waiting.Count < MaxWaiting) _waiting.Enqueue(send);
        }

        private static void Send(string name, IReadOnlyList<KeyValuePair<string, object>> parameters)
        {
            if (parameters.Count == 0)
            {
                FirebaseAnalytics.LogEvent(name);
                return;
            }
            var list = new Parameter[parameters.Count];
            for (int i = 0; i < list.Length; i++) list[i] = ToParameter(parameters[i].Key, parameters[i].Value);
            FirebaseAnalytics.LogEvent(name, list);
        }

        // Firebase takes strings (at most 100 characters), whole numbers and decimals; a bool goes as 1 or 0.
        private static Parameter ToParameter(string key, object value)
        {
            switch (value)
            {
                case bool b: return new Parameter(key, b ? 1L : 0L);
                case int i: return new Parameter(key, (long)i);
                case long l: return new Parameter(key, l);
                case float f: return new Parameter(key, (double)f);
                case double d: return new Parameter(key, d);
                default:
                    string s = value?.ToString() ?? "";
                    return new Parameter(key, s.Length > 100 ? s.Substring(0, 100) : s);
            }
        }
    }
}
