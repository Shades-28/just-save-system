using UnityEngine;

namespace Rinval.SaveSystem.Demo
{
    /// <summary>
    /// Most games want at least three save files: settings, profile, and progress.
    /// Each can have its own encryption flag, format, and lifecycle.
    ///
    /// Pass a third argument to Save / Load / Has / Delete to pick the file.
    /// </summary>
    public class MultipleFiles : MonoBehaviour
    {
        const string SettingsFile = "settings.dat";
        const string ProfileFile  = "profile.dat";
        const string WorldFile    = "world.dat";

        [Header("Settings (small, frequent)")]
        public float musicVolume = 0.8f;
        public bool fullscreen = true;

        [Header("Profile (per-account)")]
        public string accountName = "Player";
        public int totalPlaytimeMinutes;

        [Header("World (the big one)")]
        public Vector3 lastWorldPosition;
        public int chunksUnlocked = 12;

        [ContextMenu("Save everything to its own file")]
        void SaveAll()
        {
            SaveSystem.Save("musicVolume", musicVolume, SettingsFile);
            SaveSystem.Save("fullscreen", fullscreen, SettingsFile);

            SaveSystem.Save("accountName", accountName, ProfileFile);
            SaveSystem.Save("totalPlaytimeMinutes", totalPlaytimeMinutes, ProfileFile);

            SaveSystem.Save("lastWorldPosition", lastWorldPosition, WorldFile);
            SaveSystem.Save("chunksUnlocked", chunksUnlocked, WorldFile);

            Debug.Log("[05] Wrote 3 separate files. Open the Save Inspector and switch the 'File' field to inspect each.");
        }

        [ContextMenu("Load everything")]
        void LoadAll()
        {
            musicVolume          = SaveSystem.Load("musicVolume", 1f, SettingsFile);
            fullscreen           = SaveSystem.Load("fullscreen", true, SettingsFile);
            accountName          = SaveSystem.Load("accountName", "Player", ProfileFile);
            totalPlaytimeMinutes = SaveSystem.Load("totalPlaytimeMinutes", 0, ProfileFile);
            lastWorldPosition    = SaveSystem.Load("lastWorldPosition", Vector3.zero, WorldFile);
            chunksUnlocked       = SaveSystem.Load("chunksUnlocked", 0, WorldFile);
            Debug.Log("[05] Loaded all three files.");
        }

        [ContextMenu("Delete only world (keep settings + profile)")]
        void NukeWorld()
        {
            SaveSystem.DeleteAll(WorldFile);
            Debug.Log("[05] World wiped - settings and profile untouched. Used for 'New Game' UI.");
        }

        [ContextMenu("Show what's in each file")]
        void ListAll()
        {
            Debug.Log($"[05] {SettingsFile} → keys: {string.Join(", ", SaveSystem.Keys(SettingsFile))}");
            Debug.Log($"[05] {ProfileFile}  → keys: {string.Join(", ", SaveSystem.Keys(ProfileFile))}");
            Debug.Log($"[05] {WorldFile}    → keys: {string.Join(", ", SaveSystem.Keys(WorldFile))}");
        }

        [ContextMenu("Reveal save folder")]
        void OpenFolder() => UnityEngine.Application.OpenURL("file://" + UnityEngine.Application.persistentDataPath);
    }
}
