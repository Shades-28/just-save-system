namespace Rinval.SaveSystem
{
    /// <summary>
    /// Implement on a class that needs custom save/load logic beyond what
    /// the [Saveable] / [Save] attributes capture.
    ///
    /// Return a <see cref="SaveableSnapshot"/> from CaptureState (use
    /// SaveableSnapshot.Capture(this) for the default behavior, or build one
    /// manually). RestoreState receives a SaveableSnapshot - call
    /// snapshot.RestoreInto(this), or read snapshot.entries directly.
    /// </summary>
    public interface ISaveable
    {
        object CaptureState();
        void RestoreState(object state);
    }
}
