using System.IO;
using UnityEngine;

namespace Rinval.SaveSystem
{
    public class FileBackend : IStorageBackend
    {
        public string ResolvePath(string fileName)
        {
            return Path.Combine(Application.persistentDataPath, fileName);
        }

        public bool Exists(string fileName)
        {
            return File.Exists(ResolvePath(fileName));
        }

        public byte[] Read(string fileName)
        {
            string path = ResolvePath(fileName);
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }

        public void Write(string fileName, byte[] data)
        {
            string path = ResolvePath(fileName);
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            // Atomic write-then-rename so a crash mid-save can't corrupt the existing file.
            string temp = path + ".tmp";
            File.WriteAllBytes(temp, data);

            if (File.Exists(path))
            {
                string backup = path + ".bak";
                if (File.Exists(backup)) File.Delete(backup);
                File.Move(path, backup);
            }
            File.Move(temp, path);
        }

        public void Delete(string fileName)
        {
            string path = ResolvePath(fileName);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
