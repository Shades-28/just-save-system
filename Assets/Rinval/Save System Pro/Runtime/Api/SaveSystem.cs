using System.Collections.Generic;

namespace Rinval.SaveSystem
{
    /// <summary>
    /// Layer 1 - direct save/load API. One line saves anything.
    /// <code>
    /// SaveSystem.Save("gold", 500);
    /// int gold = SaveSystem.Load("gold", 0);
    /// if (SaveSystem.Has("tutorial_done")) { ... }
    /// </code>
    /// Also reachable as <see cref="SSP"/>.
    /// </summary>
    public static partial class SaveSystem
    {
        public static string DefaultFile => SaveConfig.Instance.defaultFileName;

        public static void Save<T>(string key, T value) => Save(key, value, DefaultFile);

        public static void Save<T>(string key, T value, string fileName)
        {
            var data = SaveManager.Load(fileName);
            data.Set(key, JsonSerializer.Serialize(value, SaveConfig.Instance.prettyPrintJson));
            SaveManager.Save(fileName, data);
        }

        public static T Load<T>(string key, T defaultValue = default) => Load(key, defaultValue, DefaultFile);

        public static T Load<T>(string key, T defaultValue, string fileName)
        {
            var data = SaveManager.Load(fileName);
            return data.TryGet(key, out var json)
                ? JsonSerializer.Deserialize(json, defaultValue)
                : defaultValue;
        }

        public static void LoadInto<T>(string key, T target) where T : class => LoadInto(key, target, DefaultFile);

        public static void LoadInto<T>(string key, T target, string fileName) where T : class
        {
            var data = SaveManager.Load(fileName);
            if (!data.TryGet(key, out var json)) return;
            UnityEngine.JsonUtility.FromJsonOverwrite(json, target);
        }

        public static bool Has(string key) => Has(key, DefaultFile);

        public static bool Has(string key, string fileName) => SaveManager.Load(fileName).Has(key);

        public static void Delete(string key) => Delete(key, DefaultFile);

        public static void Delete(string key, string fileName)
        {
            var data = SaveManager.Load(fileName);
            data.Remove(key);
            SaveManager.Save(fileName, data);
        }

        public static IEnumerable<string> Keys() => Keys(DefaultFile);

        public static IEnumerable<string> Keys(string fileName) => SaveManager.Load(fileName).Keys;

        public static void DeleteAll() => DeleteAll(DefaultFile);

        public static void DeleteAll(string fileName) => SaveManager.Delete(fileName);

        public static bool FileExists(string fileName = null)
        {
            return SaveManager.Backend.Exists(fileName ?? DefaultFile);
        }

        public static string ResolvePath(string fileName = null)
        {
            return SaveManager.Backend.ResolvePath(fileName ?? DefaultFile);
        }

        /// <summary>
        /// Forces a flush of the in-memory cache to disk. Useful after batched writes.
        /// </summary>
        public static void Flush(string fileName = null) => SaveManager.Flush(fileName ?? DefaultFile);
    }
}
