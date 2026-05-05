using System.Collections.Generic;
using UnityEngine;

namespace Rinval.SaveSystem.Demo
{
    /// <summary>
    /// Layer 1, all the basic types. Save and load any value in one line.
    ///
    /// Right-click the component in the Inspector → "Save examples" / "Load examples".
    /// </summary>
    public class PrimitivesAndCollections : MonoBehaviour
    {
        [Header("Primitives")]
        public int health = 100;
        public float stamina = 75.5f;
        public bool tutorialDone = true;
        public string playerName = "Hero";

        [Header("Collections")]
        public List<int> highScores = new() { 9001, 8500, 7200 };
        public List<string> achievements = new() { "first_blood", "marathon" };
        public int[] levelStars = { 3, 2, 3, 1, 0 };

        [Header("Unity types")]
        public Vector3 spawnPosition = new(10, 0, 5);
        public Color teamColor = Color.cyan;

        [ContextMenu("Save examples")]
        void Save()
        {
            // Primitives
            SaveSystem.Save("health", health);
            SaveSystem.Save("stamina", stamina);
            SaveSystem.Save("tutorialDone", tutorialDone);
            SaveSystem.Save("playerName", playerName);

            // Collections - Lists, Arrays, anything [Serializable]
            SaveSystem.Save("highScores", highScores);
            SaveSystem.Save("achievements", achievements);
            SaveSystem.Save("levelStars", levelStars);

            // Unity math types
            SaveSystem.Save("spawnPosition", spawnPosition);
            SaveSystem.Save("teamColor", teamColor);

            Debug.Log("[01] Saved 9 keys. Open the Save Inspector window to see them.");
        }

        [ContextMenu("Load examples")]
        void Load()
        {
            health         = SaveSystem.Load("health", 100);
            stamina        = SaveSystem.Load("stamina", 100f);
            tutorialDone   = SaveSystem.Load("tutorialDone", false);
            playerName     = SaveSystem.Load("playerName", "Hero");
            highScores     = SaveSystem.Load("highScores", new List<int>());
            achievements   = SaveSystem.Load("achievements", new List<string>());
            levelStars     = SaveSystem.Load("levelStars", new int[0]);
            spawnPosition  = SaveSystem.Load("spawnPosition", Vector3.zero);
            teamColor      = SaveSystem.Load("teamColor", Color.white);
            Debug.Log("[01] Loaded everything from disk.");
        }

        [ContextMenu("Reset to designer defaults")]
        void Reset()
        {
            health = 100; stamina = 75.5f; tutorialDone = false; playerName = "Hero";
            highScores = new List<int>(); achievements = new List<string>(); levelStars = new int[0];
            spawnPosition = Vector3.zero; teamColor = Color.white;
        }
    }
}
