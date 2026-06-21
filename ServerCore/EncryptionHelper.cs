using System.Security.Cryptography;
using System.Text;
using TShockAPI;

namespace ServerCore
{
    public static class EncryptionHelper
    {
        private static byte[]? _key;
        private static readonly string KeyPath = Path.Combine(TShock.SavePath, "servercore.key");

        public static void Initialize()
        {
            if (File.Exists(KeyPath))
            {
                _key = File.ReadAllBytes(KeyPath);
            }
            else
            {
                _key = new byte[32]; // 256 bits
                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(_key);
                }
                File.WriteAllBytes(KeyPath, _key);
            }
        }

        public static string Encrypt(string plainText)
        {
            if (_key == null) throw new InvalidOperationException("Encryption not initialized.");
            if (string.IsNullOrEmpty(plainText)) return "";

            using (Aes aes = Aes.Create())
            {
                aes.Key = _key;
                aes.GenerateIV();
                var iv = aes.IV;

                using (var encryptor = aes.CreateEncryptor(aes.Key, iv))
                using (var ms = new MemoryStream())
                {
                    ms.Write(iv, 0, iv.Length);
                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    using (var sw = new StreamWriter(cs))
                    {
                        sw.Write(plainText);
                    }
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        public static string Decrypt(string cipherText)
        {
            if (_key == null) throw new InvalidOperationException("Encryption not initialized.");
            if (string.IsNullOrEmpty(cipherText)) return "";

            try
            {
                byte[] fullCipher = Convert.FromBase64String(cipherText);

                using (Aes aes = Aes.Create())
                {
                    aes.Key = _key;
                    byte[] iv = new byte[aes.BlockSize / 8];
                    byte[] cipher = new byte[fullCipher.Length - iv.Length];

                    Buffer.BlockCopy(fullCipher, 0, iv, 0, iv.Length);
                    Buffer.BlockCopy(fullCipher, iv.Length, cipher, 0, cipher.Length);
                    aes.IV = iv;

                    using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                    using (var ms = new MemoryStream(cipher))
                    using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                    using (var sr = new StreamReader(cs))
                    {
                        return sr.ReadToEnd();
                    }
                }
            }
            catch
            {
                return ""; // Failed to decrypt (invalid key or malformed data)
            }
        }
    }
}
