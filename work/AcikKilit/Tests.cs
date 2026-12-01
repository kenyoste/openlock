using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace AcikKilit
{
    internal static class Tests
    {
        private static int passed;
        private static void Check(bool condition, string name)
        {
            if (!condition) throw new Exception("FAIL: " + name);
            passed++; Console.WriteLine("PASS: " + name);
        }
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                Lang.Init(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-data", "lang.txt"));
                Check(PinStore.IsValid("1234") && PinStore.IsValid("123456789012"), "PIN length boundaries accepted");
                Check(!PinStore.IsValid("123") && !PinStore.IsValid("1234567890123"), "PIN length bounds enforced");
                Check(!PinStore.IsValid(" 1234") && !PinStore.IsValid("12a4") && !PinStore.IsValid("１２３４") && !PinStore.IsValid(null), "PIN alphabet and null rejected");
                var directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-data");
                Directory.CreateDirectory(directory);
                var path = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".dat");
                var store = new PinStore(path);
                Check(File.Exists(path), "Default PIN is persisted encrypted on first run");
                var initialHash = (byte[])typeof(PinStore).GetField("hash", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(store);
                Check(initialHash.Length == 32, "Packaged initial hash is 256 bits");
                Check(store.Verify(PinStore.DefaultPin), "Default PIN 1234 accepted on fresh store");
                Check(!store.Verify("000000000000"), "Wrong PIN rejected");
                store.Change("730162");
                Check(store.Verify("730162") && !store.Verify("730163"), "Changed PIN accepted and wrong PIN rejected");
                var loaded = new PinStore(path);
                Check(loaded.Verify("730162"), "DPAPI storage survives reload");
                Check(System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(path)).IndexOf("730162", StringComparison.Ordinal) < 0, "Saved file contains no plaintext PIN");
                loaded.Change("841273");
                Check(new PinStore(path).Verify("841273"), "Atomic replacement preserves updated PIN");
                File.WriteAllBytes(path, new byte[] { 1, 2, 3 });
                bool refused = false;
                try { new PinStore(path); } catch (System.Security.Cryptography.CryptographicException) { refused = true; }
                Check(refused, "Corrupt settings fail closed instead of resetting PIN");
                File.Delete(path);
                var gate = new AttemptGate(); var now = DateTime.UtcNow;
                for (int i = 0; i < 4; i++) gate.Failed(now);
                Check(gate.Remaining(now) == 0, "Four failures do not trigger premature cooldown");
                gate.Failed(now);
                Check(gate.Remaining(now) == 30 && gate.Remaining(now.AddSeconds(30)) == 0, "Fifth failure imposes 30 seconds and expires");
                gate.Failed(now); Check(gate.Remaining(now) == 60, "Repeated failures extend cooldown");
                for (int i = 0; i < 20; i++) gate.Failed(now);
                Check(gate.Remaining(now) == 300, "Cooldown capped at five minutes");
                gate.Reset(); Check(gate.Failures == 0 && gate.Remaining(now) == 0, "Authentication resets attempt gate");
                using (var input = new InputGuard())
                {
                    var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                    typeof(InputGuard).GetField("active", flags).SetValue(input, true);
                    var callback = typeof(InputGuard).GetMethod("OnKeyboard", flags);
                    IntPtr data = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Native.KeyboardData)));
                    try
                    {
                        Marshal.StructureToPtr(new Native.KeyboardData { Key = 65 }, data, false);
                        IntPtr handled = (IntPtr)callback.Invoke(input, new object[] { 0, new IntPtr(0x100), data });
                        int key;
                        Check(handled == new IntPtr(1) && input.TakeKey(out key) && key == 65 && input.TakeWake(), "Key-down blocked and queued for lock UI");
                        handled = (IntPtr)callback.Invoke(input, new object[] { 0, new IntPtr(0x101), data });
                        Check(handled == new IntPtr(1) && !input.TakeKey(out key), "Key-up blocked without duplicate PIN digit");
                        for (int i = 0; i < 150; i++) callback.Invoke(input, new object[] { 0, new IntPtr(0x100), data });
                        int count = 0; while (input.TakeKey(out key)) count++;
                        Check(count == 64, "Flooded key queue stays bounded");
                    }
                    finally { Marshal.FreeHGlobal(data); }
                    callback = typeof(InputGuard).GetMethod("OnMouse", flags);
                    data = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Native.MouseData)));
                    try
                    {
                        Marshal.StructureToPtr(new Native.MouseData(), data, false);
                        foreach (int msg in new[] { 0x201, 0x202, 0x204, 0x205, 0x207, 0x208, 0x20A, 0x20B, 0x20C, 0x20E })
                            Check((IntPtr)callback.Invoke(input, new object[] { 0, new IntPtr(msg), data }) == new IntPtr(1), "Mouse button/wheel blocked outside PIN panel: " + msg);
                    }
                    finally { Marshal.FreeHGlobal(data); }
                }
                var main = Ui.Load("Main.xaml"); var prompt = Ui.Load("Prompt.xaml");
                Check(main.FindName("LockButton") != null && main.FindName("DemoButton") != null && main.FindName("WindowsButton") != null && main.FindName("LanguageButton") != null, "Main XAML parses with required controls");
                Check(Lang.Options.Length == 15 && Lang.T("lock").Length > 0, "Localization exposes 15 languages");
                Check(prompt.FindName("Keypad") != null && prompt.FindName("PinDots") != null, "PIN XAML parses with required controls");
                main.Close(); prompt.Close();
                Console.WriteLine("TOTAL: " + passed + " passed."); return 0;
            }
            catch (Exception ex) { Console.WriteLine(ex.ToString()); return 1; }
        }
    }
}
