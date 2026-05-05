using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rinval.SaveSystem.Demo
{
    /// <summary>
    /// What a real game's save layer looks like. One [Saveable] component per
    /// system (player, inventory, quests, world). One save call to round-trip
    /// the whole thing. No bookkeeping per field, no manual JSON, no boilerplate.
    ///
    /// To run: drop this on an empty GameObject, hit the context-menu items
    /// in order. Open Save Inspector to watch the data appear on disk.
    /// </summary>
    public class RealGameExample : MonoBehaviour
    {
        [Saveable("demo:player-progression")]
        [Serializable]
        public class PlayerProgression
        {
            [Save] public int level = 1;
            [Save] public int currentZone;
            [Save] public Vector3 spawnPoint;
            [Save] public float playtimeSeconds;
        }

        [Saveable("demo:inventory")]
        [Serializable]
        public class InventoryData
        {
            [Save] public int gold;
            [Save] public List<ItemStack> items = new();
            [Save] public int maxSlots = 20;
        }

        [Serializable]
        public class ItemStack
        {
            public string itemId;
            public int qty;
            public ItemStack() { }
            public ItemStack(string id, int q) { itemId = id; qty = q; }
        }

        [Saveable("demo:quest-log")]
        [Serializable]
        public class QuestLog
        {
            [Save] public List<string> activeQuestIds = new();
            [Save] public List<string> completedQuestIds = new();
        }

        // ===== Live state - all serialized via [Save] above =====
        public PlayerProgression progression = new();
        public InventoryData inventory = new();
        public QuestLog quests = new();

        // ===== Buttons =====

        [ContextMenu("1. Simulate progress")]
        void SimulateProgress()
        {
            progression.level++;
            progression.currentZone = (progression.currentZone + 1) % 5;
            progression.spawnPoint = transform.position + UnityEngine.Random.insideUnitSphere * 10f;
            progression.playtimeSeconds += 90f;

            inventory.gold += 250;
            inventory.items.Add(new ItemStack($"item_{UnityEngine.Random.Range(0, 99)}", UnityEngine.Random.Range(1, 5)));

            if (progression.level % 2 == 0) quests.completedQuestIds.Add($"quest_{progression.level}");
            else quests.activeQuestIds.Add($"quest_{progression.level}");

            Debug.Log($"[06] Progress → lvl {progression.level}, gold {inventory.gold}, " +
                      $"items {inventory.items.Count}, active quests {quests.activeQuestIds.Count}");
        }

        [ContextMenu("2. Save game (one call)")]
        void SaveGame()
        {
            // The whole game state, serialized through Layer 1 in three lines.
            // Each system owns its own key - clean, debuggable, swappable.
            SaveSystem.Save("progression", progression);
            SaveSystem.Save("inventory", inventory);
            SaveSystem.Save("quests", quests);
            Debug.Log($"[06] Game saved → {SaveSystem.ResolvePath()}");
        }

        [ContextMenu("3. Wipe in-memory (simulate quitting the game)")]
        void Wipe()
        {
            progression = new PlayerProgression();
            inventory   = new InventoryData();
            quests      = new QuestLog();
            Debug.Log("[06] In-memory state cleared. Disk is untouched. Click Load Game.");
        }

        [ContextMenu("4. Load game (one call)")]
        void LoadGame()
        {
            progression = SaveSystem.Load("progression", new PlayerProgression());
            inventory   = SaveSystem.Load("inventory", new InventoryData());
            quests      = SaveSystem.Load("quests", new QuestLog());
            Debug.Log($"[06] Game loaded → lvl {progression.level}, " +
                      $"gold {inventory.gold}, items {inventory.items.Count}.");
        }

        [ContextMenu("5. New game (delete save file)")]
        void NewGame()
        {
            SaveSystem.DeleteAll();
            Wipe();
            Debug.Log("[06] New game. Save file deleted, in-memory state reset.");
        }
    }
}
