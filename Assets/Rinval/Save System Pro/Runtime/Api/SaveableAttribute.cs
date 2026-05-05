using System;

namespace Rinval.SaveSystem
{
    /// <summary>
    /// Marks a class as a save target. Combine with [Save] on the fields you want persisted.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
    public sealed class SaveableAttribute : Attribute
    {
        public string Id { get; }
        public SaveableAttribute(string id = null) { Id = id; }
    }

    /// <summary>
    /// Marks a field or property as savable inside a [Saveable] class.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
    public sealed class SaveAttribute : Attribute
    {
        public string Key { get; }
        public SaveAttribute(string key = null) { Key = key; }
    }
}
