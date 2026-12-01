using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
namespace MyFootballCareer
{
    // 저장 파일 잠금: 내용을 암호화하고(AES), 한 글자라도 바뀌면 알 수 있게 서명합니다(HMAC-SHA256).
    // 파일 모양: "GOF1:" + base64(IV 16바이트 + 암호문 + 서명 32바이트). 서명에는 파일 이름도 들어가 다른 저장 파일로 바꿔치기할 수 없습니다.
    // 열쇠는 공개 저장소에 올리지 않는 SaveSecret.Local.cs에 있습니다. 그 파일을 잃으면 잠긴 저장을 열 수 없으니 따로 보관해야 합니다.
    public static partial class SaveVault
    {
        const string Magic = "GOF1:";

        // SaveSecret.Local.cs가 채움 (없으면 아무 일도 하지 않음)
        static partial void LocalSecret(ref byte[] secret);

        static byte[] encKey, macKey;
        public static bool HasLocalSecret { get { Keys(); return hasLocal; } }
        static bool hasLocal;

        static void Keys()
        {
            if (encKey != null) return;
            byte[] secret = null;
            LocalSecret(ref secret);
            hasLocal = secret != null && secret.Length >= 32;
            if (!hasLocal) secret = Encoding.UTF8.GetBytes("God_of_Football development key - not for release builds");   // 공개된 열쇠: 개발할 때만
            macKey = Derive(secret, "gof-save-mac");
            encKey = Derive(secret, "gof-save-enc");
        }

        static byte[] Derive(byte[] secret, string label)
        {
            using (var h = new HMACSHA256(secret)) return h.ComputeHash(Encoding.UTF8.GetBytes(label));
        }

        public static bool IsSealed(string text) { return text != null && text.StartsWith(Magic, StringComparison.Ordinal); }

        public static string Seal(string plain, string fileName)
        {
            Keys();
            byte[] iv = new byte[16], cipher;
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(iv);
            using (var aes = Aes.Create())
            {
                aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7; aes.KeySize = 256;
                using (var enc = aes.CreateEncryptor(encKey, iv))
                {
                    byte[] data = Encoding.UTF8.GetBytes(plain);
                    cipher = enc.TransformFinalBlock(data, 0, data.Length);
                }
            }
            byte[] tag = Sign(iv, cipher, cipher.Length, 0, fileName);
            var all = new byte[iv.Length + cipher.Length + tag.Length];
            Buffer.BlockCopy(iv, 0, all, 0, iv.Length);
            Buffer.BlockCopy(cipher, 0, all, iv.Length, cipher.Length);
            Buffer.BlockCopy(tag, 0, all, iv.Length + cipher.Length, tag.Length);
            return Magic + Convert.ToBase64String(all);
        }

        // 서명이 맞지 않으면 내용을 읽지 않고 예외
        public static string Open(string text, string fileName)
        {
            Keys();
            if (!IsSealed(text)) throw new InvalidDataException("잠긴 저장 파일이 아닙니다.");
            byte[] all;
            try { all = Convert.FromBase64String(text.Substring(Magic.Length).Trim()); }
            catch (FormatException) { throw new InvalidDataException("저장 파일이 바뀌었거나 손상되었습니다."); }
            int n = all.Length - 16 - 32;
            if (n <= 0 || n % 16 != 0) throw new InvalidDataException("저장 파일이 바뀌었거나 손상되었습니다.");
            var iv = new byte[16];
            Buffer.BlockCopy(all, 0, iv, 0, 16);
            byte[] tag = Sign(iv, all, n, 16, fileName);
            int diff = 0;
            for (int i = 0; i < 32; i++) diff |= tag[i] ^ all[16 + n + i];
            if (diff != 0) throw new InvalidDataException("저장 파일이 바뀌었거나 손상되었습니다.");
            using (var aes = Aes.Create())
            {
                aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7; aes.KeySize = 256;
                using (var dec = aes.CreateDecryptor(encKey, iv)) return Encoding.UTF8.GetString(dec.TransformFinalBlock(all, 16, n));
            }
        }

        static byte[] Sign(byte[] iv, byte[] data, int count, int offset, string fileName)
        {
            using (var h = new HMACSHA256(macKey))
            {
                byte[] head = Encoding.UTF8.GetBytes(Magic + fileName + "\n");
                h.TransformBlock(head, 0, head.Length, null, 0);
                h.TransformBlock(iv, 0, iv.Length, null, 0);
                h.TransformFinalBlock(data, offset, count);
                return h.Hash;
            }
        }
    }
}
