using System;
using System.Collections.Generic;
using UnityEngine;

namespace CaseDoku.UI
{
    public enum Sfx
    {
        Click,      // menu buttons, Undo
        Chip,       // picking a suspect chip
        Tool,       // switching Place / Pencil
        Mark,       // a pencil X lands on a cell (several strokes, picked at random)
        Unmark,     // a person or an X taken off a cell
        Place,      // a person put on a cell
        Wrong,      // the cell is taken or blocked
        Hint,       // a hint revealed
        Board,      // the board building itself at the start of a case
        CaseOpen,   // a case file opened
        HardCase,   // the HARD CASE seal
        Win,        // submit solved
        Fail,       // submit wrong
        PopupOpen,
        PopupClose,
        Reward,     // reward pieces burst out
        RewardLand, // the first reward piece lands on its counter
        Gift,       // the Daily reward box opens
        Purchase,   // a purchase went through
        Unlock,     // rank up, new suspect
        NewChapter, // new story or plot chapter
        Streak      // Daily done, streak up
    }

    // Plays sound effects and the music. Lives in the Main scene; call SoundPlayer.Play(Sfx.X) from anywhere.
    // Silent when the scene has no SoundPlayer or a sound has no clip.
    //
    // Each sound may have several clips (one is picked at random, never the same twice in a row) and a pitch
    // jitter, so a sound heard a hundred times in a case does not tire the ear. Voices come from a small pool,
    // so short sounds overlap instead of cutting each other off; the same sound twice within MinGap plays once.
    public class SoundPlayer : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public Sfx Id;
            public AudioClip[] Clips = new AudioClip[0];
            [Range(0f, 1f)] public float Volume = 1f;
            [Range(0f, 0.2f)] public float PitchJitter;   // ±, e.g. 0.06 = pitch between 0.94 and 1.06
            public bool DucksMusic;                       // big moments push the music down while they play
            public Haptic Haptic;                         // played with the sound; follows the Vibration setting
        }

        private const int Voices = 8;
        private const float MinGap = 0.05f;
        private const float DuckLevel = 0.3f;     // music volume while ducked, times its normal volume
        private const float DuckFadeSpeed = 2f;   // volume per second

        [SerializeField] private List<Entry> _sounds = new();
        [SerializeField] private AudioClip _music;
        [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.35f;

        private static SoundPlayer _instance;
        private static bool _muted;

        private readonly Dictionary<Sfx, Entry> _byId = new();
        private readonly Dictionary<Sfx, float> _lastPlayed = new();
        private readonly Dictionary<Sfx, int> _lastClip = new();
        private AudioSource[] _voices;
        private AudioSource _musicSource;
        private int _nextVoice;
        private float _duckUntil;

        // Follows the Sound setting; AppRoot keeps it in sync (the setting itself is saved in PlayerProgress).
        public static bool Muted
        {
            get => _muted;
            set
            {
                _muted = value;
                if (_instance != null) _instance.ApplyMute();
            }
        }

        private void Awake()
        {
            _instance = this;
            foreach (Entry e in _sounds) _byId[e.Id] = e;

            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) _voices[i] = NewSource(false);
            _musicSource = NewSource(true);
            _musicSource.clip = _music;
            _musicSource.volume = _musicVolume;
            ApplyMute();
        }

        private void Start()
        {
            if (_music != null) _musicSource.Play();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private AudioSource NewSource(bool loop)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        private void ApplyMute()
        {
            if (_voices == null) return;
            foreach (AudioSource v in _voices) v.mute = _muted;
            _musicSource.mute = _muted;
        }

        // Plays the sound and its haptic. Sound off still vibrates, and Vibration off still sounds.
        public static void Play(Sfx id)
        {
            if (_instance == null) return;
            _instance.PlayEntry(id);
        }

        private void PlayEntry(Sfx id)
        {
            if (!_byId.TryGetValue(id, out Entry e)) return;

            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out float last) && now - last < MinGap) return;
            _lastPlayed[id] = now;

            Haptics.Play(e.Haptic);
            if (_muted || e.Clips.Length == 0) return;

            AudioClip clip = PickClip(id, e.Clips);
            if (clip == null) return;

            AudioSource voice = FreeVoice();
            voice.clip = clip;
            voice.volume = e.Volume;
            voice.pitch = 1f + UnityEngine.Random.Range(-e.PitchJitter, e.PitchJitter);
            voice.Play();

            if (e.DucksMusic) _duckUntil = Mathf.Max(_duckUntil, now + clip.length);
        }

        // A random clip, never the one played last time (when there is a choice).
        private AudioClip PickClip(Sfx id, AudioClip[] clips)
        {
            if (clips.Length == 1) return clips[0];
            int pick;
            if (!_lastClip.TryGetValue(id, out int last)) pick = UnityEngine.Random.Range(0, clips.Length);
            else
            {
                pick = UnityEngine.Random.Range(0, clips.Length - 1);
                if (pick >= last) pick++;
            }
            _lastClip[id] = pick;
            return clips[pick];
        }

        // An idle voice if there is one, else the one that started longest ago.
        private AudioSource FreeVoice()
        {
            for (int i = 0; i < Voices; i++)
            {
                AudioSource v = _voices[(_nextVoice + i) % Voices];
                if (v.isPlaying) continue;
                _nextVoice = (_nextVoice + i + 1) % Voices;
                return v;
            }
            AudioSource oldest = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % Voices;
            return oldest;
        }

        private void Update()
        {
            if (_musicSource == null || _music == null) return;
            float target = _musicVolume * (Time.unscaledTime < _duckUntil ? DuckLevel : 1f);
            _musicSource.volume = Mathf.MoveTowards(_musicSource.volume, target, DuckFadeSpeed * Time.unscaledDeltaTime);
        }
    }
}
