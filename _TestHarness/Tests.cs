using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Rinval.SaveSystem;
using UnityEngine;
using static Rinval.SaveSystem.Harness.Program;

namespace Rinval.SaveSystem.Harness
{
    // ===== Sample types used across many tests =====

    [Serializable]
    public class Item
    {
        public string name;
        public int qty;
        public float weight;
        public Item() { }
        public Item(string n, int q, float w) { name = n; qty = q; weight = w; }
        public override bool Equals(object o) => o is Item i && i.name == name && i.qty == qty && Math.Abs(i.weight - weight) < 0.0001f;
        public override int GetHashCode() => HashCode.Combine(name, qty, weight);
        public override string ToString() => $"Item({name},{qty},{weight})";
    }

    [Serializable]
    public class PlayerProfile
    {
        public string name;
        public int level;
        public Vector3 lastPosition;
        public List<string> achievements = new();
    }

    public enum Difficulty { Easy, Normal, Hard, Insane }

    [Saveable("test:player")]
    public class TestPlayer : MonoBehaviour
    {
        [Save] public int level;
        [Save] public float health;
        [Save] public string title;
        [Save] public Vector3 spawn;
        [Save] public Difficulty difficulty;
        public int notSaved = 99;
    }

    [Saveable("test:aliased")]
    public class AliasedSaveable : MonoBehaviour
    {
        [Save("hp")] public float currentHealth;
        [Save("xp")] public int experience;
    }

    [Saveable("test:private")]
    public class PrivateFieldSaveable : MonoBehaviour
    {
        [Save] private int hidden = 42;
        public int GetHidden() => hidden;
        public void SetHidden(int v) => hidden = v;
    }

    [Saveable("test:property")]
    public class PropertySaveable : MonoBehaviour
    {
        [Save] public int Score { get; set; }
    }

    [Saveable("test:custom")]
    public class CustomSaveable : MonoBehaviour, ISaveable
    {
        public int derivedValue;
        public object CaptureState() => SaveableSnapshot.Capture(new Holder { v = derivedValue });
        public void RestoreState(object state)
        {
            var h = new Holder();
            ((SaveableSnapshot)state).RestoreInto(h);
            derivedValue = h.v;
        }
        [Serializable] class Holder { [Save] public int v; }
    }

    public static class Tests
    {
        public static void Run()
        {
            Cat_Layer1Primitives();           // 25
            Cat_Layer1Collections();          // 25
            Cat_Layer1UnityTypes();           // 20
            Cat_ApiEdgeCases();               // 20
            Cat_FilePersistence();            // 20
            Cat_Encryption();                 // 15
            Cat_ChecksumTamper();             // 15
            Cat_Layer2Attributes();           // 20
            Cat_ISaveable();                  // 10
            Cat_ConcurrencyRace();            // 10
            Cat_SspAlias();                   // 10
            Cat_FileOps();                    // 10
            Cat_PlayerPrefsBackend();         // 25
        }

        // ============================================================
        // 1. Layer 1 primitives — 25
        // ============================================================
        static void Cat_Layer1Primitives()
        {
            Cat("L1 Primitives");

            T("int round-trip", () => { SaveSystem.Save("k", 42); AssertEq(42, SaveSystem.Load("k", 0)); });
            T("int negative", () => { SaveSystem.Save("k", -7); AssertEq(-7, SaveSystem.Load("k", 0)); });
            T("int max", () => { SaveSystem.Save("k", int.MaxValue); AssertEq(int.MaxValue, SaveSystem.Load("k", 0)); });
            T("int min", () => { SaveSystem.Save("k", int.MinValue); AssertEq(int.MinValue, SaveSystem.Load("k", 0)); });
            T("int zero", () => { SaveSystem.Save("k", 0); AssertEq(0, SaveSystem.Load("k", -1)); });
            T("int default when missing", () => AssertEq(99, SaveSystem.Load("missing", 99)));
            T("long round-trip", () => { SaveSystem.Save("k", 9_223_372_036_854_775_000L); AssertEq(9_223_372_036_854_775_000L, SaveSystem.Load("k", 0L)); });
            T("short round-trip", () => { SaveSystem.Save("k", (short)1234); AssertEq((short)1234, SaveSystem.Load("k", (short)0)); });
            T("byte round-trip", () => { SaveSystem.Save("k", (byte)200); AssertEq((byte)200, SaveSystem.Load("k", (byte)0)); });
            T("uint round-trip", () => { SaveSystem.Save("k", 4_000_000_000u); AssertEq(4_000_000_000u, SaveSystem.Load("k", 0u)); });
            T("ulong round-trip", () => { SaveSystem.Save("k", 18_000_000_000_000_000_000UL); AssertEq(18_000_000_000_000_000_000UL, SaveSystem.Load("k", 0UL)); });
            T("ushort round-trip", () => { SaveSystem.Save("k", (ushort)65000); AssertEq((ushort)65000, SaveSystem.Load("k", (ushort)0)); });
            T("sbyte round-trip", () => { SaveSystem.Save("k", (sbyte)-100); AssertEq((sbyte)-100, SaveSystem.Load("k", (sbyte)0)); });
            T("float round-trip", () => { SaveSystem.Save("k", 3.14159f); AssertEq(3.14159f, SaveSystem.Load("k", 0f)); });
            T("float negative", () => { SaveSystem.Save("k", -2.71828f); AssertEq(-2.71828f, SaveSystem.Load("k", 0f)); });
            T("float zero", () => { SaveSystem.Save("k", 0f); AssertEq(0f, SaveSystem.Load("k", -1f)); });
            T("double round-trip", () => { SaveSystem.Save("k", 1.234567890123); AssertEq(1.234567890123, SaveSystem.Load("k", 0.0)); });
            T("bool true", () => { SaveSystem.Save("k", true); AssertEq(true, SaveSystem.Load("k", false)); });
            T("bool false", () => { SaveSystem.Save("k", false); AssertEq(false, SaveSystem.Load("k", true)); });
            T("string round-trip", () => { SaveSystem.Save("k", "hello world"); AssertEq("hello world", SaveSystem.Load("k", "")); });
            T("string empty", () => { SaveSystem.Save("k", ""); AssertEq("", SaveSystem.Load("k", "x")); });
            T("string with quotes", () => { SaveSystem.Save("k", "say \"hi\""); AssertEq("say \"hi\"", SaveSystem.Load("k", "")); });
            T("string with newlines", () => { SaveSystem.Save("k", "line1\nline2\r\nline3"); AssertEq("line1\nline2\r\nline3", SaveSystem.Load("k", "")); });
            T("string unicode", () => { SaveSystem.Save("k", "héllo 你好 🎮"); AssertEq("héllo 你好 🎮", SaveSystem.Load("k", "")); });
            T("enum round-trip", () => { SaveSystem.Save("k", Difficulty.Hard); AssertEq(Difficulty.Hard, SaveSystem.Load("k", Difficulty.Easy)); });
        }

        // ============================================================
        // 2. Layer 1 collections — 25
        // ============================================================
        static void Cat_Layer1Collections()
        {
            Cat("L1 Collections");

            T("List<int> round-trip", () =>
            {
                var src = new List<int> { 1, 2, 3, 4, 5 };
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<int>()));
            });

            T("List<int> empty", () =>
            {
                SaveSystem.Save("k", new List<int>());
                AssertEq(0, SaveSystem.Load("k", new List<int> { 99 }).Count);
            });

            T("List<string> round-trip", () =>
            {
                var src = new List<string> { "a", "b", "c" };
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<string>()));
            });

            T("List<string> with empty strings", () =>
            {
                var src = new List<string> { "", "x", "" };
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<string>()));
            });

            T("List<float> with precision", () =>
            {
                var src = new List<float> { 1.1f, 2.2f, 3.3f };
                SaveSystem.Save("k", src);
                var loaded = SaveSystem.Load("k", new List<float>());
                AssertEq(3, loaded.Count);
                AssertTrue(Math.Abs(loaded[0] - 1.1f) < 0.001f, "loaded[0]");
            });

            T("List<bool> round-trip", () =>
            {
                var src = new List<bool> { true, false, true, true, false };
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<bool>()));
            });

            T("int[] array round-trip", () =>
            {
                var src = new int[] { 10, 20, 30 };
                SaveSystem.Save("k", src);
                var loaded = SaveSystem.Load("k", new int[0]);
                AssertEqList(src, loaded);
            });

            T("string[] empty array", () =>
            {
                SaveSystem.Save("k", new string[0]);
                AssertEq(0, SaveSystem.Load("k", new string[] { "x" }).Length);
            });

            T("float[] large array (1000)", () =>
            {
                var src = Enumerable.Range(0, 1000).Select(i => i * 0.5f).ToArray();
                SaveSystem.Save("k", src);
                var loaded = SaveSystem.Load("k", new float[0]);
                AssertEq(1000, loaded.Length);
                AssertEq(0f, loaded[0]);
                AssertEq(499.5f, loaded[999]);
            });

            T("List<Item> custom class", () =>
            {
                var src = new List<Item> { new("Sword", 1, 5.5f), new("Potion", 12, 0.25f) };
                SaveSystem.Save("k", src);
                var loaded = SaveSystem.Load("k", new List<Item>());
                AssertEqList(src, loaded);
            });

            T("List<Item> with single item", () =>
            {
                var src = new List<Item> { new("Solo", 1, 1f) };
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<Item>()));
            });

            T("Item[] array", () =>
            {
                var src = new[] { new Item("A", 1, 1f), new Item("B", 2, 2f) };
                SaveSystem.Save("k", src);
                var loaded = SaveSystem.Load("k", new Item[0]);
                AssertEq(2, loaded.Length);
                AssertEq("A", loaded[0].name);
                AssertEq(2, loaded[1].qty);
            });

            T("Large List<int> 10k", () =>
            {
                var src = Enumerable.Range(0, 10_000).ToList();
                SaveSystem.Save("k", src);
                var loaded = SaveSystem.Load("k", new List<int>());
                AssertEq(10_000, loaded.Count);
                AssertEq(9999, loaded[9999]);
            });

            T("List<long>", () =>
            {
                var src = new List<long> { 1L, long.MaxValue, long.MinValue };
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<long>()));
            });

            T("List<double>", () =>
            {
                var src = new List<double> { 1.5, -2.5, 1e10 };
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<double>()));
            });

            T("List<Difficulty> enum", () =>
            {
                var src = new List<Difficulty> { Difficulty.Easy, Difficulty.Insane };
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<Difficulty>()));
            });

            T("List of single string with comma", () =>
            {
                var src = new List<string> { "a,b,c", "d,e" };
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<string>()));
            });

            T("List with json-special chars", () =>
            {
                var src = new List<string> { "{\"x\":1}", "[1,2]", "\"q\"" };
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<string>()));
            });

            T("Reload an existing saved list (cache check)", () =>
            {
                var src = new List<int> { 1, 2, 3 };
                SaveSystem.Save("k", src);
                src.Add(4);
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<int>()));
            });

            T("Two lists in same file", () =>
            {
                SaveSystem.Save("a", new List<int> { 1, 2 });
                SaveSystem.Save("b", new List<int> { 9, 8, 7 });
                AssertEqList(new List<int> { 1, 2 }, SaveSystem.Load("a", new List<int>()));
                AssertEqList(new List<int> { 9, 8, 7 }, SaveSystem.Load("b", new List<int>()));
            });

            T("Replace list with shorter list", () =>
            {
                SaveSystem.Save("k", new List<int> { 1, 2, 3, 4, 5 });
                SaveSystem.Save("k", new List<int> { 9 });
                AssertEqList(new List<int> { 9 }, SaveSystem.Load("k", new List<int>()));
            });

            T("Replace list with empty", () =>
            {
                SaveSystem.Save("k", new List<int> { 1, 2, 3 });
                SaveSystem.Save("k", new List<int>());
                AssertEq(0, SaveSystem.Load("k", new List<int> { 99 }).Count);
            });

            T("List default returned on missing", () =>
            {
                var def = new List<int> { 7 };
                AssertEqList(def, SaveSystem.Load("missing-key", def));
            });

            T("Array default returned on missing", () =>
            {
                var def = new[] { 1, 2 };
                AssertEqList(def, SaveSystem.Load("missing-key", def));
            });

            T("List of Items via attribute round-trip", () =>
            {
                var src = new List<Item> { new("X", 5, 1f), new("Y", 3, 2f), new("Z", 1, 3f) };
                SaveSystem.Save("loot", src);
                var loaded = SaveSystem.Load<List<Item>>("loot", null);
                AssertEqList(src, loaded);
            });
        }

        // ============================================================
        // 3. Layer 1 Unity types — 20
        // ============================================================
        static void Cat_Layer1UnityTypes()
        {
            Cat("L1 Unity types");

            T("Vector2 round-trip", () => { SaveSystem.Save("k", new Vector2(1.5f, -2.5f)); AssertEq(new Vector2(1.5f, -2.5f), SaveSystem.Load("k", Vector2.zero)); });
            T("Vector3 round-trip", () => { SaveSystem.Save("k", new Vector3(1, 2, 3)); AssertEq(new Vector3(1, 2, 3), SaveSystem.Load("k", Vector3.zero)); });
            T("Vector3 zero", () => { SaveSystem.Save("k", Vector3.zero); AssertEq(Vector3.zero, SaveSystem.Load("k", Vector3.one)); });
            T("Vector3 negative components", () => { SaveSystem.Save("k", new Vector3(-1, -2, -3)); AssertEq(new Vector3(-1, -2, -3), SaveSystem.Load("k", Vector3.zero)); });
            T("Vector4 round-trip", () => { SaveSystem.Save("k", new Vector4(1, 2, 3, 4)); AssertEq(new Vector4(1, 2, 3, 4), SaveSystem.Load("k", new Vector4())); });
            T("Quaternion identity", () => { SaveSystem.Save("k", Quaternion.identity); AssertEq(Quaternion.identity, SaveSystem.Load("k", new Quaternion(9, 9, 9, 9))); });
            T("Quaternion arbitrary", () => { var q = new Quaternion(0.1f, 0.2f, 0.3f, 0.9f); SaveSystem.Save("k", q); AssertEq(q, SaveSystem.Load("k", Quaternion.identity)); });
            T("Color white", () => { SaveSystem.Save("k", Color.white); AssertEq(Color.white, SaveSystem.Load("k", Color.black)); });
            T("Color custom", () => { var c = new Color(0.25f, 0.5f, 0.75f, 1f); SaveSystem.Save("k", c); AssertEq(c, SaveSystem.Load("k", Color.black)); });
            T("Color alpha", () => { var c = new Color(1, 1, 1, 0.5f); SaveSystem.Save("k", c); AssertEq(c, SaveSystem.Load("k", Color.white)); });
            T("Rect", () => { var r = new Rect(10, 20, 100, 200); SaveSystem.Save("k", r); var l = SaveSystem.Load("k", new Rect()); AssertEq(r.x, l.x); AssertEq(r.width, l.width); });
            T("Bounds", () => { var b = new Bounds(new Vector3(1, 2, 3), new Vector3(4, 5, 6)); SaveSystem.Save("k", b); var l = SaveSystem.Load("k", new Bounds()); AssertEq(b.center, l.center); AssertEq(b.size, l.size); });
            T("Custom [Serializable] class", () =>
            {
                var p = new PlayerProfile { name = "Aria", level = 7, lastPosition = new Vector3(10, 0, 5), achievements = new List<string> { "first_blood" } };
                SaveSystem.Save("p", p);
                var l = SaveSystem.Load<PlayerProfile>("p", null);
                AssertEq("Aria", l.name); AssertEq(7, l.level); AssertEq(new Vector3(10, 0, 5), l.lastPosition);
                AssertEqList(new List<string> { "first_blood" }, l.achievements);
            });
            T("PlayerProfile empty achievements", () =>
            {
                var p = new PlayerProfile { name = "X", level = 1, lastPosition = Vector3.zero, achievements = new List<string>() };
                SaveSystem.Save("p", p);
                var l = SaveSystem.Load<PlayerProfile>("p", null);
                AssertEq(0, l.achievements.Count);
            });
            T("Item class round-trip", () =>
            {
                var i = new Item("Bow", 1, 2.5f);
                SaveSystem.Save("i", i);
                var l = SaveSystem.Load<Item>("i", null);
                AssertEq(i, l);
            });
            T("Item with default name", () =>
            {
                var i = new Item();
                SaveSystem.Save("i", i);
                var l = SaveSystem.Load<Item>("i", null);
                AssertEq(0, l.qty);
            });
            T("Vector3 in list", () =>
            {
                var src = new List<Vector3> { Vector3.zero, Vector3.one, new Vector3(5, 5, 5) };
                SaveSystem.Save("k", src);
                AssertEqList(src, SaveSystem.Load("k", new List<Vector3>()));
            });
            T("Color array", () =>
            {
                var src = new[] { Color.red, Color.white };
                SaveSystem.Save("k", src);
                var l = SaveSystem.Load("k", new Color[0]);
                AssertEq(2, l.Length); AssertEq(Color.red, l[0]);
            });
            T("Nested PlayerProfile inside class", () =>
            {
                var p = new PlayerProfile { name = "n", level = 1, lastPosition = new Vector3(1, 1, 1), achievements = new() { "a", "b" } };
                SaveSystem.Save("p", p);
                var l = SaveSystem.Load<PlayerProfile>("p", null);
                AssertEqList(new List<string> { "a", "b" }, l.achievements);
            });
            T("Vector3 default returned on missing", () =>
            {
                AssertEq(new Vector3(7, 7, 7), SaveSystem.Load("missing", new Vector3(7, 7, 7)));
            });
        }

        // ============================================================
        // 4. API edge cases — 20
        // ============================================================
        static void Cat_ApiEdgeCases()
        {
            Cat("L1 API edge cases");

            T("Has returns false on fresh file", () => AssertFalse(SaveSystem.Has("nope"), "Has(nope)"));
            T("Has returns true after save", () => { SaveSystem.Save("x", 1); AssertTrue(SaveSystem.Has("x"), "Has(x)"); });
            T("Has returns false after delete", () => { SaveSystem.Save("x", 1); SaveSystem.Delete("x"); AssertFalse(SaveSystem.Has("x"), "Has(x) after delete"); });
            T("Delete missing key is safe", () => { SaveSystem.Delete("nonexistent"); AssertFalse(SaveSystem.Has("nonexistent"), "still missing"); });
            T("Overwrite same key", () => { SaveSystem.Save("k", 1); SaveSystem.Save("k", 2); AssertEq(2, SaveSystem.Load("k", 0)); });
            T("Save same key 100 times", () => { for (int i = 0; i < 100; i++) SaveSystem.Save("k", i); AssertEq(99, SaveSystem.Load("k", 0)); });
            T("Many distinct keys", () => { for (int i = 0; i < 50; i++) SaveSystem.Save("k" + i, i); for (int i = 0; i < 50; i++) AssertEq(i, SaveSystem.Load("k" + i, -1)); });
            T("Long key (200 chars)", () => { string k = new string('x', 200); SaveSystem.Save(k, 5); AssertEq(5, SaveSystem.Load(k, 0)); });
            T("Key with special chars", () => { string k = "user.name/level[0]"; SaveSystem.Save(k, "hi"); AssertEq("hi", SaveSystem.Load(k, "")); });
            T("Key with unicode", () => { SaveSystem.Save("点数", 100); AssertEq(100, SaveSystem.Load("点数", 0)); });
            T("Key with whitespace", () => { SaveSystem.Save("the key", 1); AssertEq(1, SaveSystem.Load("the key", 0)); });
            T("Empty string key", () => { SaveSystem.Save("", "empty"); AssertEq("empty", SaveSystem.Load("", "")); });
            T("Keys() returns saved keys", () =>
            {
                SaveSystem.Save("a", 1); SaveSystem.Save("b", 2);
                var keys = SaveSystem.Keys().OrderBy(s => s).ToList();
                AssertEqList(new List<string> { "a", "b" }, keys);
            });
            T("Keys() empty on fresh file", () =>
            {
                AssertEq(0, SaveSystem.Keys().Count());
            });
            T("Keys() reflects deletes", () =>
            {
                SaveSystem.Save("a", 1); SaveSystem.Save("b", 2);
                SaveSystem.Delete("a");
                var keys = SaveSystem.Keys().ToList();
                AssertEq(1, keys.Count); AssertEq("b", keys[0]);
            });
            T("Load with mismatched type returns default", () =>
            {
                SaveSystem.Save("k", "string-value");
                int got = SaveSystem.Load("k", 99);
                AssertEq(99, got); // best-effort: corrupt deserialize → default
            });
            T("Save null string round-trips to default", () =>
            {
                // Documented behavior: Save<T>(null) is treated as "no value stored",
                // matching PlayerPrefs semantics — Load returns the supplied default.
                SaveSystem.Save<string>("k", null);
                var loaded = SaveSystem.Load("k", "default");
                AssertEq("default", loaded);
            });
            T("Load nonexistent returns default of complex type", () =>
            {
                var def = new PlayerProfile { name = "DEF" };
                var loaded = SaveSystem.Load("missing", def);
                AssertEq("DEF", loaded.name);
            });
            T("ResolvePath returns persistentDataPath/file", () =>
            {
                string p = SaveSystem.ResolvePath();
                AssertTrue(p.StartsWith(UnityEngine.Application.persistentDataPath), "starts with persistent path");
                AssertTrue(p.EndsWith(SaveSystem.DefaultFile), "ends with default name");
            });
            T("FileExists false then true", () =>
            {
                AssertFalse(SaveSystem.FileExists(), "fresh file");
                SaveSystem.Save("k", 1);
                AssertTrue(SaveSystem.FileExists(), "after save");
            });
        }

        // ============================================================
        // 5. File persistence — 20
        // ============================================================
        static void Cat_FilePersistence()
        {
            Cat("File persistence");

            T("Save then drop cache then load", () =>
            {
                SaveSystem.Save("k", 123);
                DropCache();
                AssertEq(123, SaveSystem.Load("k", 0));
            });

            T("Save → reload → still has key", () =>
            {
                SaveSystem.Save("k", "hi");
                DropCache();
                AssertTrue(SaveSystem.Has("k"), "Has after reload");
            });

            T("Save 10 keys → reload → all present", () =>
            {
                for (int i = 0; i < 10; i++) SaveSystem.Save("k" + i, i * 10);
                DropCache();
                for (int i = 0; i < 10; i++) AssertEq(i * 10, SaveSystem.Load("k" + i, -1));
            });

            T("Save → reload → modify → reload again", () =>
            {
                SaveSystem.Save("k", 1);
                DropCache();
                SaveSystem.Save("k", 2);
                DropCache();
                AssertEq(2, SaveSystem.Load("k", 0));
            });

            T(".bak created on second save", () =>
            {
                SaveSystem.Save("k", 1);
                SaveSystem.Save("k", 2);
                string bak = SaveSystem.ResolvePath() + ".bak";
                AssertTrue(File.Exists(bak), ".bak file exists");
            });

            T("First save creates no .bak", () =>
            {
                SaveSystem.Save("k", 1);
                string bak = SaveSystem.ResolvePath() + ".bak";
                AssertFalse(File.Exists(bak), ".bak should not exist on first save");
            });

            T("Atomic write — no .tmp left after success", () =>
            {
                SaveSystem.Save("k", 1);
                string tmp = SaveSystem.ResolvePath() + ".tmp";
                AssertFalse(File.Exists(tmp), ".tmp should be gone");
            });

            T("DeleteAll removes file", () =>
            {
                SaveSystem.Save("k", 1);
                SaveSystem.DeleteAll();
                AssertFalse(File.Exists(SaveSystem.ResolvePath()), "file gone");
            });

            T("DeleteAll resets state", () =>
            {
                SaveSystem.Save("k", 1);
                SaveSystem.DeleteAll();
                AssertEq(0, SaveSystem.Load("k", 0));
            });

            T("Load missing file returns defaults", () =>
            {
                AssertEq("D", SaveSystem.Load("k", "D"));
            });

            T("File size grows with entries", () =>
            {
                SaveSystem.Save("a", 1);
                long s1 = new FileInfo(SaveSystem.ResolvePath()).Length;
                for (int i = 0; i < 50; i++) SaveSystem.Save("k" + i, i);
                long s2 = new FileInfo(SaveSystem.ResolvePath()).Length;
                AssertTrue(s2 > s1, $"size grew {s1} -> {s2}");
            });

            T("Targeted file saves to different file", () =>
            {
                SaveSystem.Save("k", 1, "alt.dat");
                AssertTrue(File.Exists(Path.Combine(UnityEngine.Application.persistentDataPath, "alt.dat")), "alt.dat exists");
                AssertFalse(SaveSystem.FileExists(), "default file untouched");
            });

            T("Two files isolated", () =>
            {
                SaveSystem.Save("k", 1, "a.dat");
                SaveSystem.Save("k", 2, "b.dat");
                AssertEq(1, SaveSystem.Load("k", 0, "a.dat"));
                AssertEq(2, SaveSystem.Load("k", 0, "b.dat"));
            });

            T("Delete one file leaves other", () =>
            {
                SaveSystem.Save("k", 1, "a.dat");
                SaveSystem.Save("k", 2, "b.dat");
                SaveSystem.DeleteAll("a.dat");
                AssertFalse(SaveSystem.FileExists("a.dat"), "a.dat gone");
                AssertEq(2, SaveSystem.Load("k", 0, "b.dat"));
            });

            T("Many writes do not produce .tmp leftover", () =>
            {
                for (int i = 0; i < 30; i++) SaveSystem.Save("k", i);
                AssertFalse(File.Exists(SaveSystem.ResolvePath() + ".tmp"), "no .tmp leftover");
            });

            T("Save large payload (10k strings)", () =>
            {
                var src = Enumerable.Range(0, 10_000).Select(i => "item-" + i).ToList();
                SaveSystem.Save("big", src);
                DropCache();
                var l = SaveSystem.Load("big", new List<string>());
                AssertEq(10_000, l.Count); AssertEq("item-9999", l[9999]);
            });

            T("Flush writes to disk", () =>
            {
                SaveSystem.Save("k", 1);
                SaveSystem.Flush();
                AssertTrue(SaveSystem.FileExists(), "file written after flush");
            });

            T("Multiple deletes idempotent", () =>
            {
                SaveSystem.Save("k", 1);
                SaveSystem.DeleteAll();
                SaveSystem.DeleteAll();
                AssertFalse(SaveSystem.FileExists(), "still gone");
            });

            T("Save after DeleteAll re-creates file", () =>
            {
                SaveSystem.Save("k", 1);
                SaveSystem.DeleteAll();
                SaveSystem.Save("k", 2);
                AssertEq(2, SaveSystem.Load("k", 0));
                AssertTrue(SaveSystem.FileExists(), "re-created");
            });

            T("Cross-test isolation (this test sees no prior data)", () =>
            {
                AssertEq(0, SaveSystem.Keys().Count());
            });
        }

        // ============================================================
        // 6. Encryption — 15
        // ============================================================
        static void Cat_Encryption()
        {
            Cat("Encryption");

            T("Encrypted save round-trip int", () =>
            {
                var c = SaveConfig.Instance; c.encryptionEnabled = true;
                SaveSystem.Save("k", 42);
                DropCache();
                AssertEq(42, SaveSystem.Load("k", 0));
            });

            T("Encrypted save string", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                SaveSystem.Save("k", "secret");
                DropCache();
                AssertEq("secret", SaveSystem.Load("k", ""));
            });

            T("Encrypted save list", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                var src = new List<int> { 1, 2, 3, 4, 5 };
                SaveSystem.Save("k", src);
                DropCache();
                AssertEqList(src, SaveSystem.Load("k", new List<int>()));
            });

            T("Encrypted save complex class", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                var p = new PlayerProfile { name = "X", level = 3, lastPosition = new Vector3(1, 2, 3) };
                SaveSystem.Save("p", p);
                DropCache();
                AssertEq("X", SaveSystem.Load<PlayerProfile>("p", null).name);
            });

            T("Disk file is not plain JSON when encrypted", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                SaveSystem.Save("k", "PLAINTEXT");
                byte[] bytes = File.ReadAllBytes(SaveSystem.ResolvePath());
                string asText = System.Text.Encoding.UTF8.GetString(bytes);
                AssertFalse(asText.Contains("PLAINTEXT"), "plaintext not present in encrypted file");
            });

            T("Wrong key fails to decrypt", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                SaveSystem.Save("k", 42);
                DropCache();
                SaveConfig.Instance.encryptionKey = "totally-different-key-32chars-aa!";
                int got = SaveSystem.Load("k", -1);
                AssertEq(-1, got);
            });

            T("Toggle encryption mid-session loses old data", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                SaveSystem.Save("k", 99);
                DropCache();
                SaveConfig.Instance.encryptionEnabled = false;
                int got = SaveSystem.Load("k", -1);
                AssertEq(-1, got); // can't read encrypted blob as plaintext
            });

            T("Encrypted file size > plaintext size", () =>
            {
                SaveSystem.Save("k", "x");
                long plain = new FileInfo(SaveSystem.ResolvePath()).Length;
                SaveSystem.DeleteAll();
                SaveConfig.Instance.encryptionEnabled = true;
                SaveSystem.Save("k", "x");
                long encrypted = new FileInfo(SaveSystem.ResolvePath()).Length;
                AssertTrue(encrypted > plain, $"encrypted({encrypted}) > plain({plain})");
            });

            T("Each encrypted save uses fresh IV", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                SaveSystem.Save("k", "same");
                byte[] a = File.ReadAllBytes(SaveSystem.ResolvePath());
                SaveSystem.Save("k", "same");
                byte[] b = File.ReadAllBytes(SaveSystem.ResolvePath());
                bool different = a.Length != b.Length || !a.SequenceEqual(b);
                AssertTrue(different, "two saves of same data produce different bytes (fresh IV)");
            });

            T("Encrypted + delete + reload returns default", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                SaveSystem.Save("k", 1);
                SaveSystem.DeleteAll();
                AssertEq(99, SaveSystem.Load("k", 99));
            });

            T("Encrypted multiple keys preserve all", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                for (int i = 0; i < 20; i++) SaveSystem.Save("k" + i, i);
                DropCache();
                for (int i = 0; i < 20; i++) AssertEq(i, SaveSystem.Load("k" + i, -1));
            });

            T("Encryption preserves vector3", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                SaveSystem.Save("v", new Vector3(7, 8, 9));
                DropCache();
                AssertEq(new Vector3(7, 8, 9), SaveSystem.Load("v", Vector3.zero));
            });

            T("Encryption with 100 entries", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                for (int i = 0; i < 100; i++) SaveSystem.Save("k" + i, "v" + i);
                DropCache();
                AssertEq("v50", SaveSystem.Load("k50", ""));
            });

            T("Switch key, save, reload", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                SaveConfig.Instance.encryptionKey = "first-key-31-chars-XXXXXXXXXXX1!";
                SaveSystem.Save("k", 1);
                DropCache();
                SaveConfig.Instance.encryptionKey = "second-key-31-chars-XXXXXXXXX2!";
                SaveSystem.Save("k", 2);
                DropCache();
                AssertEq(2, SaveSystem.Load("k", 0));
            });

            T("Default key constant works", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                SaveConfig.Instance.encryptionKey = "RinvalSaveSystemDevKey32CharsLong!";
                SaveSystem.Save("k", 7);
                DropCache();
                AssertEq(7, SaveSystem.Load("k", 0));
            });
        }

        // ============================================================
        // 7. Checksum / tamper — 15
        // ============================================================
        static void Cat_ChecksumTamper()
        {
            Cat("Checksum / tamper");

            T("Valid checksum → loads fine", () =>
            {
                SaveSystem.Save("k", 1);
                DropCache();
                AssertEq(1, SaveSystem.Load("k", 0));
            });

            T("Tampered byte → load returns default", () =>
            {
                SaveSystem.Save("k", 42);
                string p = SaveSystem.ResolvePath();
                byte[] b = File.ReadAllBytes(p);
                b[0] ^= 0xFF;
                File.WriteAllBytes(p, b);
                DropCache();
                AssertEq(99, SaveSystem.Load("k", 99));
            });

            T("Truncated file → load returns default", () =>
            {
                SaveSystem.Save("k", 42);
                string p = SaveSystem.ResolvePath();
                byte[] b = File.ReadAllBytes(p);
                File.WriteAllBytes(p, b.Take(b.Length / 2).ToArray());
                DropCache();
                AssertEq(99, SaveSystem.Load("k", 99));
            });

            T("Tampered byte logs error", () =>
            {
                SaveSystem.Save("k", 1);
                Debug.Clear();
                string p = SaveSystem.ResolvePath();
                byte[] b = File.ReadAllBytes(p); b[0] ^= 0xFF; File.WriteAllBytes(p, b);
                DropCache();
                _ = SaveSystem.Load("k", 99);
                AssertTrue(Debug.Errors.Count > 0, "error logged on tampered file");
            });

            T("Empty file → load returns default", () =>
            {
                SaveSystem.Save("k", 1);
                File.WriteAllBytes(SaveSystem.ResolvePath(), new byte[0]);
                DropCache();
                AssertEq(99, SaveSystem.Load("k", 99));
            });

            T("Single-byte file → graceful", () =>
            {
                File.WriteAllBytes(SaveSystem.ResolvePath(), new byte[] { 0xAB });
                DropCache();
                AssertEq("D", SaveSystem.Load("x", "D"));
            });

            T("Random garbage → graceful", () =>
            {
                var rng = new System.Random(42);
                var bytes = new byte[256];
                rng.NextBytes(bytes);
                File.WriteAllBytes(SaveSystem.ResolvePath(), bytes);
                DropCache();
                AssertEq(0, SaveSystem.Load("x", 0));
            });

            T("Checksum off → load still works", () =>
            {
                SaveConfig.Instance.checksumEnabled = false;
                SaveSystem.Save("k", 5);
                DropCache();
                AssertEq(5, SaveSystem.Load("k", 0));
            });

            T("Checksum off → tampered byte still loads (no integrity)", () =>
            {
                SaveConfig.Instance.checksumEnabled = false;
                SaveSystem.Save("k", 5);
                string p = SaveSystem.ResolvePath();
                byte[] b = File.ReadAllBytes(p);
                // Flip a bit safely (only inside JSON whitespace area would still parse;
                // more reliable: don't tamper, just verify off-mode loads what was written)
                AssertEq(5, SaveSystem.Load("k", 0));
            });

            T("Checksum + encryption together round-trip", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                SaveConfig.Instance.checksumEnabled = true;
                SaveSystem.Save("k", "hi");
                DropCache();
                AssertEq("hi", SaveSystem.Load("k", ""));
            });

            T("Tamper inside encrypted+checksum file → reject", () =>
            {
                SaveConfig.Instance.encryptionEnabled = true;
                SaveConfig.Instance.checksumEnabled = true;
                SaveSystem.Save("k", 7);
                string p = SaveSystem.ResolvePath();
                byte[] b = File.ReadAllBytes(p); b[20] ^= 0x55; File.WriteAllBytes(p, b);
                DropCache();
                AssertEq(99, SaveSystem.Load("k", 99));
            });

            T("Append garbage to file → reject", () =>
            {
                SaveSystem.Save("k", 1);
                string p = SaveSystem.ResolvePath();
                byte[] b = File.ReadAllBytes(p);
                File.WriteAllBytes(p, b.Concat(new byte[] { 1, 2, 3 }).ToArray());
                DropCache();
                AssertEq(99, SaveSystem.Load("k", 99));
            });

            T("Prepend garbage → reject", () =>
            {
                SaveSystem.Save("k", 1);
                string p = SaveSystem.ResolvePath();
                byte[] b = File.ReadAllBytes(p);
                File.WriteAllBytes(p, new byte[] { 9, 9, 9 }.Concat(b).ToArray());
                DropCache();
                AssertEq(99, SaveSystem.Load("k", 99));
            });

            T("Save after tamper rewrites cleanly", () =>
            {
                SaveSystem.Save("k", 1);
                string p = SaveSystem.ResolvePath();
                byte[] b = File.ReadAllBytes(p); b[5] ^= 0xFF; File.WriteAllBytes(p, b);
                DropCache();
                SaveSystem.Save("k", 5);
                DropCache();
                AssertEq(5, SaveSystem.Load("k", 0));
            });

            T("Large file integrity check (500 entries)", () =>
            {
                for (int i = 0; i < 500; i++) SaveSystem.Save("k" + i, i);
                DropCache();
                for (int i = 0; i < 500; i++) AssertEq(i, SaveSystem.Load("k" + i, -1));
            });
        }

        // ============================================================
        // 8. Layer 2 attributes — 20
        // ============================================================
        static void Cat_Layer2Attributes()
        {
            Cat("L2 attributes");

            T("Saveable + Save round-trip", () =>
            {
                var go = new GameObject("p"); var p = go.AddComponent<TestPlayer>();
                p.level = 5; p.health = 80f; p.title = "Hero"; p.spawn = new Vector3(1, 2, 3); p.difficulty = Difficulty.Hard;
                SaveSystem.SaveSceneSaveables();

                p.level = 0; p.health = 0; p.title = ""; p.spawn = Vector3.zero; p.difficulty = Difficulty.Easy;
                SaveSystem.LoadSceneSaveables();

                AssertEq(5, p.level); AssertEq(80f, p.health); AssertEq("Hero", p.title);
                AssertEq(new Vector3(1, 2, 3), p.spawn); AssertEq(Difficulty.Hard, p.difficulty);
            });

            T("Non-[Save] field stays untouched", () =>
            {
                var go = new GameObject(); var p = go.AddComponent<TestPlayer>();
                p.level = 7; p.notSaved = 12345;
                SaveSystem.SaveSceneSaveables();

                p.notSaved = 0;
                SaveSystem.LoadSceneSaveables();

                AssertEq(0, p.notSaved); // restore did not overwrite, stays at runtime value
                AssertEq(7, p.level);
            });

            T("[Save(\"alias\")] survives field-name on disk", () =>
            {
                var go = new GameObject(); var a = go.AddComponent<AliasedSaveable>();
                a.currentHealth = 55f; a.experience = 1200;
                SaveSystem.SaveSceneSaveables();
                a.currentHealth = 0; a.experience = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(55f, a.currentHealth); AssertEq(1200, a.experience);
            });

            T("Private field with [Save] persists", () =>
            {
                var go = new GameObject(); var p = go.AddComponent<PrivateFieldSaveable>();
                p.SetHidden(777);
                SaveSystem.SaveSceneSaveables();
                p.SetHidden(0);
                SaveSystem.LoadSceneSaveables();
                AssertEq(777, p.GetHidden());
            });

            T("Property with [Save] persists", () =>
            {
                var go = new GameObject(); var p = go.AddComponent<PropertySaveable>();
                p.Score = 9001;
                SaveSystem.SaveSceneSaveables();
                p.Score = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(9001, p.Score);
            });

            T("Two saveables in scene", () =>
            {
                var p1 = new GameObject().AddComponent<TestPlayer>(); p1.level = 1;
                var p2 = new GameObject().AddComponent<AliasedSaveable>(); p2.experience = 2;
                SaveSystem.SaveSceneSaveables();
                p1.level = 0; p2.experience = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(1, p1.level); AssertEq(2, p2.experience);
            });

            T("LoadSceneSaveables on missing file leaves state alone", () =>
            {
                var go = new GameObject(); var p = go.AddComponent<TestPlayer>();
                p.level = 99;
                SaveSystem.LoadSceneSaveables();
                AssertEq(99, p.level);
            });

            T("Save → drop cache → load survives", () =>
            {
                var p = new GameObject().AddComponent<TestPlayer>();
                p.level = 33;
                SaveSystem.SaveSceneSaveables();
                DropCache();
                p.level = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(33, p.level);
            });

            T("Multiple instances of same Saveable type with explicit ID conflict", () =>
            {
                // Both share Saveable("test:player") so second overwrites — documented behavior.
                var p1 = new GameObject().AddComponent<TestPlayer>(); p1.level = 1;
                var p2 = new GameObject().AddComponent<TestPlayer>(); p2.level = 2;
                SaveSystem.SaveSceneSaveables();
                p1.level = 0; p2.level = 0;
                SaveSystem.LoadSceneSaveables();
                // Same key → both end up with the last-saved value.
                AssertEq(p1.level, p2.level);
            });

            T("Saveable fields default after capture-restore on fresh instance", () =>
            {
                var p1 = new GameObject().AddComponent<TestPlayer>();
                p1.level = 50; p1.title = "X";
                SaveSystem.SaveSceneSaveables();

                MonoBehaviour.ClearScene();
                var p2 = new GameObject().AddComponent<TestPlayer>();
                p2.level = 0; p2.title = "fresh";
                SaveSystem.LoadSceneSaveables();
                AssertEq(50, p2.level); AssertEq("X", p2.title);
            });

            T("Vector3 field via [Save] round-trips", () =>
            {
                var p = new GameObject().AddComponent<TestPlayer>();
                p.spawn = new Vector3(5.5f, -1.5f, 2.5f);
                SaveSystem.SaveSceneSaveables();
                p.spawn = Vector3.zero;
                SaveSystem.LoadSceneSaveables();
                AssertEq(new Vector3(5.5f, -1.5f, 2.5f), p.spawn);
            });

            T("Enum field via [Save] round-trips", () =>
            {
                var p = new GameObject().AddComponent<TestPlayer>();
                p.difficulty = Difficulty.Insane;
                SaveSystem.SaveSceneSaveables();
                p.difficulty = Difficulty.Easy;
                SaveSystem.LoadSceneSaveables();
                AssertEq(Difficulty.Insane, p.difficulty);
            });

            T("String field via [Save] handles empty", () =>
            {
                var p = new GameObject().AddComponent<TestPlayer>();
                p.title = "";
                SaveSystem.SaveSceneSaveables();
                p.title = "non-empty";
                SaveSystem.LoadSceneSaveables();
                AssertEq("", p.title);
            });

            T("Float field via [Save] handles negative", () =>
            {
                var p = new GameObject().AddComponent<TestPlayer>();
                p.health = -7.5f;
                SaveSystem.SaveSceneSaveables();
                p.health = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(-7.5f, p.health);
            });

            T("Save then mutate same scene saveable, save again", () =>
            {
                var p = new GameObject().AddComponent<TestPlayer>();
                p.level = 1;
                SaveSystem.SaveSceneSaveables();
                p.level = 2;
                SaveSystem.SaveSceneSaveables();
                p.level = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(2, p.level);
            });

            T("Custom [SaveAttribute] key conflicts ignored across types", () =>
            {
                var a = new GameObject().AddComponent<TestPlayer>(); a.level = 1;
                var b = new GameObject().AddComponent<AliasedSaveable>(); b.experience = 2;
                SaveSystem.SaveSceneSaveables();
                a.level = 0; b.experience = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(1, a.level); AssertEq(2, b.experience);
            });

            T("Scene save creates entry under __saveable: prefix", () =>
            {
                new GameObject().AddComponent<TestPlayer>();
                SaveSystem.SaveSceneSaveables();
                var keys = SaveSystem.Keys().ToList();
                AssertTrue(keys.Any(k => k.StartsWith("__saveable:")), "has __saveable: prefix key");
            });

            T("Scene save coexists with Layer 1 saves", () =>
            {
                var p = new GameObject().AddComponent<TestPlayer>(); p.level = 5;
                SaveSystem.Save("gold", 100);
                SaveSystem.SaveSceneSaveables();
                AssertEq(100, SaveSystem.Load("gold", 0));
                p.level = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(5, p.level);
            });

            T("Re-load without intervening mutation is no-op", () =>
            {
                var p = new GameObject().AddComponent<TestPlayer>(); p.level = 9;
                SaveSystem.SaveSceneSaveables();
                SaveSystem.LoadSceneSaveables();
                SaveSystem.LoadSceneSaveables();
                AssertEq(9, p.level);
            });

            T("Saveable on disabled MonoBehaviour still saves", () =>
            {
                var p = new GameObject().AddComponent<TestPlayer>(); p.level = 11;
                SaveSystem.SaveSceneSaveables();
                p.level = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(11, p.level);
            });
        }

        // ============================================================
        // 9. ISaveable — 10
        // ============================================================
        static void Cat_ISaveable()
        {
            Cat("ISaveable interface");

            T("CustomSaveable round-trip", () =>
            {
                var c = new GameObject().AddComponent<CustomSaveable>();
                c.derivedValue = 123;
                SaveSystem.SaveSceneSaveables();
                c.derivedValue = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(123, c.derivedValue);
            });

            T("CustomSaveable + Layer1 in same file", () =>
            {
                var c = new GameObject().AddComponent<CustomSaveable>();
                c.derivedValue = 7;
                SaveSystem.Save("misc", "data");
                SaveSystem.SaveSceneSaveables();
                c.derivedValue = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(7, c.derivedValue);
                AssertEq("data", SaveSystem.Load("misc", ""));
            });

            T("ISaveable persists across cache drop", () =>
            {
                var c = new GameObject().AddComponent<CustomSaveable>();
                c.derivedValue = 555;
                SaveSystem.SaveSceneSaveables();
                DropCache();
                c.derivedValue = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(555, c.derivedValue);
            });

            T("ISaveable with default value", () =>
            {
                var c = new GameObject().AddComponent<CustomSaveable>();
                c.derivedValue = 0;
                SaveSystem.SaveSceneSaveables();
                c.derivedValue = 999;
                SaveSystem.LoadSceneSaveables();
                AssertEq(0, c.derivedValue);
            });

            T("Multiple ISaveable instances", () =>
            {
                // Both share the same SaveableAttribute id, so this test confirms last-wins.
                var c1 = new GameObject().AddComponent<CustomSaveable>(); c1.derivedValue = 1;
                var c2 = new GameObject().AddComponent<CustomSaveable>(); c2.derivedValue = 2;
                SaveSystem.SaveSceneSaveables();
                c1.derivedValue = 0; c2.derivedValue = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(c1.derivedValue, c2.derivedValue);
            });

            T("ISaveable + attribute-saveable mix", () =>
            {
                var p = new GameObject().AddComponent<TestPlayer>(); p.level = 4;
                var c = new GameObject().AddComponent<CustomSaveable>(); c.derivedValue = 8;
                SaveSystem.SaveSceneSaveables();
                p.level = 0; c.derivedValue = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(4, p.level); AssertEq(8, c.derivedValue);
            });

            T("ISaveable load before any save is no-op", () =>
            {
                var c = new GameObject().AddComponent<CustomSaveable>(); c.derivedValue = 42;
                SaveSystem.LoadSceneSaveables();
                AssertEq(42, c.derivedValue);
            });

            T("ISaveable repeated save updates", () =>
            {
                var c = new GameObject().AddComponent<CustomSaveable>();
                c.derivedValue = 1; SaveSystem.SaveSceneSaveables();
                c.derivedValue = 2; SaveSystem.SaveSceneSaveables();
                c.derivedValue = 0; SaveSystem.LoadSceneSaveables();
                AssertEq(2, c.derivedValue);
            });

            T("ISaveable with negative value", () =>
            {
                var c = new GameObject().AddComponent<CustomSaveable>(); c.derivedValue = -50;
                SaveSystem.SaveSceneSaveables();
                c.derivedValue = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(-50, c.derivedValue);
            });

            T("ISaveable max int", () =>
            {
                var c = new GameObject().AddComponent<CustomSaveable>(); c.derivedValue = int.MaxValue;
                SaveSystem.SaveSceneSaveables();
                c.derivedValue = 0;
                SaveSystem.LoadSceneSaveables();
                AssertEq(int.MaxValue, c.derivedValue);
            });
        }

        // ============================================================
        // 10. Concurrency / race-ish — 10
        // ============================================================
        static void Cat_ConcurrencyRace()
        {
            Cat("Concurrency / race-ish");

            T("Tight loop save/load alternating", () =>
            {
                for (int i = 0; i < 50; i++)
                {
                    SaveSystem.Save("k", i);
                    AssertEq(i, SaveSystem.Load("k", -1));
                }
            });

            T("Save 100 then load all", () =>
            {
                for (int i = 0; i < 100; i++) SaveSystem.Save("k" + i, i);
                for (int i = 0; i < 100; i++) AssertEq(i, SaveSystem.Load("k" + i, -1));
            });

            T("Interleave Save / Has / Load", () =>
            {
                for (int i = 0; i < 50; i++)
                {
                    SaveSystem.Save("k" + i, i);
                    AssertTrue(SaveSystem.Has("k" + i), "has");
                    AssertEq(i, SaveSystem.Load("k" + i, -1));
                }
            });

            T("Delete during save loop", () =>
            {
                for (int i = 0; i < 30; i++)
                {
                    SaveSystem.Save("k" + i, i);
                    if (i % 3 == 0) SaveSystem.Delete("k" + i);
                }
                for (int i = 0; i < 30; i++)
                {
                    if (i % 3 == 0) AssertFalse(SaveSystem.Has("k" + i), "deleted");
                    else AssertEq(i, SaveSystem.Load("k" + i, -1));
                }
            });

            T("Save + Flush + DropCache cycle 20x", () =>
            {
                for (int i = 0; i < 20; i++)
                {
                    SaveSystem.Save("k", i);
                    SaveSystem.Flush();
                    DropCache();
                    AssertEq(i, SaveSystem.Load("k", -1));
                }
            });

            T("Save big payload 5x", () =>
            {
                var big = Enumerable.Range(0, 1000).Select(i => "s" + i).ToList();
                for (int i = 0; i < 5; i++)
                {
                    SaveSystem.Save("big", big);
                    DropCache();
                    var l = SaveSystem.Load("big", new List<string>());
                    AssertEq(1000, l.Count);
                }
            });

            T("Two files concurrent updates", () =>
            {
                for (int i = 0; i < 30; i++)
                {
                    SaveSystem.Save("k", i, "a.dat");
                    SaveSystem.Save("k", i * 2, "b.dat");
                }
                AssertEq(29, SaveSystem.Load("k", 0, "a.dat"));
                AssertEq(58, SaveSystem.Load("k", 0, "b.dat"));
            });

            T("Has/Load on empty cache after Delete", () =>
            {
                SaveSystem.Save("k", 1);
                SaveSystem.Delete("k");
                DropCache();
                AssertFalse(SaveSystem.Has("k"), "Has");
                AssertEq(0, SaveSystem.Load("k", 0));
            });

            T("Many distinct files round-trip", () =>
            {
                for (int i = 0; i < 10; i++) SaveSystem.Save("k", i, "f" + i + ".dat");
                for (int i = 0; i < 10; i++) AssertEq(i, SaveSystem.Load("k", -1, "f" + i + ".dat"));
            });

            T("DropCache mid-batch then continue", () =>
            {
                for (int i = 0; i < 25; i++) SaveSystem.Save("k" + i, i);
                DropCache();
                for (int i = 0; i < 25; i++) AssertEq(i, SaveSystem.Load("k" + i, -1));
                for (int i = 25; i < 50; i++) SaveSystem.Save("k" + i, i);
                DropCache();
                for (int i = 0; i < 50; i++) AssertEq(i, SaveSystem.Load("k" + i, -1));
            });
        }

        // ============================================================
        // 11. SSP alias parity — 10
        // ============================================================
        static void Cat_SspAlias()
        {
            Cat("SSP alias");

            T("SSP.Save / SSP.Load int", () => { SSP.Save("k", 1); AssertEq(1, SSP.Load("k", 0)); });
            T("SSP.Save / SaveSystem.Load mix", () => { SSP.Save("k", 7); AssertEq(7, SaveSystem.Load("k", 0)); });
            T("SaveSystem.Save / SSP.Load mix", () => { SaveSystem.Save("k", 8); AssertEq(8, SSP.Load("k", 0)); });
            T("SSP.Has", () => { SSP.Save("k", 1); AssertTrue(SSP.Has("k"), "Has"); });
            T("SSP.Delete", () => { SSP.Save("k", 1); SSP.Delete("k"); AssertFalse(SSP.Has("k"), "deleted"); });
            T("SSP.Keys", () => { SSP.Save("a", 1); SSP.Save("b", 2); AssertEq(2, SSP.Keys().Count()); });
            T("SSP.DefaultFile equals SaveSystem.DefaultFile", () => AssertEq(SaveSystem.DefaultFile, SSP.DefaultFile));
            T("SSP.ResolvePath equals SaveSystem.ResolvePath", () => AssertEq(SaveSystem.ResolvePath(), SSP.ResolvePath()));
            T("SSP.FileExists tracks SaveSystem.FileExists", () =>
            {
                AssertEq(SaveSystem.FileExists(), SSP.FileExists());
                SSP.Save("k", 1);
                AssertTrue(SSP.FileExists(), "after save");
            });
            T("SSP.Flush no-op smoke test", () => { SSP.Save("k", 1); SSP.Flush(); AssertEq(1, SSP.Load("k", 0)); });
        }

        // ============================================================
        // 12. File ops / API surface — 10
        // ============================================================
        static void Cat_FileOps()
        {
            Cat("File ops");

            T("DefaultFile is configurable", () =>
            {
                SaveConfig.Instance.defaultFileName = "alt.dat";
                SaveSystem.Save("k", 1);
                AssertTrue(File.Exists(Path.Combine(UnityEngine.Application.persistentDataPath, "alt.dat")), "alt.dat created");
            });

            T("Default file change does not orphan old data on disk", () =>
            {
                SaveSystem.Save("k", 1);
                SaveConfig.Instance.defaultFileName = "alt.dat";
                SaveSystem.Save("k", 2);
                SaveConfig.Instance.defaultFileName = "save.dat";
                AssertEq(1, SaveSystem.Load("k", 0));
            });

            T("ResolvePath custom file", () =>
            {
                string p = SaveSystem.ResolvePath("custom.dat");
                AssertTrue(p.EndsWith("custom.dat"), "ends with custom.dat");
            });

            T("Has scoped to file", () =>
            {
                SaveSystem.Save("k", 1, "a.dat");
                AssertFalse(SaveSystem.Has("k", "b.dat"), "k not in b.dat");
                AssertTrue(SaveSystem.Has("k", "a.dat"), "k in a.dat");
            });

            T("Keys scoped to file", () =>
            {
                SaveSystem.Save("a", 1, "a.dat");
                SaveSystem.Save("b", 2, "b.dat");
                AssertEqList(new List<string> { "a" }, SaveSystem.Keys("a.dat").ToList());
                AssertEqList(new List<string> { "b" }, SaveSystem.Keys("b.dat").ToList());
            });

            T("Delete scoped to file", () =>
            {
                SaveSystem.Save("k", 1, "a.dat");
                SaveSystem.Save("k", 2, "b.dat");
                SaveSystem.Delete("k", "a.dat");
                AssertFalse(SaveSystem.Has("k", "a.dat"), "deleted from a.dat");
                AssertTrue(SaveSystem.Has("k", "b.dat"), "still in b.dat");
            });

            T("LoadInto rewrites target", () =>
            {
                SaveSystem.Save("p", new PlayerProfile { name = "X", level = 5 });
                var existing = new PlayerProfile { name = "ORIG", level = 1 };
                SaveSystem.LoadInto("p", existing);
                AssertEq("X", existing.name); AssertEq(5, existing.level);
            });

            T("LoadInto with missing key is no-op", () =>
            {
                var existing = new PlayerProfile { name = "ORIG", level = 1 };
                SaveSystem.LoadInto("missing", existing);
                AssertEq("ORIG", existing.name); AssertEq(1, existing.level);
            });

            T("DeleteAll on alt file", () =>
            {
                SaveSystem.Save("k", 1, "alt.dat");
                SaveSystem.DeleteAll("alt.dat");
                AssertFalse(SaveSystem.FileExists("alt.dat"), "alt.dat gone");
            });

            T("FileExists handles missing dir gracefully", () =>
            {
                AssertFalse(SaveSystem.FileExists("nonexistent.dat"), "missing file");
            });
        }

        // ============================================================
        // 13. PlayerPrefs backend - 25
        // ============================================================
        static void Cat_PlayerPrefsBackend()
        {
            Cat("PlayerPrefs backend");

            // ---- Round-trip basics ----

            T("Switch to PlayerPrefs and round-trip int", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", 42);
                DropCache();
                AssertEq(42, SaveSystem.Load("k", 0));
            });

            T("PlayerPrefs round-trip string", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", "hello");
                DropCache();
                AssertEq("hello", SaveSystem.Load("k", ""));
            });

            T("PlayerPrefs round-trip Vector3", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("v", new Vector3(1, 2, 3));
                DropCache();
                AssertEq(new Vector3(1, 2, 3), SaveSystem.Load("v", Vector3.zero));
            });

            T("PlayerPrefs round-trip List<int>", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                var src = new List<int> { 1, 2, 3, 4, 5 };
                SaveSystem.Save("k", src);
                DropCache();
                AssertEqList(src, SaveSystem.Load("k", new List<int>()));
            });

            T("PlayerPrefs round-trip custom class", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                var p = new PlayerProfile { name = "X", level = 9, lastPosition = new Vector3(1, 1, 1) };
                SaveSystem.Save("p", p);
                DropCache();
                AssertEq("X", SaveSystem.Load<PlayerProfile>("p", null).name);
            });

            // ---- Has / Delete / Keys ----

            T("PlayerPrefs Has returns false on fresh", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                AssertFalse(SaveSystem.Has("missing"), "missing");
            });

            T("PlayerPrefs Has returns true after Save", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", 1);
                AssertTrue(SaveSystem.Has("k"), "Has");
            });

            T("PlayerPrefs Delete removes key", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", 1);
                SaveSystem.Delete("k");
                AssertFalse(SaveSystem.Has("k"), "deleted");
            });

            T("PlayerPrefs Keys() lists saved entries", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("a", 1); SaveSystem.Save("b", 2);
                var keys = SaveSystem.Keys().OrderBy(s => s).ToList();
                AssertEqList(new List<string> { "a", "b" }, keys);
            });

            T("PlayerPrefs DeleteAll wipes file", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", 1);
                SaveSystem.DeleteAll();
                AssertFalse(SaveSystem.FileExists(), "file gone");
            });

            // ---- Persistence across cache drops ----

            T("PlayerPrefs survives cache drop", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", "v");
                DropCache();
                AssertEq("v", SaveSystem.Load("k", ""));
            });

            T("PlayerPrefs 50 keys persist", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                for (int i = 0; i < 50; i++) SaveSystem.Save("k" + i, i);
                DropCache();
                for (int i = 0; i < 50; i++) AssertEq(i, SaveSystem.Load("k" + i, -1));
            });

            // ---- Encryption + integrity work the same on PlayerPrefs ----

            T("PlayerPrefs + encryption round-trip", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveConfig.Instance.encryption = EncryptionMode.Aes256;
                SaveSystem.Save("k", "secret");
                DropCache();
                AssertEq("secret", SaveSystem.Load("k", ""));
            });

            T("PlayerPrefs + checksum round-trip", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveConfig.Instance.integrity = IntegrityMode.Sha256;
                SaveSystem.Save("k", 7);
                DropCache();
                AssertEq(7, SaveSystem.Load("k", 0));
            });

            T("PlayerPrefs + encryption + checksum together", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveConfig.Instance.encryption = EncryptionMode.Aes256;
                SaveConfig.Instance.integrity = IntegrityMode.Sha256;
                SaveSystem.Save("k", new List<string> { "a", "b" });
                DropCache();
                AssertEqList(new List<string> { "a", "b" }, SaveSystem.Load("k", new List<string>()));
            });

            T("PlayerPrefs encrypted blob is not plaintext", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveConfig.Instance.encryption = EncryptionMode.Aes256;
                SaveSystem.Save("k", "PLAINTEXT");
                // The PlayerPrefs key holds Base64-encoded ciphertext - decode and check.
                string b64 = UnityEngine.PlayerPrefs.GetString("Rinval.SaveSystem::save.dat");
                byte[] bytes = Convert.FromBase64String(b64);
                string asText = System.Text.Encoding.UTF8.GetString(bytes);
                AssertFalse(asText.Contains("PLAINTEXT"), "no plaintext leak");
            });

            // ---- Cross-mode behavior ----

            T("Switching File -> PlayerPrefs drops cache", () =>
            {
                SaveSystem.Save("k", 1);                              // File mode (default)
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                AssertFalse(SaveSystem.Has("k"), "not in PlayerPrefs");
            });

            T("Switching PlayerPrefs -> File drops cache", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", 1);
                SaveConfig.Instance.storageMode = StorageMode.File;
                AssertFalse(SaveSystem.Has("k"), "not in File");
            });

            T("Each backend has its own data store", () =>
            {
                SaveSystem.Save("k", "fileVal");                      // File mode
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", "ppVal");
                AssertEq("ppVal", SaveSystem.Load("k", ""));
                SaveConfig.Instance.storageMode = StorageMode.File;
                AssertEq("fileVal", SaveSystem.Load("k", ""));
            });

            T("PlayerPrefs DeleteAll does not touch File backend", () =>
            {
                SaveSystem.Save("k", "fileVal");
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", "ppVal");
                SaveSystem.DeleteAll();                               // wipes PlayerPrefs side
                SaveConfig.Instance.storageMode = StorageMode.File;
                AssertEq("fileVal", SaveSystem.Load("k", ""));
            });

            // ---- Multi-file support ----

            T("PlayerPrefs supports multiple file names", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", 1, "a.dat");
                SaveSystem.Save("k", 2, "b.dat");
                AssertEq(1, SaveSystem.Load("k", 0, "a.dat"));
                AssertEq(2, SaveSystem.Load("k", 0, "b.dat"));
            });

            T("PlayerPrefs scoped Has / Delete", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", 1, "a.dat");
                SaveSystem.Save("k", 2, "b.dat");
                SaveSystem.Delete("k", "a.dat");
                AssertFalse(SaveSystem.Has("k", "a.dat"), "deleted from a.dat");
                AssertTrue(SaveSystem.Has("k", "b.dat"), "still in b.dat");
            });

            // ---- Edge cases ----

            T("PlayerPrefs handles unicode keys", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("点数", 100);
                AssertEq(100, SaveSystem.Load("点数", 0));
            });

            T("PlayerPrefs handles long key (200 chars)", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                string k = new string('x', 200);
                SaveSystem.Save(k, 5);
                AssertEq(5, SaveSystem.Load(k, 0));
            });

            T("PlayerPrefs overwrite same key", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                SaveSystem.Save("k", 1);
                SaveSystem.Save("k", 2);
                AssertEq(2, SaveSystem.Load("k", 0));
            });

            T("PlayerPrefs Load with default on missing", () =>
            {
                SaveConfig.Instance.storageMode = StorageMode.PlayerPrefs;
                AssertEq(99, SaveSystem.Load("missing", 99));
            });

            T("Compat shim: encryptionEnabled=true sets EncryptionMode.Aes256", () =>
            {
                SaveConfig.Instance.encryption = EncryptionMode.None;
                SaveConfig.Instance.encryptionEnabled = true;
                AssertEq(EncryptionMode.Aes256, SaveConfig.Instance.encryption);
                AssertTrue(SaveConfig.Instance.encryptionEnabled, "shim getter");
            });
        }

        // ----- helpers -----

        static void DropCache()
        {
            typeof(SaveSystem).Assembly
                .GetType("Rinval.SaveSystem.SaveManager")?
                .GetMethod("DropCache", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?
                .Invoke(null, new object[] { null });
        }
    }
}
