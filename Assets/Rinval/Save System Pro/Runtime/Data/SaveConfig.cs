using UnityEngine;

namespace Rinval.SaveSystem
{
    public enum StorageMode
    {
        /// <summary>Write to <c>Application.persistentDataPath</c>. Default. Best for most games.</summary>
        File = 0,
        /// <summary>Write to Unity's PlayerPrefs. Best for tiny saves and WebGL fallback.</summary>
        PlayerPrefs = 1,
    }

    public enum EncryptionMode
    {
        /// <summary>Save data is plaintext JSON. Easy to debug, easy to cheat.</summary>
        None = 0,
        /// <summary>AES-256-CBC with a configurable key. Default for production builds.</summary>
        Aes256 = 1,
    }

    public enum IntegrityMode
    {
        /// <summary>No tamper detection. Faster, smaller files.</summary>
        None = 0,
        /// <summary>SHA-256 checksum appended. Detects any single-byte tamper.</summary>
        Sha256 = 1,
    }

    [CreateAssetMenu(fileName = "SaveConfig", menuName = "Rinval/Save System Pro/Save Config", order = 0)]
    public class SaveConfig : ScriptableObject
    {
        [Header("Where saves live")]
        public StorageMode storageMode = StorageMode.File;
        public string defaultFileName = "save.dat";

        [Header("Security")]
        public EncryptionMode encryption = EncryptionMode.None;
        public IntegrityMode integrity = IntegrityMode.Sha256;
        public string encryptionKey = "RinvalSaveSystemDevKey32CharsLong!";

        [Header("Format")]
        public bool prettyPrintJson = true;

        [Header("Versioning")]
        public int currentSaveVersion = 1;

        // Compat shims for the v1.0 boolean API. Internal code uses the enums.
        public bool encryptionEnabled
        {
            get => encryption != EncryptionMode.None;
            set => encryption = value ? EncryptionMode.Aes256 : EncryptionMode.None;
        }

        public bool checksumEnabled
        {
            get => integrity != IntegrityMode.None;
            set => integrity = value ? IntegrityMode.Sha256 : IntegrityMode.None;
        }

        static SaveConfig _instance;

        public static SaveConfig Instance
        {
            get
            {
                if (_instance != null) return _instance;
                _instance = Resources.Load<SaveConfig>("SaveConfig");
                if (_instance == null)
                {
                    _instance = CreateInstance<SaveConfig>();
                    _instance.name = "SaveConfig (Runtime Default)";
                }
                return _instance;
            }
        }

        /// <summary>
        /// Test/inspector hook: forget the cached singleton so the next access re-resolves
        /// the asset. Lets the SaveConfig inspector drag-drop a different asset and see it
        /// take effect without restarting Play mode.
        /// </summary>
        public static void ResetCachedInstance() => _instance = null;
    }
}
