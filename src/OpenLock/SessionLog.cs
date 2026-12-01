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
        private readonly string path;
        private readonly List<LockSession> history = new List<LockSession>();
        private LockSession current;

        internal SessionLog(string file)
        {
            path = file;
            Load();
        }

        internal void StartSession(bool demo)
        {
            current = new LockSession { Started = DateTime.Now, Demo = demo };
            Add("log_lock_start");
        }

        internal void EndSession(bool success)
        {
            if (current == null) return;
            if (success) { current.Unlocked = true; Add("log_unlocked"); }
            else Add("log_lock_end");
            history.Insert(0, current);
            while (history.Count > 3) history.RemoveAt(history.Count - 1);
            current = null;
            Save();
        }

        internal void MouseActivity() { if (current != null) { current.MouseWakes++; Add("log_mouse"); } }
        internal void KeyActivity() { if (current != null) { current.KeyWakes++; Add("log_keyboard"); } }
        internal void WrongPin() { if (current != null) { current.WrongPins++; Add("log_wrong_pin"); } }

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
            int max = Math.Min(session.Lines.Count, 12);
            for (int i = Math.Max(0, session.Lines.Count - max); i < session.Lines.Count; i++)
            {
                string[] p = session.Lines[i].Split('|');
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
            while (current.Lines.Count > 40) current.Lines.RemoveAt(0);
        }

        private void Load()
        {
            if (!File.Exists(path)) return;
            try
            {
                foreach (string block in File.ReadAllText(path, Encoding.UTF8).Split(new[] { "---\r\n", "---\n" }, StringSplitOptions.RemoveEmptyEntries))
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
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
    }
}