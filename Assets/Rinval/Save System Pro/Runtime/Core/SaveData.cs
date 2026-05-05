using System;
using System.Collections.Generic;

namespace Rinval.SaveSystem
{
    [Serializable]
    public class SaveData
    {
        public int version;
        public long timestamp;
        public Dictionary<string, string> entries = new Dictionary<string, string>();

        public bool Has(string key) => entries != null && entries.ContainsKey(key);

        public void Set(string key, string serializedValue) => entries[key] = serializedValue;

        public bool TryGet(string key, out string serializedValue)
        {
            if (entries != null && entries.TryGetValue(key, out serializedValue)) return true;
            serializedValue = null;
            return false;
        }

        public void Remove(string key)
        {
            if (entries != null) entries.Remove(key);
        }

        public IEnumerable<string> Keys => (entries ?? (entries = new Dictionary<string, string>())).Keys;
    }
}
