using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Rinval.SaveSystem
{
    public static class AesEncryptor
    {
        const int KeySizeBits = 256;
        const int BlockSizeBits = 128;

        public static byte[] Encrypt(byte[] plaintext, string passphrase)
        {
            using (var aes = Aes.Create())
            {
                aes.KeySize = KeySizeBits;
                aes.BlockSize = BlockSizeBits;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = DeriveKey(passphrase);
                aes.GenerateIV();

                using (var ms = new MemoryStream())
                {
                    ms.Write(aes.IV, 0, aes.IV.Length);
                    using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(plaintext, 0, plaintext.Length);
                    }
                    return ms.ToArray();
                }
            }
        }

        public static byte[] Decrypt(byte[] ciphertext, string passphrase)
        {
            using (var aes = Aes.Create())
            {
                aes.KeySize = KeySizeBits;
                aes.BlockSize = BlockSizeBits;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = DeriveKey(passphrase);

                int ivLen = BlockSizeBits / 8;
                byte[] iv = new byte[ivLen];
                Buffer.BlockCopy(ciphertext, 0, iv, 0, ivLen);
                aes.IV = iv;

                using (var ms = new MemoryStream(ciphertext, ivLen, ciphertext.Length - ivLen))
                using (var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read))
                using (var output = new MemoryStream())
                {
                    cs.CopyTo(output);
                    return output.ToArray();
                }
            }
        }

        static byte[] DeriveKey(string passphrase)
        {
            using (var sha = SHA256.Create())
            {
                return sha.ComputeHash(Encoding.UTF8.GetBytes(passphrase ?? ""));
            }
        }
    }
}
