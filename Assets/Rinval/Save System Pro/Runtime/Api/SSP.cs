using System.Collections.Generic;

namespace Rinval.SaveSystem
{
    /// <summary>
    /// Short alias for <see cref="SaveSystem"/>. Identical behavior.
    /// <code>SSP.Save("gold", 500);</code>
    /// </summary>
    public static class SSP
    {
        public static string DefaultFile => SaveSystem.DefaultFile;

        public static void Save<T>(string key, T value) => SaveSystem.Save(key, value);
        public static void Save<T>(string key, T value, string fileName) => SaveSystem.Save(key, value, fileName);

        public static T Load<T>(string key, T defaultValue = default) => SaveSystem.Load(key, defaultValue);
        public static T Load<T>(string key, T defaultValue, string fileName) => SaveSystem.Load(key, defaultValue, fileName);

        public static void LoadInto<T>(string key, T target) where T : class => SaveSystem.LoadInto(key, target);
        public static void LoadInto<T>(string key, T target, string fileName) where T : class => SaveSystem.LoadInto(key, target, fileName);

        public static bool Has(string key) => SaveSystem.Has(key);
        public static bool Has(string key, string fileName) => SaveSystem.Has(key, fileName);

        public static void Delete(string key) => SaveSystem.Delete(key);
        public static void Delete(string key, string fileName) => SaveSystem.Delete(key, fileName);

        public static IEnumerable<string> Keys() => SaveSystem.Keys();
        public static IEnumerable<string> Keys(string fileName) => SaveSystem.Keys(fileName);

        public static void DeleteAll() => SaveSystem.DeleteAll();
        public static void DeleteAll(string fileName) => SaveSystem.DeleteAll(fileName);

        public static bool FileExists(string fileName = null) => SaveSystem.FileExists(fileName);
        public static string ResolvePath(string fileName = null) => SaveSystem.ResolvePath(fileName);
        public static void Flush(string fileName = null) => SaveSystem.Flush(fileName);
    }
}
