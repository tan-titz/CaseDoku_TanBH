using System;
using System.IO;
using CaseDoku.Core;
using UnityEngine;

namespace CaseDoku.Game
{
    // PlayerProgress as JSON in persistentDataPath. Writes go to a temp file first and the previous save is
    // kept as .bak, so a crash mid-write never leaves the player without a readable save.
    public sealed class FileSaveStore : ISaveStore
    {
        private readonly string _path;
        private readonly string _backup;
        private readonly string _temp;

        public FileSaveStore(string folder)
        {
            _path = Path.Combine(folder, "progress.json");
            _backup = _path + ".bak";
            _temp = _path + ".tmp";
        }

        public PlayerProgress Load() => Read(_path) ?? Read(_backup);

        public void Save(PlayerProgress progress)
        {
            try
            {
                File.WriteAllText(_temp, JsonUtility.ToJson(progress, true));
                if (File.Exists(_path))
                {
                    File.Copy(_path, _backup, true);
                    File.Delete(_path);
                }
                File.Move(_temp, _path);
            }
            catch (Exception e)
            {
                Debug.LogError("[CaseDoku] Could not save progress: " + e.Message);
            }
        }

        private static PlayerProgress Read(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                return string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<PlayerProgress>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[CaseDoku] Unreadable save {Path.GetFileName(path)}: {e.Message}");
                return null;
            }
        }
    }
}
