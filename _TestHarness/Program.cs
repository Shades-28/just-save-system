using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Rinval.SaveSystem;
using UnityEngine;

namespace Rinval.SaveSystem.Harness
{
    public static class Program
    {
        static int _pass, _fail;
        static readonly List<(string name, string err)> _failures = new();
        static string _category = "";

        public static int Main(string[] args)
        {
            // Fresh test root every run.
            string root = Path.Combine(Path.GetTempPath(), "RinvalSaveSystemHarness");
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
            Directory.CreateDirectory(root);
            UnityEngine.Application.persistentDataPath = root;

            Console.WriteLine($"=== Save System Pro — 200-scenario harness ===");
            Console.WriteLine($"Test root: {root}");
            Console.WriteLine();

            Tests.Run();

            Console.WriteLine();
            Console.WriteLine($"=== RESULTS: {_pass}/{_pass + _fail} passed, {_fail} failed ===");
            if (_fail > 0)
            {
                Console.WriteLine();
                Console.WriteLine("Failures:");
                foreach (var (n, e) in _failures) Console.WriteLine($"  ✗ {n}\n      {e}");
            }
            return _fail == 0 ? 0 : 1;
        }

        // ===== Test API =====================================================================

        public static void Cat(string name)
        {
            _category = name;
            Console.WriteLine($"--- {name} ---");
        }

        public static void T(string name, Action body)
        {
            string fullName = $"{_category} :: {name}";
            try
            {
                ResetWorld();
                body();
                _pass++;
                // Console.WriteLine($"  ✓ {name}");
            }
            catch (Exception e)
            {
                _fail++;
                _failures.Add((fullName, e.Message + "\n      at " + e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()));
                Console.WriteLine($"  ✗ {name}  →  {e.GetType().Name}: {e.Message}");
            }
        }

        public static void AssertEq<T>(T expected, T actual, string what = "value")
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception($"expected {what}={expected}, got={actual}");
        }
        public static void AssertTrue(bool cond, string what)
        {
            if (!cond) throw new Exception($"expected {what} to be true");
        }
        public static void AssertFalse(bool cond, string what)
        {
            if (cond) throw new Exception($"expected {what} to be false");
        }
        public static void AssertEqList<T>(IList<T> expected, IList<T> actual)
        {
            if (expected == null && actual == null) return;
            if (expected == null || actual == null) throw new Exception($"one list is null: e={expected}, a={actual}");
            if (expected.Count != actual.Count) throw new Exception($"length mismatch: expected {expected.Count}, got {actual.Count}");
            for (int i = 0; i < expected.Count; i++)
                if (!EqualityComparer<T>.Default.Equals(expected[i], actual[i]))
                    throw new Exception($"item[{i}] mismatch: expected {expected[i]}, got {actual[i]}");
        }

        /// <summary>
        /// Wipes the persistent data folder + cache + config so each test starts clean.
        /// </summary>
        public static void ResetWorld()
        {
            // Reset config to defaults
            var cfg = SaveConfig.Instance;
            cfg.storageMode = StorageMode.File;
            cfg.defaultFileName = "save.dat";
            cfg.encryption = EncryptionMode.None;
            cfg.encryptionKey = "RinvalSaveSystemDevKey32CharsLong!";
            cfg.integrity = IntegrityMode.Sha256;
            cfg.prettyPrintJson = true;
            cfg.currentSaveVersion = 1;

            // Drop in-memory cache
            typeof(SaveSystem).Assembly
                .GetType("Rinval.SaveSystem.SaveManager")?
                .GetMethod("DropCache", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?
                .Invoke(null, new object[] { null });

            // Wipe disk
            string root = UnityEngine.Application.persistentDataPath;
            if (Directory.Exists(root))
            {
                foreach (var f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                {
                    try { File.Delete(f); } catch { /* ignore locked */ }
                }
            }
            else Directory.CreateDirectory(root);

            // Wipe PlayerPrefs shim
            UnityEngine.PlayerPrefs.DeleteAll();

            // Clear scene + log buffers
            MonoBehaviour.ClearScene();
            Debug.Clear();
        }
    }
}
