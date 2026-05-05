using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rinval.SaveSystem
{
    /// <summary>
    /// Wraps Unity's JsonUtility with support for primitives, strings, and Unity math types
    /// that JsonUtility refuses to serialize at top level. Collections are wrapped in a
    /// list-holder so JsonUtility accepts them.
    /// </summary>
    public static class JsonSerializer
    {
        [Serializable] class Box<T> { public T value; }
        [Serializable] class ListBox<T> { public List<T> value; }

        public static string Serialize<T>(T value, bool prettyPrint)
        {
            if (value == null) return "null";

            Type t = typeof(T);

            // Primitives + string: JsonUtility hates these at top level. Box them.
            if (t.IsPrimitive || t == typeof(string) || t.IsEnum)
                return JsonUtility.ToJson(new Box<T> { value = value }, prettyPrint);

            // Lists / arrays: also need boxing.
            if (typeof(System.Collections.IEnumerable).IsAssignableFrom(t) && t != typeof(string))
                return SerializeEnumerable(value, prettyPrint);

            // Unity types and user classes with [Serializable] just work.
            return JsonUtility.ToJson(value, prettyPrint);
        }

        public static T Deserialize<T>(string json, T defaultValue)
        {
            if (string.IsNullOrEmpty(json) || json == "null") return defaultValue;

            try
            {
                Type t = typeof(T);
                if (t.IsPrimitive || t == typeof(string) || t.IsEnum)
                {
                    var box = JsonUtility.FromJson<Box<T>>(json);
                    return box != null ? box.value : defaultValue;
                }

                if (typeof(System.Collections.IEnumerable).IsAssignableFrom(t) && t != typeof(string))
                    return DeserializeEnumerable<T>(json, defaultValue);

                T result = JsonUtility.FromJson<T>(json);
                return result != null ? result : defaultValue;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Rinval.SaveSystem] Deserialize failed for type {typeof(T).Name}: {e.Message}");
                return defaultValue;
            }
        }

        static string SerializeEnumerable<T>(T value, bool prettyPrint)
        {
            Type t = typeof(T);

            if (t.IsArray)
            {
                Type elem = t.GetElementType();
                Type listType = typeof(List<>).MakeGenericType(elem);
                var list = (System.Collections.IList)Activator.CreateInstance(listType);
                foreach (var item in (System.Collections.IEnumerable)value) list.Add(item);
                Type boxType = typeof(ListBox<>).MakeGenericType(elem);
                object box = Activator.CreateInstance(boxType);
                boxType.GetField("value").SetValue(box, list);
                return JsonUtility.ToJson(box, prettyPrint);
            }

            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
            {
                Type elem = t.GetGenericArguments()[0];
                Type boxType = typeof(ListBox<>).MakeGenericType(elem);
                object box = Activator.CreateInstance(boxType);
                boxType.GetField("value").SetValue(box, value);
                return JsonUtility.ToJson(box, prettyPrint);
            }

            // Fallback: let JsonUtility try.
            return JsonUtility.ToJson(value, prettyPrint);
        }

        static T DeserializeEnumerable<T>(string json, T defaultValue)
        {
            Type t = typeof(T);

            if (t.IsArray)
            {
                Type elem = t.GetElementType();
                Type boxType = typeof(ListBox<>).MakeGenericType(elem);
                object box = JsonUtility.FromJson(json, boxType);
                if (box == null) return defaultValue;
                var list = (System.Collections.IList)boxType.GetField("value").GetValue(box);
                if (list == null) return defaultValue;
                Array arr = Array.CreateInstance(elem, list.Count);
                for (int i = 0; i < list.Count; i++) arr.SetValue(list[i], i);
                return (T)(object)arr;
            }

            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
            {
                Type elem = t.GetGenericArguments()[0];
                Type boxType = typeof(ListBox<>).MakeGenericType(elem);
                object box = JsonUtility.FromJson(json, boxType);
                if (box == null) return defaultValue;
                object list = boxType.GetField("value").GetValue(box);
                return list != null ? (T)list : defaultValue;
            }

            return JsonUtility.FromJson<T>(json);
        }
    }
}
