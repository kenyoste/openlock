using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace OpenLock
{
    internal sealed class PinStore
    {
        internal const int Iterations = 210000;
        private readonly string path;
        private byte[] salt, hash;
        private bool configured;
        internal bool IsConfigured { get { return configured; } }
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
                    configured = true;
                }
                finally { Array.Clear(clear, 0, clear.Length); }
            }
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
        internal bool Verify(string pin)
        {
            if (!configured || salt == null || hash == null) return false;
            if (!IsValid(pin)) return false;
            byte[] actual = Derive(pin, salt);
            int diff = actual.Length ^ hash.Length;
            for (int i = 0; i < actual.Length; i++) diff |= actual[i] ^ hash[i];
            Array.Clear(actual, 0, actual.Length);
            return diff == 0;
        }
        internal void Create(string pin)
        {
            if (configured) throw new InvalidOperationException("PIN already exists.");
            if (!IsValid(pin)) throw new ArgumentException("PIN 4–12 rakam olmalı.");
            byte[] nextSalt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(nextSalt);
            byte[] nextHash = Derive(pin, nextSalt);
            WriteProtected(nextSalt, nextHash);
            salt = nextSalt; hash = nextHash;
            configured = true;
        }

        internal void Change(string pin)
        {
            if (!configured) throw new InvalidOperationException("PIN has not been created.");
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
        private static readonly int[] CooldownSeconds = { 60, 300, 900, 3600, 43200, 86400 };
        private readonly string persistPath;
        private int wrongInBurst;
        private int escalation;
        private DateTime retryAt = DateTime.MinValue;

        internal AttemptGate(string persistPath = null)
        {
            this.persistPath = persistPath;
            Load();
        }

        internal int Failures { get { return wrongInBurst; } }
        internal int EscalationLevel { get { return escalation; } }
        internal int Remaining(DateTime now)
        {
            if (retryAt == DateTime.MinValue || now >= retryAt) return 0;
            return Math.Max(1, (int)Math.Ceiling((retryAt - now).TotalSeconds));
        }
        internal void Failed(DateTime now)
        {
            wrongInBurst++;
            if (wrongInBurst < 3)
            {
                Save();
                return;
            }
            int tier = Math.Min(escalation, CooldownSeconds.Length - 1);
            retryAt = now.AddSeconds(CooldownSeconds[tier]);
            if (escalation < CooldownSeconds.Length - 1) escalation++;
            wrongInBurst = 0;
            Save();
        }
        internal void Reset()
        {
            wrongInBurst = 0;
            escalation = 0;
            retryAt = DateTime.MinValue;
            Save();
        }

        private void Load()
        {
            if (string.IsNullOrEmpty(persistPath) || !File.Exists(persistPath))
                return;
            try
            {
                byte[] clear = ProtectedData.Unprotect(File.ReadAllBytes(persistPath), null, DataProtectionScope.CurrentUser);
                if (clear.Length != 20 || BitConverter.ToInt32(clear, 0) != 1)
                    return;
                wrongInBurst = BitConverter.ToInt32(clear, 4);
                escalation = BitConverter.ToInt32(clear, 8);
                long ticks = BitConverter.ToInt64(clear, 12);
                retryAt = ticks <= 0 ? DateTime.MinValue : new DateTime(ticks, DateTimeKind.Utc);
            }
            catch { wrongInBurst = 0; escalation = 0; retryAt = DateTime.MinValue; }
        }

        private void Save()
        {
            if (string.IsNullOrEmpty(persistPath))
                return;
            try
            {
                byte[] clear = new byte[20];
                Buffer.BlockCopy(BitConverter.GetBytes(1), 0, clear, 0, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(wrongInBurst), 0, clear, 4, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(escalation), 0, clear, 8, 4);
                long ticks = retryAt == DateTime.MinValue ? 0L : retryAt.Ticks;
                Buffer.BlockCopy(BitConverter.GetBytes(ticks), 0, clear, 12, 8);
                byte[] encrypted = ProtectedData.Protect(clear, null, DataProtectionScope.CurrentUser);
                Array.Clear(clear, 0, clear.Length);
                Directory.CreateDirectory(Path.GetDirectoryName(persistPath));
                string temp = persistPath + ".tmp";
                File.WriteAllBytes(temp, encrypted);
                if (File.Exists(persistPath)) File.Replace(temp, persistPath, null);
                else File.Move(temp, persistPath);
            }
            catch { }
        }
    }
}
