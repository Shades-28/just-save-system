using UnityEngine;

namespace Rinval.SaveSystem.Demo
{
    /// <summary>
    /// Layer 2 - attribute-based auto-saving.
    ///
    /// Mark the class [Saveable], mark the fields you want persisted [Save].
    /// Then call SaveSystem.SaveSceneSaveables() / LoadSceneSaveables() to
    /// round-trip every [Saveable] MonoBehaviour in the active scene at once.
    ///
    /// No CaptureState. No RestoreState. No boilerplate.
    /// </summary>
    [Saveable("demo:player-stats")]
    public class AttributeSaving : MonoBehaviour
    {
        // ===== These fields persist =====
        [Save] public int level = 1;
        [Save] public float xp;
        [Save] public string title = "Wanderer";
        [Save] public Vector3 lastDeathPoint;

        // [Save("alias")] - pin a stable name on disk independent of the field.
        // Rename the C# field freely; saves keep working.
        [Save("rep")] public int reputationWithGuild;

        // ===== This field does NOT persist (no [Save] attribute) =====
        public float volatileBuffMultiplier = 1.0f;

        [ContextMenu("Mutate state")]
        void Mutate()
        {
            level++;
            xp += 250;
            title = title == "Wanderer" ? "Champion" : "Wanderer";
            lastDeathPoint = transform.position + UnityEngine.Random.insideUnitSphere * 5f;
            reputationWithGuild += 10;
            volatileBuffMultiplier *= 1.1f; // will be lost on load - that's the point
            Debug.Log($"[02] Mutated → level={level}, xp={xp}, title={title}, rep={reputationWithGuild}");
        }

        [ContextMenu("Save scene saveables")]
        void Save() { SaveSystem.SaveSceneSaveables(); Debug.Log("[02] Saved every [Saveable] in the scene."); }

        [ContextMenu("Load scene saveables")]
        void Load() { SaveSystem.LoadSceneSaveables(); Debug.Log($"[02] Loaded. volatileBuffMultiplier was NOT restored - it's still {volatileBuffMultiplier}."); }

        [ContextMenu("Reset to defaults (in-memory)")]
        void ResetMem()
        {
            level = 1; xp = 0; title = "Wanderer"; lastDeathPoint = Vector3.zero;
            reputationWithGuild = 0; volatileBuffMultiplier = 1.0f;
        }
    }
}
