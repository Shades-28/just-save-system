using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace Rinval.SaveSystem
{
    public static partial class SaveSystem
    {
        const BindingFlags MemberFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>
        /// Scans the active scene for every [Saveable] MonoBehaviour and writes
        /// its [Save]-marked fields to the default save file.
        /// </summary>
        public static void SaveSceneSaveables(string fileName = null)
        {
            string file = fileName ?? DefaultFile;
            foreach (var (id, target) in EnumerateSceneSaveables())
            {
                string key = "__saveable:" + id;
                if (target is ISaveable custom)
                {
                    Save(key, custom.CaptureState(), file);
                }
                else
                {
                    var snapshot = SaveableSnapshot.Capture(target);
                    Save(key, snapshot, file);
                }
            }
        }

        public static void LoadSceneSaveables(string fileName = null)
        {
            string file = fileName ?? DefaultFile;
            foreach (var (id, target) in EnumerateSceneSaveables())
            {
                string key = "__saveable:" + id;
                if (!Has(key, file)) continue;

                var snapshot = Load<SaveableSnapshot>(key, null, file);
                if (snapshot == null) continue;

                if (target is ISaveable custom)
                    custom.RestoreState(snapshot);
                else
                    snapshot.RestoreInto(target);
            }
        }

        static IEnumerable<(string id, MonoBehaviour target)> EnumerateSceneSaveables()
        {
            var behaviours = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>();
            foreach (var mb in behaviours)
            {
                if (mb == null) continue;
                var t = mb.GetType();
                var attr = (SaveableAttribute)Attribute.GetCustomAttribute(t, typeof(SaveableAttribute), inherit: true);
                if (attr == null && !(mb is ISaveable)) continue;

                string id = !string.IsNullOrEmpty(attr?.Id) ? attr.Id : $"{t.FullName}:{mb.gameObject.name}";
                yield return (id, mb);
            }
        }
    }

    [Serializable]
    public class SaveableSnapshot
    {
        [Serializable]
        public class Entry
        {
            public string name;
            public string typeName;
            public string json;
        }

        public List<Entry> entries = new List<Entry>();

        public static SaveableSnapshot Capture(object target)
        {
            var snap = new SaveableSnapshot();
            var t = target.GetType();

            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                var attr = (SaveAttribute)Attribute.GetCustomAttribute(f, typeof(SaveAttribute), inherit: true);
                if (attr == null) continue;
                snap.entries.Add(new Entry
                {
                    name = attr.Key ?? f.Name,
                    typeName = f.FieldType.AssemblyQualifiedName,
                    json = Encode(f.GetValue(target), f.FieldType)
                });
            }

            foreach (var p in t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (!p.CanRead || !p.CanWrite) continue;
                var attr = (SaveAttribute)Attribute.GetCustomAttribute(p, typeof(SaveAttribute), inherit: true);
                if (attr == null) continue;
                snap.entries.Add(new Entry
                {
                    name = attr.Key ?? p.Name,
                    typeName = p.PropertyType.AssemblyQualifiedName,
                    json = Encode(p.GetValue(target), p.PropertyType)
                });
            }

            return snap;
        }

        public void RestoreInto(object target)
        {
            var t = target.GetType();
            foreach (var entry in entries)
            {
                // Match by member name to handle [Save("alias")] declared on either side.
                bool matched = false;

                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var attr = (SaveAttribute)Attribute.GetCustomAttribute(f, typeof(SaveAttribute), inherit: true);
                    if (attr == null) continue;
                    string key = attr.Key ?? f.Name;
                    if (key != entry.name) continue;
                    f.SetValue(target, Decode(entry.json, f.FieldType));
                    matched = true; break;
                }
                if (matched) continue;

                foreach (var p in t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (!p.CanRead || !p.CanWrite) continue;
                    var attr = (SaveAttribute)Attribute.GetCustomAttribute(p, typeof(SaveAttribute), inherit: true);
                    if (attr == null) continue;
                    string key = attr.Key ?? p.Name;
                    if (key != entry.name) continue;
                    p.SetValue(target, Decode(entry.json, p.PropertyType));
                    break;
                }
            }
        }

        static string Encode(object value, Type type)
        {
            if (value == null) return "";
            if (type.IsPrimitive || type == typeof(string) || type.IsEnum)
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            return JsonUtility.ToJson(value);
        }

        static object Decode(string raw, Type type)
        {
            if (raw == null) return GetDefault(type);
            if (type == typeof(string)) return raw;
            if (type.IsEnum) return string.IsNullOrEmpty(raw) ? GetDefault(type) : Enum.Parse(type, raw);
            if (type.IsPrimitive)
            {
                if (string.IsNullOrEmpty(raw)) return GetDefault(type);
                return Convert.ChangeType(raw, type, CultureInfo.InvariantCulture);
            }
            if (string.IsNullOrEmpty(raw)) return GetDefault(type);
            return JsonUtility.FromJson(raw, type);
        }

        static object GetDefault(Type type) => type.IsValueType ? Activator.CreateInstance(type) : null;
    }
}
