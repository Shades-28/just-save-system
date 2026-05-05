using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Rinval.SaveSystem
{
    /// <summary>
    /// Internal orchestrator. Reads and writes the on-disk SaveData container,
    /// applies encryption + checksum, caches loaded files in memory.
    /// User code talks to <see cref="SaveSystem"/>, not this directly.
    /// </summary>
    internal static class SaveManager
    {
        static readonly Dictionary<string, SaveData> _cache = new Dictionary<string, SaveData>();
        static readonly FileBackend _fileBackend = new FileBackend();
        static readonly PlayerPrefsBackend _playerPrefsBackend = new PlayerPrefsBackend();
        static IStorageBackend _backendOverride;
        static StorageMode _lastSeenStorageMode = StorageMode.File;

        /// <summary>
        /// Returns the backend chosen by the active SaveConfig, unless an
        /// explicit override was set (e.g., custom backend or test injection).
        /// </summary>
        public static IStorageBackend Backend
        {
            get
            {
                if (_backendOverride != null) return _backendOverride;
                return SaveConfig.Instance.storageMode switch
                {
                    StorageMode.PlayerPrefs => _playerPrefsBackend,
                    _ => _fileBackend,
                };
            }
            set => _backendOverride = value;
        }

        /// <summary>
        /// If the active SaveConfig storage mode has changed since we last saw it,
        /// drop the in-memory cache so the next load re-reads from the new backend.
        /// Called at every public entry point so cache stays correct under live mode-switching.
        /// </summary>
        static void HonorStorageModeChange()
        {
            if (_backendOverride != null) return;
            var mode = SaveConfig.Instance.storageMode;
            if (mode == _lastSeenStorageMode) return;
            _cache.Clear();
            _lastSeenStorageMode = mode;
        }

        public static SaveData Load(string fileName)
        {
            HonorStorageModeChange();
            if (_cache.TryGetValue(fileName, out var cached)) return cached;

            var config = SaveConfig.Instance;
            byte[] raw = Backend.Read(fileName);
            SaveData data;

            if (raw == null || raw.Length == 0)
            {
                data = new SaveData { version = config.currentSaveVersion };
            }
            else
            {
                data = Decode(raw, config) ?? new SaveData { version = config.currentSaveVersion };
            }

            _cache[fileName] = data;
            return data;
        }

        public static void Save(string fileName, SaveData data)
        {
            HonorStorageModeChange();
            var config = SaveConfig.Instance;
            data.timestamp = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            byte[] encoded = Encode(data, config);
            Backend.Write(fileName, encoded);
            _cache[fileName] = data;
        }

        public static void Flush(string fileName)
        {
            if (_cache.TryGetValue(fileName, out var data)) Save(fileName, data);
        }

        public static void Delete(string fileName)
        {
            HonorStorageModeChange();
            Backend.Delete(fileName);
            _cache.Remove(fileName);
        }

        public static void DropCache(string fileName = null)
        {
            if (fileName == null) _cache.Clear();
            else _cache.Remove(fileName);
        }

        public static byte[] Encode(SaveData data, SaveConfig config)
        {
            string json = JsonUtility.ToJson(new Wrapper(data), config.prettyPrintJson);
            byte[] bytes = Encoding.UTF8.GetBytes(json);

            if (config.encryption == EncryptionMode.Aes256)
                bytes = AesEncryptor.Encrypt(bytes, config.encryptionKey);

            if (config.integrity == IntegrityMode.Sha256)
                bytes = ChecksumValidator.Append(bytes);

            return bytes;
        }

        public static SaveData Decode(byte[] raw, SaveConfig config)
        {
            byte[] payload = raw;

            if (config.integrity == IntegrityMode.Sha256)
            {
                if (!ChecksumValidator.Verify(raw, out payload))
                {
                    Debug.LogError("[Rinval.SaveSystem] Checksum failed - save file may be tampered or corrupt.");
                    return null;
                }
            }

            if (config.encryption == EncryptionMode.Aes256)
            {
                try { payload = AesEncryptor.Decrypt(payload, config.encryptionKey); }
                catch (System.Exception e)
                {
                    Debug.LogError($"[Rinval.SaveSystem] Decryption failed: {e.Message}");
                    return null;
                }
            }

            string json = Encoding.UTF8.GetString(payload);
            try
            {
                var wrapper = JsonUtility.FromJson<Wrapper>(json);
                return wrapper != null ? wrapper.ToSaveData() : null;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Rinval.SaveSystem] Save file parse failed: {e.Message}");
                return null;
            }
        }

        // JsonUtility can't serialize Dictionary directly - flatten to parallel lists.
        [System.Serializable]
        class Wrapper
        {
            public int version;
            public long timestamp;
            public List<string> keys = new List<string>();
            public List<string> values = new List<string>();

            public Wrapper() { }
            public Wrapper(SaveData data)
            {
                version = data.version;
                timestamp = data.timestamp;
                foreach (var kv in data.entries)
                {
                    keys.Add(kv.Key);
                    values.Add(kv.Value);
                }
            }

            public SaveData ToSaveData()
            {
                var d = new SaveData { version = version, timestamp = timestamp };
                int count = System.Math.Min(keys?.Count ?? 0, values?.Count ?? 0);
                for (int i = 0; i < count; i++) d.entries[keys[i]] = values[i];
                return d;
            }
        }
    }
}
