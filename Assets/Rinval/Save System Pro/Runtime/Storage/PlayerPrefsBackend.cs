using System;
using UnityEngine;

namespace Rinval.SaveSystem
{
    /// <summary>
    /// Stores save data in Unity's PlayerPrefs as Base64-encoded blobs.
    /// One PlayerPrefs key per "file name" the caller passes. Useful for:
    ///   - WebGL builds (PlayerPrefs maps to IndexedDB automatically).
    ///   - Tiny saves (settings, profile slot pointer) that don't justify a real file.
    ///   - Cloud-synced PlayerPrefs (Steam, mobile) where the platform handles the upload.
    ///
    /// PlayerPrefs has size limits on some platforms (iOS truncates >1MB).
    /// For large worlds, use FileBackend instead.
    /// </summary>
    public class PlayerPrefsBackend : IStorageBackend
    {
        const string KeyPrefix = "Rinval.SaveSystem::";

        public string ResolvePath(string fileName) => KeyPrefix + fileName;

        public bool Exists(string fileName) => PlayerPrefs.HasKey(ResolvePath(fileName));

        public byte[] Read(string fileName)
        {
            string key = ResolvePath(fileName);
            if (!PlayerPrefs.HasKey(key)) return null;
            string b64 = PlayerPrefs.GetString(key);
            if (string.IsNullOrEmpty(b64)) return null;
            try { return Convert.FromBase64String(b64); }
            catch (FormatException)
            {
                Debug.LogWarning($"[Rinval.SaveSystem] PlayerPrefs key '{key}' is not valid Base64. Treating as missing.");
                return null;
            }
        }

        public void Write(string fileName, byte[] data)
        {
            string key = ResolvePath(fileName);
            PlayerPrefs.SetString(key, Convert.ToBase64String(data ?? Array.Empty<byte>()));
            PlayerPrefs.Save();
        }

        public void Delete(string fileName)
        {
            string key = ResolvePath(fileName);
            if (PlayerPrefs.HasKey(key))
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }
    }
}
