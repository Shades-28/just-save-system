namespace Rinval.SaveSystem
{
    public interface IStorageBackend
    {
        bool Exists(string fileName);
        byte[] Read(string fileName);
        void Write(string fileName, byte[] data);
        void Delete(string fileName);
        string ResolvePath(string fileName);
    }
}
