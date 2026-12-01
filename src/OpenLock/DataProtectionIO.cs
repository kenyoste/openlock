using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace OpenLock
{
    internal static class DataProtectionIO
    {
        private const int SessionFormat = 2;

        internal static void WriteUserFile(string path, string plainUtf8)
        {
            byte[] clear = Encoding.UTF8.GetBytes(plainUtf8);
            try
            {
                byte[] payload = new byte[4 + clear.Length];
                Buffer.BlockCopy(BitConverter.GetBytes(SessionFormat), 0, payload, 0, 4);
                Buffer.BlockCopy(clear, 0, payload, 4, clear.Length);
                byte[] encrypted = ProtectedData.Protect(payload, null, DataProtectionScope.CurrentUser);
                Array.Clear(payload, 0, payload.Length);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                File.WriteAllBytes(temp, encrypted);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally
            {
                Array.Clear(clear, 0, clear.Length);
            }
        }

        internal static string ReadUserFile(string path)
        {
            if (!File.Exists(path))
                return null;
            try
            {
                byte[] encrypted = File.ReadAllBytes(path);
                byte[] payload = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
                try
                {
                    if (payload.Length < 4)
                        return null;
                    int format = BitConverter.ToInt32(payload, 0);
                    if (format != SessionFormat)
                        return null;
                    int len = payload.Length - 4;
                    if (len <= 0)
                        return string.Empty;
                    return Encoding.UTF8.GetString(payload, 4, len);
                }
                finally
                {
                    Array.Clear(payload, 0, payload.Length);
                }
            }
            catch
            {
                return TryReadLegacyPlainText(path);
            }
        }

        internal static void MigratePlainTextToProtected(string oldPath, string newPath)
        {
            if (!File.Exists(oldPath) || File.Exists(newPath))
                return;
            try
            {
                string plain = File.ReadAllText(oldPath, Encoding.UTF8);
                WriteUserFile(newPath, plain);
                File.Delete(oldPath);
            }
            catch { }
        }

        private static string TryReadLegacyPlainText(string path)
        {
            try
            {
                return File.ReadAllText(path, Encoding.UTF8);
            }
            catch
            {
                return null;
            }
        }
    }
}