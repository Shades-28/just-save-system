using UnityEngine;

namespace Rinval.SaveSystem.Demo
{
    /// <summary>
    /// Read this file first.
    ///
    /// Drop this script on an empty GameObject. With the GameObject selected,
    /// right-click the script in the Inspector and pick the context-menu items
    /// (1) Save sample data, (2) Wipe in-memory, (3) Load from disk.
    ///
    /// Open Rinval → Save System Pro → Save Inspector (top-bar menu) to see the data
    /// land on disk in real time.
    ///
    /// Every API on this page is also available as SSP.* - see line 50.
    /// </summary>
    public class QuickStart : MonoBehaviour
    {
        public int gold = 100;
        public string playerName = "Aria";
        public Vector3 lastCheckpoint;

        [ContextMenu("1. Save sample data")]
        void SaveAll()
        {
            // === The whole API in five lines. ===
            SaveSystem.Save("gold", gold);
            SaveSystem.Save("playerName", playerName);
            SaveSystem.Save("lastCheckpoint", lastCheckpoint);
            Debug.Log("[QuickStart] Saved → " + SaveSystem.ResolvePath());
        }

        [ContextMenu("2. Wipe in-memory (simulate restart)")]
        void Wipe()
        {
            gold = 0; playerName = ""; lastCheckpoint = Vector3.zero;
            Debug.Log("[QuickStart] In-memory wiped. Disk untouched. Now load.");
        }

        [ContextMenu("3. Load from disk")]
        void LoadAll()
        {
            // Each Load takes a default value used when the key is missing.
            gold = SaveSystem.Load("gold", 0);
            playerName = SaveSystem.Load("playerName", "Hero");
            lastCheckpoint = SaveSystem.Load("lastCheckpoint", Vector3.zero);
            Debug.Log($"[QuickStart] Loaded → gold={gold}, name={playerName}, cp={lastCheckpoint}");
        }

        [ContextMenu("4. Same code with the SSP short alias")]
        void DemoShortAlias()
        {
            // SSP is identical to SaveSystem - same class, shorter name.
            SSP.Save("hello", "world");
            string s = SSP.Load("hello", "missing");
            Debug.Log($"[QuickStart] SSP round-trip → {s}");
        }

        [ContextMenu("5. Has / Delete / Keys")]
        void Inspect()
        {
            Debug.Log($"[QuickStart] Has(\"gold\") = {SaveSystem.Has("gold")}");
            Debug.Log($"[QuickStart] All keys: {string.Join(", ", SaveSystem.Keys())}");

            SaveSystem.Delete("hello");
            Debug.Log($"[QuickStart] After Delete(\"hello\"), Has = {SaveSystem.Has("hello")}");
        }

        [ContextMenu("6. Wipe the entire save file")]
        void NukeFile()
        {
            SaveSystem.DeleteAll();
            Debug.Log("[QuickStart] Save file deleted.");
        }
    }
}
