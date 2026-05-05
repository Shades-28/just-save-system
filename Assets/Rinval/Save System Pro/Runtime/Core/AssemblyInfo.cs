using System.Runtime.CompilerServices;

// The Editor assembly needs internal access to SaveManager so the Save Inspector
// can drop cache, commit edits, and inspect raw entries. Keep this off the public API.
[assembly: InternalsVisibleTo("Rinval.SaveSystem.Editor")]
