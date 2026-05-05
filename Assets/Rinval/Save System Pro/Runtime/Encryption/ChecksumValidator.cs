using System;
using System.Security.Cryptography;

namespace Rinval.SaveSystem
{
    public static class ChecksumValidator
    {
        const int ChecksumLength = 32; // SHA-256

        public static byte[] Append(byte[] data)
        {
            byte[] hash = ComputeHash(data);
            byte[] result = new byte[data.Length + ChecksumLength];
            Buffer.BlockCopy(data, 0, result, 0, data.Length);
            Buffer.BlockCopy(hash, 0, result, data.Length, ChecksumLength);
            return result;
        }

        public static bool Verify(byte[] dataWithChecksum, out byte[] payload)
        {
            payload = null;
            if (dataWithChecksum == null || dataWithChecksum.Length < ChecksumLength) return false;

            int payloadLen = dataWithChecksum.Length - ChecksumLength;
            byte[] data = new byte[payloadLen];
            byte[] storedHash = new byte[ChecksumLength];
            Buffer.BlockCopy(dataWithChecksum, 0, data, 0, payloadLen);
            Buffer.BlockCopy(dataWithChecksum, payloadLen, storedHash, 0, ChecksumLength);

            byte[] expectedHash = ComputeHash(data);
            for (int i = 0; i < ChecksumLength; i++)
                if (storedHash[i] != expectedHash[i]) return false;

            payload = data;
            return true;
        }

        static byte[] ComputeHash(byte[] data)
        {
            using (var sha = SHA256.Create()) return sha.ComputeHash(data);
        }
    }
}
