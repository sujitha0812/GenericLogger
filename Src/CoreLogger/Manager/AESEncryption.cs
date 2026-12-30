using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.Manager
{
    public static class AESEncryption
    {
        private static readonly byte[] key;

        static AESEncryption()
        {
            using (var sha256 = SHA256.Create())
            {
                key = sha256.ComputeHash(Encoding.UTF8.GetBytes("LucidImaging"));
            }
        }
        /// <summary>
        /// Encrypts plain text and returns encrypted bytes.
        /// The IV is stored at the beginning of the returned byte array.
        /// </summary>
        public static byte[] Encrypt(string plainText)
        {
            if (plainText == null)
                throw new ArgumentNullException(nameof(plainText));

            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.GenerateIV();

                using (var encryptor = aes.CreateEncryptor())
                {
                    byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                    byte[] cipherBytes = encryptor.TransformFinalBlock(plainBytes,0,plainBytes.Length);

                    byte[] result = new byte[aes.IV.Length + cipherBytes.Length];

                    Buffer.BlockCopy(aes.IV,0,result,0,aes.IV.Length);
                    Buffer.BlockCopy(cipherBytes,0,result,aes.IV.Length,cipherBytes.Length);

                    return result;
                }
            }
        }

        /// <summary>
        /// Decrypts bytes produced by Encrypt().
        /// </summary>
        public static string Decrypt(byte[] encryptedData)
        {
            if (encryptedData == null)
                throw new ArgumentNullException(nameof(encryptedData));

            using (var aes = Aes.Create())
            {
                aes.Key = key;
                int ivLength = aes.BlockSize / 8;

                if (encryptedData.Length <= ivLength)
                    throw new CryptographicException("Invalid encrypted data.");

                byte[] iv = new byte[ivLength];

                Buffer.BlockCopy(encryptedData,0,iv,0,ivLength);
                aes.IV = iv;

                byte[] cipherBytes = new byte[encryptedData.Length - ivLength];

                Buffer.BlockCopy(encryptedData, ivLength, cipherBytes, 0, cipherBytes.Length);

                using (var decryptor = aes.CreateDecryptor())
                {
                    byte[] plainBytes = decryptor.TransformFinalBlock(cipherBytes,0,cipherBytes.Length);
                    return Encoding.UTF8.GetString(plainBytes);
                }
            }
        }

        /// <summary>
        /// Encrypts text and writes it directly to a file.
        /// </summary>
        public static void EncryptToFile(string plainText, string filePath)
        {
            byte[] encryptedData = Encrypt(plainText);
            File.WriteAllBytes(filePath, encryptedData);
        }

        /// <summary>
        /// Reads an encrypted file and decrypts it.
        /// </summary>
        public static string DecryptFromFile(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Encrypted file was not found.",filePath);

            byte[] encryptedData = File.ReadAllBytes(filePath);
            return Decrypt(encryptedData);
        }
    }
}
