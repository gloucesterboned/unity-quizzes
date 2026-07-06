using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public static class AESUtil
{
    // Derive key & IV from passphrase using PBKDF2
    private static void DeriveKeyFromPassword(string password, byte[] salt, out byte[] key, out byte[] iv)
    {
        // 32 bytes key (256-bit), 16 bytes IV (128-bit)
        using (var derive = new Rfc2898DeriveBytes(password, salt, 10000))
        {
            key = derive.GetBytes(32);
            iv = derive.GetBytes(16);
        }
    }

    // Decrypts a Base64 ciphertext produced by EncryptStringToBase64 (see below)
    public static string DecryptStringFromBase64(string base64Ciphertext, string password)
    {
        byte[] allBytes = Convert.FromBase64String(base64Ciphertext);

        // first 16 bytes will be salt (we'll prefix salt on encryption)
        byte[] salt = new byte[16];
        Buffer.BlockCopy(allBytes, 0, salt, 0, salt.Length);

        byte[] cipher = new byte[allBytes.Length - salt.Length];
        Buffer.BlockCopy(allBytes, salt.Length, cipher, 0, cipher.Length);

        DeriveKeyFromPassword(password, salt, out byte[] key, out byte[] iv);

        using (Aes aesAlg = Aes.Create())
        {
            aesAlg.Key = key;
            aesAlg.IV = iv;
            aesAlg.Mode = CipherMode.CBC;
            aesAlg.Padding = PaddingMode.PKCS7;

            using (var msDecrypt = new MemoryStream())
            using (var csDecrypt = new CryptoStream(msDecrypt, aesAlg.CreateDecryptor(), CryptoStreamMode.Write))
            {
                csDecrypt.Write(cipher, 0, cipher.Length);
                csDecrypt.FlushFinalBlock();
                byte[] plain = msDecrypt.ToArray();
                return Encoding.UTF8.GetString(plain);
            }
        }
    }

    // Encrypts plaintext and returns base64 string: [salt(16 bytes)] + ciphertext
    public static string EncryptStringToBase64(string plainText, string password)
    {
        byte[] salt = new byte[16];
        using (var rng = RandomNumberGenerator.Create())
            rng.GetBytes(salt);

        DeriveKeyFromPassword(password, salt, out byte[] key, out byte[] iv);

        using (Aes aesAlg = Aes.Create())
        {
            aesAlg.Key = key;
            aesAlg.IV = iv;
            aesAlg.Mode = CipherMode.CBC;
            aesAlg.Padding = PaddingMode.PKCS7;

            using (var msEncrypt = new MemoryStream())
            using (var csEncrypt = new CryptoStream(msEncrypt, aesAlg.CreateEncryptor(), CryptoStreamMode.Write))
            {
                byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                csEncrypt.Write(plainBytes, 0, plainBytes.Length);
                csEncrypt.FlushFinalBlock();
                byte[] cipher = msEncrypt.ToArray();

                // Prefix salt + cipher
                byte[] combined = new byte[salt.Length + cipher.Length];
                Buffer.BlockCopy(salt, 0, combined, 0, salt.Length);
                Buffer.BlockCopy(cipher, 0, combined, salt.Length, cipher.Length);

                return Convert.ToBase64String(combined);
            }
        }
    }
}

