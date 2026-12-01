using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace AcikKilit
{
    internal sealed class PinStore
    {
        internal const string DefaultPin = "1234";
        internal const int Iterations = 210000;
        private readonly string path;
        private byte[] salt, hash;
        internal PinStore(string file)
        {
            path = file;
            if (File.Exists(path))
            {
                byte[] clear = ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
                try
                {
                    if (clear.Length != 52 || BitConverter.ToInt32(clear, 0) != 1) throw new InvalidDataException("PIN kaydı okunamadı.");
                    salt = new byte[16]; hash = new byte[32];
                    Buffer.BlockCopy(clear, 4, salt, 0, 16); Buffer.BlockCopy(clear, 20, hash, 0, 32);
                }
                finally { Array.Clear(clear, 0, clear.Length); }
            }
            else
            {
                salt = Convert.FromBase64String("0SrlN/XCwGsdtFB0WceCyw==");
                hash = Convert.FromBase64String("bNZFTCACe7aheFWCKXYcstLJvy+eZnZjNwKr2oo4aEw=");
                TryPersist(salt, hash);
            }
        }
        private void TryPersist(byte[] currentSalt, byte[] currentHash)
        {
            try { WriteProtected(currentSalt, currentHash); }
            catch { }
        }
        private void WriteProtected(byte[] currentSalt, byte[] currentHash)
        {
            byte[] clear = new byte[52];
            Buffer.BlockCopy(BitConverter.GetBytes(1), 0, clear, 0, 4);
            Buffer.BlockCopy(currentSalt, 0, clear, 4, 16);
            Buffer.BlockCopy(currentHash, 0, clear, 20, 32);
            try
            {
                byte[] encrypted = ProtectedData.Protect(clear, null, DataProtectionScope.CurrentUser);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                File.WriteAllBytes(temp, encrypted);
                if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
            }
            finally { Array.Clear(clear, 0, clear.Length); }
        }
        internal static byte[] Derive(string pin, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(pin, salt, Iterations, HashAlgorithmName.SHA256)) return kdf.GetBytes(32);
        }
        internal static bool IsValid(string pin)
        {
            if (pin == null || pin.Length < 4 || pin.Length > 12) return false;
            foreach (char c in pin) if (c < '0' || c > '9') return false;
            return true;
        }
        internal bool IsDefaultPin() { return Verify(DefaultPin); }
        internal bool Verify(string pin)
        {
            if (!IsValid(pin)) return false;
            byte[] actual = Derive(pin, salt);
            int diff = actual.Length ^ hash.Length;
            for (int i = 0; i < actual.Length; i++) diff |= actual[i] ^ hash[i];
            Array.Clear(actual, 0, actual.Length);
            return diff == 0;
        }
        internal void Change(string pin)
        {
            if (!IsValid(pin)) throw new ArgumentException("PIN 4–12 rakam olmalı.");
            byte[] nextSalt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(nextSalt);
            byte[] nextHash = Derive(pin, nextSalt);
            WriteProtected(nextSalt, nextHash);
            salt = nextSalt; hash = nextHash;
        }
    }
    internal sealed class AttemptGate
    {
        internal int Failures { get; private set; }
        internal DateTime RetryAt { get; private set; }
        internal int Remaining(DateTime now) { return Math.Max(0, (int)Math.Ceiling((RetryAt - now).TotalSeconds)); }
        internal void Failed(DateTime now)
        {
            Failures++;
            if (Failures >= 5) RetryAt = now.AddSeconds(Math.Min(300, 30 * Math.Pow(2, Math.Min(4, Failures - 5))));
        }
        internal void Reset() { Failures = 0; RetryAt = DateTime.MinValue; }
    }
}
