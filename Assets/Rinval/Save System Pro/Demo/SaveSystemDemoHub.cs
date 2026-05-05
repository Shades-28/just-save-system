using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Rinval.SaveSystem.Demo
{
    /// <summary>
    /// The Save System Pro headline demo.
    ///
    /// Drop on an empty GameObject in any scene, press Play.
    /// You get:
    ///   - Live state on the left, refreshed from disk every second.
    ///   - Mode switches on the right (Storage, Encryption, Integrity).
    ///   - One-click SAVE / LOAD / DELETE buttons that show the loop end-to-end.
    ///
    /// Open Rinval > Save System Pro > Save Inspector in a docked window
    /// next to the Game view to record the screen flow.
    /// </summary>
    public class SaveSystemDemoHub : MonoBehaviour
    {
        // ===== Sample game state - any field can be saved =====
        int gold = 0;
        int xp = 0;
        string playerName = "Hero";
        Vector3 checkpoint = Vector3.zero;
        readonly List<string> inventory = new();

        // ===== UI state =====
        Vector2 _leftScroll, _rightScroll, _logScroll;
        readonly List<string> _log = new();
        string _statusLine = "Ready. Pick a Storage / Encryption mode on the right, then SAVE.";
        float _diskRefreshTimer;
        long _diskBytes;
        int _diskKeys;
        string _diskPath = "";

        GUIStyle _h1, _h2, _section, _statusBox, _stateBox, _btn, _btnPrimary;

        void Update()
        {
            // Refresh disk-side stats once per second so the panel feels alive.
            _diskRefreshTimer -= Time.unscaledDeltaTime;
            if (_diskRefreshTimer <= 0f)
            {
                _diskRefreshTimer = 1f;
                _diskPath = SaveSystem.ResolvePath();
                _diskBytes = ResolveDiskSize();
                _diskKeys = CountKeysOnDisk();
            }
        }

        void OnGUI()
        {
            EnsureStyles();
            float pad = 12f;
            float rightWidth = Mathf.Min(440f, Screen.width * 0.38f);
            float leftWidth = Screen.width - rightWidth - pad * 3;

            // ===================== LEFT PANE - LIVE STATE =====================
            GUILayout.BeginArea(new Rect(pad, pad, leftWidth, Screen.height - pad * 2));
            _leftScroll = GUILayout.BeginScrollView(_leftScroll);

            GUILayout.Label("Save System Pro - Live Demo", _h1);
            GUILayout.Label("Switch modes on the right. Hit SAVE. Watch the file change.", _h2);
            GUILayout.Space(8);

            DrawSection("In-memory state", () =>
            {
                GUILayout.Label($"<b>gold</b>: {gold}");
                GUILayout.Label($"<b>xp</b>: {xp}");
                GUILayout.Label($"<b>playerName</b>: {playerName}");
                GUILayout.Label($"<b>checkpoint</b>: {checkpoint}");
                GUILayout.Label($"<b>inventory</b> ({inventory.Count}): " +
                    (inventory.Count == 0 ? "<i>empty</i>" : string.Join(", ", inventory)));
            });

            DrawSection("On disk", () =>
            {
                GUILayout.Label($"<b>Storage</b>: {SaveConfig.Instance.storageMode}");
                GUILayout.Label($"<b>Encryption</b>: {SaveConfig.Instance.encryption}");
                GUILayout.Label($"<b>Integrity</b>: {SaveConfig.Instance.integrity}");
                GUILayout.Label($"<b>Path</b>: {_diskPath}");
                GUILayout.Label($"<b>Size</b>: {(_diskBytes >= 0 ? $"{_diskBytes:N0} bytes" : "(not yet written)")}");
                GUILayout.Label($"<b>Keys on disk</b>: {_diskKeys}");
            });

            DrawSection("Activity log", () =>
            {
                _logScroll = GUILayout.BeginScrollView(_logScroll, GUILayout.MinHeight(180));
                for (int i = _log.Count - 1; i >= 0; i--) GUILayout.Label(_log[i]);
                GUILayout.EndScrollView();
            });

            GUILayout.BeginVertical(_statusBox);
            GUILayout.Label(_statusLine, _h2);
            GUILayout.EndVertical();

            GUILayout.EndScrollView();
            GUILayout.EndArea();

            // ===================== RIGHT PANE - CONTROLS =====================
            GUILayout.BeginArea(new Rect(Screen.width - rightWidth - pad, pad, rightWidth, Screen.height - pad * 2));
            _rightScroll = GUILayout.BeginScrollView(_rightScroll);

            GUILayout.Label("Controls", _h1);

            DrawSection("Mutate state", () =>
            {
                if (Btn("+100 Gold")) { gold += 100; Status($"gold = {gold}"); }
                if (Btn("+50 XP")) { xp += 50; Status($"xp = {xp}"); }
                if (Btn("Toggle name")) { playerName = playerName == "Hero" ? "Aria" : "Hero"; Status($"name = {playerName}"); }
                if (Btn("Move checkpoint")) { checkpoint = transform.position + new Vector3(Random.value, 0, Random.value) * 10f; Status($"checkpoint = {checkpoint}"); }
                if (Btn("Add inventory item")) { inventory.Add(RandomItem()); Status($"+{inventory[^1]}"); }
                if (Btn("Clear inventory")) { inventory.Clear(); Status("inventory cleared"); }
            });

            DrawSection("Storage mode", () =>
            {
                ModeRow("File", SaveConfig.Instance.storageMode == StorageMode.File,
                    () => SwitchStorage(StorageMode.File));
                ModeRow("PlayerPrefs", SaveConfig.Instance.storageMode == StorageMode.PlayerPrefs,
                    () => SwitchStorage(StorageMode.PlayerPrefs));
                GUILayout.Label("File: persistentDataPath/save.dat\nPlayerPrefs: registry / IndexedDB / iOS plist", _h2);
            });

            DrawSection("Encryption", () =>
            {
                ModeRow("Plain JSON", SaveConfig.Instance.encryption == EncryptionMode.None,
                    () => SwitchEncryption(EncryptionMode.None));
                ModeRow("AES-256", SaveConfig.Instance.encryption == EncryptionMode.Aes256,
                    () => SwitchEncryption(EncryptionMode.Aes256));
            });

            DrawSection("Integrity check", () =>
            {
                ModeRow("Off", SaveConfig.Instance.integrity == IntegrityMode.None,
                    () => SwitchIntegrity(IntegrityMode.None));
                ModeRow("SHA-256", SaveConfig.Instance.integrity == IntegrityMode.Sha256,
                    () => SwitchIntegrity(IntegrityMode.Sha256));
            });

            DrawSection("Persistence", () =>
            {
                if (BtnPrimary("SAVE all to disk")) DoSave();
                if (BtnPrimary("LOAD all from disk")) DoLoad();
                if (Btn("Wipe in-memory (no save)")) ResetInMemory();
                if (Btn("DELETE save file")) DeleteFile();
            });

            DrawSection("Inspect", () =>
            {
                if (Btn("List keys to log")) PrintKeys();
                if (Btn("Has(\"gold\") ?")) Log($"Has(\"gold\") = {SaveSystem.Has("gold")}");
            });

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ===== Demo actions =====

        void DoSave()
        {
            SaveSystem.Save("gold", gold);
            SaveSystem.Save("xp", xp);
            SaveSystem.Save("playerName", playerName);
            SaveSystem.Save("checkpoint", checkpoint);
            SaveSystem.Save("inventory", inventory);
            Status($"Saved 5 keys to {SaveConfig.Instance.storageMode}.");
            Log($"SAVE  -> gold={gold}, xp={xp}, name={playerName}, items={inventory.Count}");
            _diskRefreshTimer = 0;
        }

        void DoLoad()
        {
            gold = SaveSystem.Load("gold", 0);
            xp = SaveSystem.Load("xp", 0);
            playerName = SaveSystem.Load("playerName", "Hero");
            checkpoint = SaveSystem.Load("checkpoint", Vector3.zero);
            var loaded = SaveSystem.Load("inventory", new List<string>());
            inventory.Clear();
            inventory.AddRange(loaded);
            Status($"Loaded 5 keys from {SaveConfig.Instance.storageMode}.");
            Log($"LOAD  <- gold={gold}, xp={xp}, name={playerName}, items={inventory.Count}");
        }

        void ResetInMemory()
        {
            gold = 0; xp = 0; playerName = "Hero"; checkpoint = Vector3.zero; inventory.Clear();
            Status("In-memory cleared. Disk untouched. Press LOAD to recover.");
            Log("RESET (memory only)");
        }

        void DeleteFile()
        {
            SaveSystem.DeleteAll();
            Status("Save file deleted from disk.");
            Log("DELETE save file");
            _diskRefreshTimer = 0;
        }

        void PrintKeys()
        {
            var keys = new List<string>(SaveSystem.Keys());
            Log($"KEYS ({keys.Count}): {(keys.Count == 0 ? "(none)" : string.Join(", ", keys))}");
        }

        // ===== Mode switching =====

        void SwitchStorage(StorageMode mode)
        {
            if (SaveConfig.Instance.storageMode == mode) return;
            SaveConfig.Instance.storageMode = mode;
            Status($"Storage mode -> {mode}. Cache dropped, next load reads fresh.");
            Log($"MODE storage -> {mode}");
            _diskRefreshTimer = 0;
        }

        void SwitchEncryption(EncryptionMode mode)
        {
            if (SaveConfig.Instance.encryption == mode) return;
            SaveConfig.Instance.encryption = mode;
            Status($"Encryption -> {mode}. Existing saves with the other mode will fail to load.");
            Log($"MODE encryption -> {mode}");
            _diskRefreshTimer = 0;
        }

        void SwitchIntegrity(IntegrityMode mode)
        {
            if (SaveConfig.Instance.integrity == mode) return;
            SaveConfig.Instance.integrity = mode;
            Status($"Integrity -> {mode}.");
            Log($"MODE integrity -> {mode}");
            _diskRefreshTimer = 0;
        }

        // ===== Disk inspection =====

        long ResolveDiskSize()
        {
            // FileBackend reports a path on disk; PlayerPrefsBackend reports a key name.
            try
            {
                if (SaveConfig.Instance.storageMode == StorageMode.File && File.Exists(_diskPath))
                    return new FileInfo(_diskPath).Length;
            }
            catch { /* path could be a PlayerPrefs key, ignore */ }
            return -1;
        }

        int CountKeysOnDisk()
        {
            // Cheap and honest: SaveSystem.Keys() returns whatever the cache or freshly-loaded file has.
            int n = 0; foreach (var _ in SaveSystem.Keys()) n++;
            return n;
        }

        // ===== UI helpers =====

        void DrawSection(string title, System.Action body)
        {
            GUILayout.Space(6);
            GUILayout.Label(title, _section);
            GUILayout.BeginVertical(_stateBox);
            body();
            GUILayout.EndVertical();
        }

        void ModeRow(string label, bool active, System.Action onClick)
        {
            using (new GUILayout.HorizontalScope())
            {
                GUI.backgroundColor = active ? new Color(0.3f, 0.7f, 1f) : Color.white;
                if (GUILayout.Button((active ? "- " : "  ") + label, _btn, GUILayout.Height(28)))
                    onClick();
                GUI.backgroundColor = Color.white;
            }
        }

        bool Btn(string label) => GUILayout.Button(label, _btn, GUILayout.Height(28));
        bool BtnPrimary(string label)
        {
            GUI.backgroundColor = new Color(0.4f, 0.85f, 0.5f);
            bool clicked = GUILayout.Button(label, _btnPrimary, GUILayout.Height(34));
            GUI.backgroundColor = Color.white;
            return clicked;
        }

        void Status(string msg) { _statusLine = msg; Log(msg); }

        void Log(string msg)
        {
            _log.Add($"[{Time.frameCount,5}] {msg}");
            if (_log.Count > 200) _log.RemoveAt(0);
        }

        static readonly string[] _items = { "Sword", "Shield", "Potion", "Key", "Gem", "Bow", "Arrow", "Map" };
        static string RandomItem() => _items[Random.Range(0, _items.Length)];

        void EnsureStyles()
        {
            if (_h1 != null) return;
            _h1 = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, richText = true };
            _h2 = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Italic, richText = true, wordWrap = true };
            _section = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, richText = true };
            _statusBox = new GUIStyle(GUI.skin.box) { padding = new RectOffset(10, 10, 8, 8), richText = true };
            _stateBox = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10), richText = true };
            _btn = new GUIStyle(GUI.skin.button) { fontSize = 13 };
            _btnPrimary = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };
        }
    }
}
