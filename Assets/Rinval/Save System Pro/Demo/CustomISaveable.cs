using System;
using UnityEngine;

namespace Rinval.SaveSystem.Demo
{
    /// <summary>
    /// The escape hatch. When [Save] attributes aren't enough - computed values,
    /// derived state, custom transformations - implement ISaveable and take full control.
    ///
    /// The pattern: CaptureState() returns a SaveableSnapshot built from a tiny
    /// [Serializable] holder. RestoreState() unpacks it.
    /// </summary>
    [Saveable("demo:boss")]
    public class CustomISaveable : MonoBehaviour, ISaveable
    {
        // Live, computed game state. Not all of it persists.
        public int phase;
        public float currentHp;
        public float maxHp = 1000f;

        // Derived fields. We DON'T want to save HpPercent - we save what we
        // need to recompute it after load.
        public float HpPercent => maxHp > 0 ? currentHp / maxHp : 0f;

        // ISaveable

        // The shape we save. Anything [Serializable] works; this lets us add
        // versioning, compute derived defaults, or massage data on save.
        [Serializable]
        class State
        {
            public int phase;
            public float currentHpFraction; // store fraction, not absolute HP - works if maxHp changes
        }

        public object CaptureState()
        {
            var s = new State
            {
                phase = phase,
                currentHpFraction = HpPercent
            };
            // Wrap the state in a SaveableSnapshot so the system can write it.
            // SaveableSnapshot.Capture(obj) reflects [Save] fields; we have none on State,
            // so we attach the data via a small holder pattern instead:
            return WrapAsSnapshot(s);
        }

        public void RestoreState(object snapshot)
        {
            var s = UnwrapSnapshot<State>((SaveableSnapshot)snapshot);
            phase = s.phase;
            currentHp = s.currentHpFraction * maxHp;  // recompute from fraction
            Debug.Log($"[03] Restored boss → phase={phase}, hp={currentHp}/{maxHp}");
        }

        // Helpers - pack/unpack any [Serializable] state object as a SaveableSnapshot.
        // Pattern works for any ISaveable that wants typed state.

        [Serializable]
        class StateHolder<T> { [Save] public string json; }

        SaveableSnapshot WrapAsSnapshot<T>(T state)
        {
            var holder = new StateHolder<T> { json = JsonUtility.ToJson(state) };
            return SaveableSnapshot.Capture(holder);
        }

        T UnwrapSnapshot<T>(SaveableSnapshot snapshot) where T : class, new()
        {
            var holder = new StateHolder<T>();
            snapshot.RestoreInto(holder);
            return string.IsNullOrEmpty(holder.json) ? new T() : JsonUtility.FromJson<T>(holder.json);
        }

        // Demo buttons

        [ContextMenu("Take damage")]
        void Damage() { currentHp = Mathf.Max(0, currentHp - 100); Debug.Log($"[03] HP → {currentHp}"); }

        [ContextMenu("Advance phase")]
        void Phase() { phase++; Debug.Log($"[03] Phase → {phase}"); }

        [ContextMenu("Save scene")]
        void Save() { SaveSystem.SaveSceneSaveables(); Debug.Log("[03] Saved boss state."); }

        [ContextMenu("Load scene")]
        void Load() { SaveSystem.LoadSceneSaveables(); }

        [ContextMenu("Initialize for testing")]
        void Init() { phase = 1; currentHp = maxHp; }
    }
}
