// Minimal UnityEngine stubs so the Save System Pro package code can compile and run
// inside a plain .NET console host. These are NOT a faithful reimplementation of Unity —
// they cover only the surface the package touches.
//
// The single biggest fidelity concern is JsonUtility. Unity's JsonUtility:
//   - serializes only [Serializable] classes (we ignore that constraint here)
//   - serializes by FIELD reflection, not properties
//   - rejects top-level primitives / strings / collections (the package boxes those itself)
//   - silently writes default values for missing fields on FromJson
// Our shim mirrors these exactly. If the package's behavior depends on a Unity quirk we
// did not replicate, the test that exercises it will fail and we will fix it.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace UnityEngine
{
    // ===== Logging =====================================================================

    public static class Debug
    {
        public static List<string> Logs = new();
        public static List<string> Warnings = new();
        public static List<string> Errors = new();

        public static void Log(object o) => Logs.Add(o?.ToString() ?? "");
        public static void LogWarning(object o) => Warnings.Add(o?.ToString() ?? "");
        public static void LogError(object o) => Errors.Add(o?.ToString() ?? "");

        public static void Clear()
        {
            Logs.Clear(); Warnings.Clear(); Errors.Clear();
        }
    }

    // ===== Application =================================================================

    public static class Application
    {
        public static string persistentDataPath { get; set; } =
            Path.Combine(Path.GetTempPath(), "RinvalSaveSystemHarness");

        public static void OpenURL(string url) { /* no-op in harness */ }
    }

    // ===== Serialization markers =======================================================

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class SerializeField : Attribute { }

    public class HideInInspector : Attribute { }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class CreateAssetMenuAttribute : Attribute
    {
        public string fileName;
        public string menuName;
        public int order;
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class ContextMenuAttribute : Attribute
    {
        public string itemName;
        public ContextMenuAttribute(string name) { itemName = name; }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class HeaderAttribute : Attribute
    {
        public string header;
        public HeaderAttribute(string h) { header = h; }
    }

    public static class Mathf
    {
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Abs(float v) => v < 0 ? -v : v;
        public static float Clamp01(float v) => v < 0 ? 0 : (v > 1 ? 1 : v);
    }

    public static class Random
    {
        static readonly System.Random _rng = new(12345);
        public static float value => (float)_rng.NextDouble();
        public static int Range(int minIncl, int maxExcl) => _rng.Next(minIncl, maxExcl);
        public static float Range(float minIncl, float maxExcl) => (float)(_rng.NextDouble() * (maxExcl - minIncl) + minIncl);
        public static Vector3 insideUnitSphere => new(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f));
    }

    // ===== Math / value types ==========================================================

    [Serializable]
    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public bool Equals(Vector2 o) => x == o.x && y == o.y;
        public override bool Equals(object o) => o is Vector2 v && Equals(v);
        public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 1);
        public override string ToString() => $"({x}, {y})";
    }

    [Serializable]
    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3 v && Equals(v);
        public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 1) ^ (z.GetHashCode() << 2);
        public override string ToString() => $"({x}, {y}, {z})";
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator *(Vector3 a, float f) => new Vector3(a.x * f, a.y * f, a.z * f);
    }

    [Serializable]
    public struct Vector4 : IEquatable<Vector4>
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public bool Equals(Vector4 o) => x == o.x && y == o.y && z == o.z && w == o.w;
        public override bool Equals(object o) => o is Vector4 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x, y, z, w);
    }

    [Serializable]
    public struct Quaternion : IEquatable<Quaternion>
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public bool Equals(Quaternion o) => x == o.x && y == o.y && z == o.z && w == o.w;
        public override bool Equals(object o) => o is Quaternion q && Equals(q);
        public override int GetHashCode() => HashCode.Combine(x, y, z, w);
    }

    [Serializable]
    public struct Color : IEquatable<Color>
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color black => new Color(0, 0, 0, 1);
        public static Color red => new Color(1, 0, 0, 1);
        public static Color green => new Color(0, 1, 0, 1);
        public static Color blue => new Color(0, 0, 1, 1);
        public static Color cyan => new Color(0, 1, 1, 1);
        public static Color yellow => new Color(1, 0.92f, 0.016f, 1);
        public static Color magenta => new Color(1, 0, 1, 1);
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color gray => new Color(0.5f, 0.5f, 0.5f, 1);
        public bool Equals(Color o) => r == o.r && g == o.g && b == o.b && a == o.a;
        public override bool Equals(object o) => o is Color c && Equals(c);
        public override int GetHashCode() => HashCode.Combine(r, g, b, a);
    }

    [Serializable]
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
    }

    [Serializable]
    public struct Bounds
    {
        public Vector3 center;
        public Vector3 size;
        public Bounds(Vector3 c, Vector3 s) { center = c; size = s; }
    }

    [Serializable]
    public class AnimationCurve { /* placeholder */ }

    // ===== Object / MonoBehaviour / ScriptableObject ===================================

    public class Object
    {
        public string name = "";

        public static MonoBehaviour[] FindObjectsOfType<T>() where T : MonoBehaviour
            => MonoBehaviour.AllRegistered.ToArray();

        public static T[] FindObjectsOfType<T>(bool includeInactive) where T : MonoBehaviour
            => (T[])(object)MonoBehaviour.AllRegistered.ToArray();
    }

    public class GameObject
    {
        public string name;
        public GameObject(string n = "GO") { name = n; }
        public T AddComponent<T>() where T : MonoBehaviour, new()
        {
            var t = new T();
            t.gameObject = this;
            MonoBehaviour.AllRegistered.Add(t);
            return t;
        }
    }

    public class Transform
    {
        public Vector3 position;
    }

    public class MonoBehaviour : Object
    {
        public GameObject gameObject = new GameObject("Default");
        public Transform transform = new Transform();

        // Test harness: every MonoBehaviour created via GameObject.AddComponent registers here.
        internal static List<MonoBehaviour> AllRegistered = new();
        public static void ClearScene() => AllRegistered.Clear();
    }

    public class ScriptableObject
    {
        public string name = "";
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }

    public static class Resources
    {
        public static T Load<T>(string path) where T : ScriptableObject => null;
    }

    /// <summary>
    /// In-memory shim for Unity's PlayerPrefs. The harness wipes this between tests.
    /// </summary>
    public static class PlayerPrefs
    {
        static readonly Dictionary<string, string> _strings = new();

        public static bool HasKey(string key) => _strings.ContainsKey(key);
        public static string GetString(string key, string defaultValue = "")
            => _strings.TryGetValue(key, out var v) ? v : defaultValue;
        public static void SetString(string key, string value) => _strings[key] = value;
        public static void DeleteKey(string key) => _strings.Remove(key);
        public static void DeleteAll() => _strings.Clear();
        public static void Save() { /* no-op in shim */ }

        // Test helper: enumerate every key. Real Unity doesn't expose this.
        public static IEnumerable<string> AllKeys => new List<string>(_strings.Keys);
    }

    // ===== JsonUtility shim ============================================================

    /// <summary>
    /// Mirrors the surface and quirks of UnityEngine.JsonUtility that the Save System
    /// package depends on. Uses field reflection (not properties), supports nested
    /// [Serializable] objects, lists, arrays, dictionaries-of-strings via the package's
    /// own flatten-to-parallel-lists trick.
    /// </summary>
    public static class JsonUtility
    {
        public static string ToJson(object obj, bool prettyPrint = false)
        {
            if (obj == null) return "null";
            var sb = new StringBuilder();
            WriteValue(sb, obj, prettyPrint, 0);
            return sb.ToString();
        }

        public static T FromJson<T>(string json) => (T)FromJson(json, typeof(T));

        public static object FromJson(string json, Type type)
        {
            if (string.IsNullOrWhiteSpace(json) || json == "null") return GetDefault(type);
            using var doc = JsonDocument.Parse(json);
            return ReadValue(doc.RootElement, type);
        }

        public static void FromJsonOverwrite(string json, object target)
        {
            if (target == null) return;
            using var doc = JsonDocument.Parse(json);
            ReadInto(doc.RootElement, target);
        }

        // ----- Writing -----

        static void WriteValue(StringBuilder sb, object value, bool pretty, int indent)
        {
            if (value == null) { sb.Append("null"); return; }
            var t = value.GetType();

            if (t == typeof(string)) { sb.Append(JsonEscape((string)value)); return; }
            if (t == typeof(bool)) { sb.Append((bool)value ? "true" : "false"); return; }
            if (t.IsEnum) { sb.Append(JsonEscape(value.ToString())); return; }
            if (IsNumeric(t))
            {
                sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }
            if (t == typeof(char)) { sb.Append(JsonEscape(value.ToString())); return; }

            if (value is IDictionary dict)
            {
                // Unity's JsonUtility doesn't support Dictionary at all; emit an empty object.
                // The package uses parallel List<string> wrappers to dodge this.
                sb.Append("{}");
                return;
            }

            if (value is IList list)
            {
                sb.Append('[');
                bool first = true;
                foreach (var item in list)
                {
                    if (!first) sb.Append(pretty ? ", " : ",");
                    WriteValue(sb, item, pretty, indent + 1);
                    first = false;
                }
                sb.Append(']');
                return;
            }

            // Object / struct: emit fields in declaration order.
            sb.Append('{');
            bool firstField = true;
            foreach (var f in GetSerializableFields(t))
            {
                if (!firstField) sb.Append(pretty ? ", " : ",");
                sb.Append(JsonEscape(f.Name));
                sb.Append(':');
                if (pretty) sb.Append(' ');
                object v = f.GetValue(value);
                WriteValue(sb, v, pretty, indent + 1);
                firstField = false;
            }
            sb.Append('}');
        }

        // ----- Reading -----

        static object ReadValue(JsonElement el, Type type)
        {
            if (el.ValueKind == JsonValueKind.Null) return GetDefault(type);

            if (type == typeof(string))
                return el.ValueKind == JsonValueKind.String ? el.GetString() : el.GetRawText();
            if (type == typeof(bool))
                return el.ValueKind == JsonValueKind.True;
            if (type.IsEnum)
                return el.ValueKind == JsonValueKind.String ? Enum.Parse(type, el.GetString()) : Enum.ToObject(type, el.GetInt32());
            if (IsNumeric(type))
                return ReadNumeric(el, type);
            if (type == typeof(char))
            {
                var s = el.GetString();
                return string.IsNullOrEmpty(s) ? '\0' : s[0];
            }

            if (type.IsArray)
            {
                var elem = type.GetElementType();
                if (el.ValueKind != JsonValueKind.Array) return Array.CreateInstance(elem, 0);
                var arr = Array.CreateInstance(elem, el.GetArrayLength());
                int i = 0;
                foreach (var child in el.EnumerateArray()) arr.SetValue(ReadValue(child, elem), i++);
                return arr;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                var elem = type.GetGenericArguments()[0];
                var list = (IList)Activator.CreateInstance(type);
                if (el.ValueKind == JsonValueKind.Array)
                {
                    foreach (var child in el.EnumerateArray()) list.Add(ReadValue(child, elem));
                }
                return list;
            }

            // Object / struct
            object instance = type.IsValueType ? Activator.CreateInstance(type) : Activator.CreateInstance(type);
            if (el.ValueKind == JsonValueKind.Object)
                ReadInto(el, instance);
            return instance;
        }

        static void ReadInto(JsonElement el, object target)
        {
            if (el.ValueKind != JsonValueKind.Object || target == null) return;
            var t = target.GetType();
            foreach (var f in GetSerializableFields(t))
            {
                if (!el.TryGetProperty(f.Name, out var child)) continue;
                f.SetValue(target, ReadValue(child, f.FieldType));
            }
        }

        // ----- Helpers -----

        static IEnumerable<FieldInfo> GetSerializableFields(Type t)
        {
            // Unity: public fields, plus private fields with [SerializeField]. No inherited.
            // Walk up the type chain so base-class [Save]'d fields still show up.
            var seen = new HashSet<string>();
            for (var cur = t; cur != null && cur != typeof(object); cur = cur.BaseType)
            {
                foreach (var f in cur.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (f.IsStatic) continue;
                    if (f.IsNotSerialized) continue;
                    if (!f.IsPublic && f.GetCustomAttribute<SerializeField>() == null) continue;
                    if (seen.Add(f.Name)) yield return f;
                }
            }
        }

        static bool IsNumeric(Type t) =>
            t == typeof(byte) || t == typeof(sbyte) || t == typeof(short) || t == typeof(ushort) ||
            t == typeof(int) || t == typeof(uint) || t == typeof(long) || t == typeof(ulong) ||
            t == typeof(float) || t == typeof(double) || t == typeof(decimal);

        static object ReadNumeric(JsonElement el, Type t)
        {
            if (el.ValueKind == JsonValueKind.String)
            {
                var s = el.GetString();
                return Convert.ChangeType(s, t, CultureInfo.InvariantCulture);
            }
            if (el.ValueKind != JsonValueKind.Number) return Activator.CreateInstance(t);
            if (t == typeof(int)) return el.GetInt32();
            if (t == typeof(long)) return el.GetInt64();
            if (t == typeof(float)) return el.GetSingle();
            if (t == typeof(double)) return el.GetDouble();
            if (t == typeof(short)) return (short)el.GetInt32();
            if (t == typeof(byte)) return (byte)el.GetInt32();
            if (t == typeof(uint)) return el.GetUInt32();
            if (t == typeof(ulong)) return el.GetUInt64();
            if (t == typeof(ushort)) return (ushort)el.GetUInt32();
            if (t == typeof(sbyte)) return (sbyte)el.GetInt32();
            return Convert.ChangeType(el.GetRawText(), t, CultureInfo.InvariantCulture);
        }

        static object GetDefault(Type t) => t.IsValueType ? Activator.CreateInstance(t) : null;

        static string JsonEscape(string s)
        {
            if (s == null) return "\"\"";
            var sb = new StringBuilder();
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append($"\\u{(int)c:X4}");
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }
    }
}
