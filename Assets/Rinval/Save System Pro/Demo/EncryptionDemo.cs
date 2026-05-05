using UnityEngine;

namespace Rinval.SaveSystem.Demo
{
    /// <summary>
    /// Encryption + integrity. Ship development saves as plain JSON for easy
    /// debugging, then flip on AES-256-CBC + SHA-256 checksum for production.
    ///
    /// Open the file at SaveSystem.ResolvePath() with a text editor between
    /// each context-menu action to watch the difference.
    /// </summary>
    public class EncryptionDemo : MonoBehaviour
    {
        public string secretMessage = "the cake is a lie";
        public int hiddenScore = 9001;

        [ContextMenu("Save WITHOUT encryption (open the file → readable JSON)")]
        void SavePlain()
        {
            var cfg = SaveConfig.Instance;
            cfg.encryptionEnabled = false;
            cfg.checksumEnabled   = true;

            SaveSystem.DeleteAll();
            SaveSystem.Save("secretMessage", secretMessage);
            SaveSystem.Save("hiddenScore", hiddenScore);
            Debug.Log($"[04] Plain save written → {SaveSystem.ResolvePath()}");
            Debug.Log("[04] Open it in a text editor - you'll see your data.");
        }

        [ContextMenu("Save WITH AES-256 encryption (open the file → garbage)")]
        void SaveEncrypted()
        {
            var cfg = SaveConfig.Instance;
            cfg.encryptionEnabled = true;
            cfg.checksumEnabled   = true;

            SaveSystem.DeleteAll();
            SaveSystem.Save("secretMessage", secretMessage);
            SaveSystem.Save("hiddenScore", hiddenScore);
            Debug.Log($"[04] Encrypted save written → {SaveSystem.ResolvePath()}");
            Debug.Log("[04] Open it in a text editor - binary garbage.");
            Debug.Log("[04] But Save Inspector still shows the values, decrypted.");
        }

        [ContextMenu("Load encrypted save")]
        void LoadEncrypted()
        {
            secretMessage = SaveSystem.Load("secretMessage", "(missing)");
            hiddenScore   = SaveSystem.Load("hiddenScore", -1);
            Debug.Log($"[04] Loaded → message='{secretMessage}', score={hiddenScore}");
        }

        [ContextMenu("Try loading with the WRONG key")]
        void LoadWithWrongKey()
        {
            var cfg = SaveConfig.Instance;
            string original = cfg.encryptionKey;
            cfg.encryptionKey = "definitely-not-the-right-key-32!";

            // Drop cache so we re-read from disk with the new key.
            // (The Save Inspector's Refresh button does this in one click.)
            DropCacheForDemo();

            int got = SaveSystem.Load("hiddenScore", -1);
            Debug.Log($"[04] With wrong key: got={got} (default returned, console shows decryption error).");

            cfg.encryptionKey = original; // restore so other demos keep working
            DropCacheForDemo();
        }

        [ContextMenu("Tamper with the file (test integrity)")]
        void Tamper()
        {
            string path = SaveSystem.ResolvePath();
            if (!System.IO.File.Exists(path)) { Debug.LogWarning("[04] No save file - save something first."); return; }

            byte[] bytes = System.IO.File.ReadAllBytes(path);
            for (int i = 0; i < bytes.Length; i += 8) bytes[i] ^= 0xFF;
            System.IO.File.WriteAllBytes(path, bytes);
            Debug.Log("[04] File tampered. Now click 'Load encrypted save' - checksum should reject it.");
        }

        // The package keeps an internal cache. Demos toggle config mid-flight,
        // so we ask the system to forget what it loaded. In real games you
        // never need this - Unity is restarting the process for you anyway.
        static void DropCacheForDemo()
        {
            typeof(SaveSystem).Assembly
                .GetType("Rinval.SaveSystem.SaveManager")?
                .GetMethod("DropCache", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?
                .Invoke(null, new object[] { null });
        }
    }
}
