using System.IO;
using UnityEditor;
using UnityEngine;

namespace Rinval.SaveSystem
{
    /// <summary>
    /// Top-bar menu under Rinval → Save System Pro (top-level, not nested under Tools).
    /// All paths route to the active save file resolved by SaveConfig.
    /// </summary>
    public static class SaveSystemMenu
    {
        const string Root = "Rinval/Save System Pro/";

        [MenuItem(Root + "Save Inspector", priority = 0)]
        public static void OpenInspector() => SaveInspectorWindow.Open();

        [MenuItem(Root + "Open Save Folder", priority = 20)]
        public static void OpenSaveFolder()
        {
            string path = Application.persistentDataPath;
            if (!Directory.Exists(path))
            {
                UnityEngine.Debug.LogWarning($"[Rinval.SaveSystem] persistentDataPath does not exist yet: {path}");
                return;
            }
            EditorUtility.RevealInFinder(path);
        }

        [MenuItem(Root + "Reveal Active Save File", priority = 21)]
        public static void RevealActiveSave()
        {
            string path = SaveSystem.ResolvePath();
            if (File.Exists(path)) EditorUtility.RevealInFinder(path);
            else EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        [MenuItem(Root + "Clear Active Save", priority = 40)]
        public static void ClearActiveSave()
        {
            string path = SaveSystem.ResolvePath();
            if (!EditorUtility.DisplayDialog(
                    "Clear Active Save",
                    $"Delete this file?\n\n{path}\n\nThis cannot be undone (the .bak backup will remain if it exists).",
                    "Delete", "Cancel"))
                return;

            SaveSystem.DeleteAll();
            UnityEngine.Debug.Log($"[Rinval.SaveSystem] Cleared {path}");
            SaveInspectorWindow.RefreshIfOpen();
        }

        [MenuItem(Root + "Clear ALL Save Files (persistentDataPath)", priority = 41)]
        public static void ClearAllSaves()
        {
            string dir = Application.persistentDataPath;
            if (!Directory.Exists(dir)) return;

            if (!EditorUtility.DisplayDialog(
                    "Clear ALL save files",
                    $"This will delete EVERY .dat / .bak / .tmp file in:\n\n{dir}\n\nUnrelated files in that folder are kept. Continue?",
                    "Delete", "Cancel"))
                return;

            int count = 0;
            foreach (var ext in new[] { "*.dat", "*.bak", "*.tmp" })
                foreach (var f in Directory.GetFiles(dir, ext))
                {
                    try { File.Delete(f); count++; } catch { /* ignore */ }
                }
            UnityEngine.Debug.Log($"[Rinval.SaveSystem] Deleted {count} file(s) from {dir}");
            SaveInspectorWindow.RefreshIfOpen();
        }

        [MenuItem(Root + "Testing/Corrupt Active Save", priority = 100)]
        public static void CorruptActiveSave()
        {
            string path = SaveSystem.ResolvePath();
            if (!File.Exists(path))
            {
                UnityEngine.Debug.LogWarning("[Rinval.SaveSystem] No active save file to corrupt.");
                return;
            }
            var bytes = File.ReadAllBytes(path);
            for (int i = 0; i < bytes.Length; i += 8) bytes[i] ^= 0xFF;
            File.WriteAllBytes(path, bytes);
            UnityEngine.Debug.Log($"[Rinval.SaveSystem] Corrupted {path} - load should fail and trigger checksum recovery path.");
        }

        [MenuItem(Root + "Testing/Restore Backup (.bak)", priority = 101)]
        public static void RestoreBackup()
        {
            string path = SaveSystem.ResolvePath();
            string bak = path + ".bak";
            if (!File.Exists(bak))
            {
                UnityEngine.Debug.LogWarning($"[Rinval.SaveSystem] No backup found at {bak}");
                return;
            }
            File.Copy(bak, path, overwrite: true);
            UnityEngine.Debug.Log($"[Rinval.SaveSystem] Restored backup → {path}");
            SaveInspectorWindow.RefreshIfOpen();
        }

        [MenuItem(Root + "Documentation", priority = 200)]
        public static void OpenDocs()
        {
            Application.OpenURL("https://rinvalai.com/save-system-pro");
        }

        [MenuItem(Root + "About", priority = 201)]
        public static void About()
        {
            EditorUtility.DisplayDialog(
                "Save System Pro",
                "Save System Pro 1.0.0\nby Rinval Games\n\nDirect API + attribute saving + slots + AES-256 + migration.\n\nuse Rinval.SaveSystem;\n\ncontact@rinvalai.com",
                "OK");
        }
    }
}
