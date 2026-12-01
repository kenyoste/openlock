using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace OpenLock
{
    internal sealed class LockSession
    {
        internal DateTime Started;
        internal bool Demo;
        internal int MouseWakes, KeyWakes, WrongPins;
        internal bool Unlocked;
        internal readonly List<string> Lines = new List<string>();
    }

    internal sealed class SessionLog
    {
        internal const int KeyMergeGapMs = 400;
        internal const int KeyLineFlushMs = 900;
        internal const int MaxSessionLines = 100;
        internal const int SessionLineTrimBatch = 10;
        internal const int MouseLogMinGapMs = 2500;
        internal const int DisplayLineCap = 25;

        private readonly string path;
        private readonly List<LockSession> history = new List<LockSession>();
        private LockSession current;
        private readonly List<string> keyTokens = new List<string>();
        private readonly StringBuilder keyRun = new StringBuilder();
        private long lastKeyUnixMs = -1;
        private long lastMouseLogMs = -1;

        internal SessionLog(string file)
        {
            path = file;
            string legacy = Path.ChangeExtension(file, ".txt");
            if (legacy != null) DataProtectionIO.MigratePlainTextToProtected(legacy, path);
            Load();
        }

        internal void StartSession(bool demo)
        {
            ResetKeyBuffer();
            lastMouseLogMs = -1;
            current = new LockSession { Started = DateTime.Now, Demo = demo };
            Add("log_lock_start");
        }

        internal void EndSession(bool success)
        {
            if (current == null) return;
            if (success)
            {
                ResetKeyBuffer();
                ScrubTrailingSuccessKeys();
                current.Unlocked = true;
                Add("log_unlocked");
            }
            else
            {
                FlushKeyLine(force: true);
                Add("log_lock_end");
            }
            history.Insert(0, current);
            while (history.Count > 3) history.RemoveAt(history.Count - 1);
            current = null;
            Save();
        }

        internal void MouseActivity()
        {
            if (current == null) return;
            current.MouseWakes++;
            long nowMs = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond;
            if (lastMouseLogMs < 0 || nowMs - lastMouseLogMs >= MouseLogMinGapMs)
            {
                lastMouseLogMs = nowMs;
                Add("log_mouse");
            }
        }

        internal void RecordKey(int virtualKey, DateTime utcNow)
        {
            if (current == null) return;
            current.KeyWakes++;
            long nowMs = utcNow.Ticks / TimeSpan.TicksPerMillisecond;
            if (lastKeyUnixMs >= 0 && nowMs - lastKeyUnixMs > KeyLineFlushMs)
                FlushKeyLine(force: true);

            string symbol = KeySymbol(virtualKey);
            if (symbol == null)
            {
                FlushKeyRun();
                keyTokens.Add(NameSpecialKey(virtualKey));
            }
            else
            {
                bool continueRun = keyRun.Length > 0
                    && lastKeyUnixMs >= 0
                    && nowMs - lastKeyUnixMs <= KeyMergeGapMs;
                if (!continueRun)
                {
                    FlushKeyRun();
                    keyRun.Append(symbol);
                }
                else
                    keyRun.Append(symbol);
            }

            lastKeyUnixMs = nowMs;
        }

        internal void TickKeyBuffer(DateTime utcNow)
        {
            if (current == null || lastKeyUnixMs < 0) return;
            long nowMs = utcNow.Ticks / TimeSpan.TicksPerMillisecond;
            if (nowMs - lastKeyUnixMs >= KeyLineFlushMs)
                FlushKeyLine(force: true);
        }

        internal void WrongPin()
        {
            if (current == null) return;
            FlushKeyLine(force: true);
            MarkLastKeyLineAsFailed();
            current.WrongPins++;
            Add("log_wrong_pin");
        }

        internal string BuildDisplayText()
        {
            var sb = new StringBuilder();
            if (history.Count == 0 && current == null) return Lang.T("log_empty");
            int index = 1;
            foreach (LockSession session in history)
                AppendSession(sb, ref index, session);
            if (current != null) AppendSession(sb, ref index, current, true);
            return sb.ToString().TrimEnd();
        }

        private void AppendSession(StringBuilder sb, ref int index, LockSession session, bool active = false)
        {
            string title = Lang.F("log_session_title", index, session.Started.ToString("g"), session.Demo ? Lang.T("log_demo") : Lang.T("log_live"));
            if (active) title += " · " + Lang.T("log_active");
            sb.AppendLine(title);
            sb.AppendLine(Lang.F("log_session_stats", session.MouseWakes, session.KeyWakes, session.WrongPins));
            int max = Math.Min(session.Lines.Count, DisplayLineCap);
            for (int i = Math.Max(0, session.Lines.Count - max); i < session.Lines.Count; i++)
            {
                string[] p = session.Lines[i].Split('|');
                if (p.Length >= 3 && p[0] == "keys_failed")
                    sb.AppendLine("  · " + p[1] + "  " + Lang.T("log_wrong_pin_try") + ": " + p[2]);
                else if (p.Length >= 3 && p[0] == "keys")
                    sb.AppendLine("  · " + p[1] + "  " + Lang.T("log_keys") + ": " + p[2]);
                else
                    sb.AppendLine("  · " + (p.Length > 1 ? p[1] + "  " : "") + Lang.T(p[0]));
            }
            sb.AppendLine();
            index++;
        }

        private void Add(string key)
        {
            if (current == null) return;
            string stamp = DateTime.Now.ToString("HH:mm:ss");
            current.Lines.Add(key + "|" + stamp);
            TrimSessionLines();
        }

        private void AddKeyLine(string tokens)
        {
            if (current == null || string.IsNullOrEmpty(tokens)) return;
            string stamp = DateTime.Now.ToString("HH:mm:ss");
            current.Lines.Add("keys|" + stamp + "|" + tokens);
            TrimSessionLines();
        }

        private void TrimSessionLines()
        {
            if (current == null) return;
            while (current.Lines.Count > MaxSessionLines)
            {
                for (int i = 0; i < SessionLineTrimBatch && current.Lines.Count > 0; i++)
                    current.Lines.RemoveAt(0);
            }
        }

        private void ScrubTrailingSuccessKeys()
        {
            if (current == null) return;
            for (int i = current.Lines.Count - 1; i >= 0; i--)
            {
                string line = current.Lines[i];
                if (line.StartsWith("keys|", StringComparison.Ordinal))
                    current.Lines.RemoveAt(i);
                else
                    break;
            }
        }

        private void MarkLastKeyLineAsFailed()
        {
            if (current == null) return;
            for (int i = current.Lines.Count - 1; i >= 0; i--)
            {
                string line = current.Lines[i];
                if (line.StartsWith("keys|", StringComparison.Ordinal))
                {
                    current.Lines[i] = "keys_failed|" + line.Substring(5);
                    return;
                }
            }
        }

        private void FlushKeyRun()
        {
            if (keyRun.Length == 0) return;
            string piece = keyRun.Length == 1
                ? keyRun.ToString()
                : keyRun.ToString().ToLowerInvariant();
            keyTokens.Add(piece);
            keyRun.Length = 0;
        }

        private void FlushKeyLine(bool force)
        {
            if (!force && keyTokens.Count == 0 && keyRun.Length == 0)
                return;
            FlushKeyRun();
            if (keyTokens.Count == 0)
            {
                lastKeyUnixMs = -1;
                return;
            }
            AddKeyLine(string.Join(" ", keyTokens));
            keyTokens.Clear();
            lastKeyUnixMs = -1;
        }

        private void ResetKeyBuffer()
        {
            keyRun.Length = 0;
            keyTokens.Clear();
            lastKeyUnixMs = -1;
        }

        private static string KeySymbol(int virtualKey)
        {
            if (virtualKey >= 65 && virtualKey <= 90) return ((char)virtualKey).ToString();
            if (virtualKey >= 48 && virtualKey <= 57) return ((char)virtualKey).ToString();
            if (virtualKey >= 96 && virtualKey <= 105) return ((char)('0' + virtualKey - 96)).ToString();
            if (virtualKey >= 97 && virtualKey <= 122) return ((char)virtualKey).ToString();
            return null;
        }

        private static string NameSpecialKey(int virtualKey)
        {
            switch (virtualKey)
            {
                case 8: return "back";
                case 9: return "tab";
                case 13: return "enter";
                case 27: return "esc";
                case 32: return "space";
                case 37: return "left";
                case 38: return "up";
                case 39: return "right";
                case 40: return "down";
                case 46: return "del";
                default: return "k" + virtualKey;
            }
        }

        private void Load()
        {
            string text = DataProtectionIO.ReadUserFile(path);
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                foreach (string block in text.Split(new[] { "---\r\n", "---\n" }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var session = new LockSession();
                    string[] lines = block.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    if (lines.Length == 0) continue;
                    string[] head = lines[0].Split('|');
                    if (head.Length < 3) continue;
                    DateTime.TryParse(head[0], out session.Started);
                    session.Demo = head[1] == "1";
                    int mouse, keys, wrong;
                    if (!int.TryParse(head[2], out mouse) || !int.TryParse(head[3], out keys) || !int.TryParse(head[4], out wrong))
                        continue;
                    session.MouseWakes = mouse;
                    session.KeyWakes = keys;
                    session.WrongPins = wrong;
                    session.Unlocked = head[5] == "1";
                    for (int i = 1; i < lines.Length; i++) session.Lines.Add(lines[i]);
                    history.Add(session);
                }
                while (history.Count > 3) history.RemoveAt(history.Count - 1);
            }
            catch { history.Clear(); }
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var sb = new StringBuilder();
                foreach (LockSession session in history)
                {
                    sb.Append(session.Started.ToString("o")).Append('|').Append(session.Demo ? '1' : '0').Append('|')
                        .Append(session.MouseWakes).Append('|').Append(session.KeyWakes).Append('|').Append(session.WrongPins).Append('|')
                        .Append(session.Unlocked ? '1' : '0').AppendLine();
                    foreach (string line in session.Lines) sb.AppendLine(line);
                    sb.AppendLine("---");
                }
                DataProtectionIO.WriteUserFile(path, sb.ToString());
            }
            catch { }
        }
    }
}