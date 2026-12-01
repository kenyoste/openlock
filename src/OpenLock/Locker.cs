using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace OpenLock
{
    internal sealed class Locker : IDisposable
    {
        private readonly Window panel;
        private readonly PinStore pins;
        private readonly AttemptGate attempts;
        private readonly Action<string> report;
        private readonly SessionLog sessions;
        private readonly List<Window> shields = new List<Window>();
        private readonly DispatcherTimer tick;
        private InputGuard guard;
        private Window prompt, demoBadge;
        private string entered = "";
        private bool tearingDown, checking, demo, windowsRequested, systemLocked;
        private DateTime lastActivity, started, foreignSince;
        private long heartbeat;
        private bool winLockHotkeyRegistered;
        private const int DangerousForegroundMs = 1200;
        internal bool Locked { get; private set; }
        internal bool PromptVisible { get { return prompt != null && prompt.IsVisible; } }
        internal event Action Unlocked;

        internal Locker(Window panel, PinStore pins, AttemptGate attempts, SessionLog sessions, Action<string> report)
        {
            this.panel = panel; this.pins = pins; this.attempts = attempts; this.sessions = sessions; this.report = report;
            tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(35) };
            tick.Tick += Tick;
            Microsoft.Win32.SystemEvents.SessionSwitch += SessionChanged;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += DisplayChanged;
        }
        internal async Task Start(bool trial)
        {
            if (Locked) return;
            Locked = true; demo = trial; windowsRequested = false; systemLocked = false; tearingDown = false;
            entered = ""; checking = false; foreignSince = DateTime.MinValue;
            panel.Hide();
            await Task.Delay(180);
            try
            {
                sessions.StartSession(trial);
                if (!ProcessGuard.Arm())
                    throw new InvalidOperationException(Lang.T("guard_start_fail"));
                guard = new InputGuard();
                guard.Start();
                IntPtr panelHandle = new WindowInteropHelper(panel).Handle;
                winLockHotkeyRegistered = Native.RegisterHotKey(
                    panelHandle,
                    Native.HotKeyWinLock,
                    Native.ModWin | Native.ModNorepeat,
                    0x4C);
                foreach (Forms.Screen screen in Forms.Screen.AllScreens)
                {
                    var shield = new Window
                    {
                        Title = Lang.T("shield_title"), WindowStyle = WindowStyle.None,
                        ResizeMode = ResizeMode.NoResize, AllowsTransparency = true,
                        Background = new SolidColorBrush(Color.FromArgb(1, 255, 255, 255)),
                        ShowInTaskbar = false, Topmost = true,
                        Left = screen.Bounds.Left, Top = screen.Bounds.Top, Width = screen.Bounds.Width, Height = screen.Bounds.Height
                    };
                    shield.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) { if (!tearingDown) e.Cancel = true; };
                    shield.PreviewTouchDown += delegate(object sender, System.Windows.Input.TouchEventArgs e) { e.Handled = true; ShowPrompt(); };
                    shield.PreviewStylusDown += delegate(object sender, System.Windows.Input.StylusDownEventArgs e) { e.Handled = true; ShowPrompt(); };
                    shield.PreviewMouseDown += delegate(object sender, System.Windows.Input.MouseButtonEventArgs e) { e.Handled = true; sessions.MouseActivity(); ShowPrompt(); };
                    shields.Add(shield); shield.Show();
                    var b = screen.Bounds;
                    Native.SetWindowPos(new WindowInteropHelper(shield).Handle, new IntPtr(-1), b.X, b.Y, b.Width, b.Height, 0x40);
                }
                started = lastActivity = DateTime.UtcNow;
                Interlocked.Exchange(ref heartbeat, DateTime.UtcNow.Ticks);
                if (demo) ShowDemoBadge();
                tick.Start();
            }
            catch (Exception ex)
            {
                ProcessGuard.Disarm();
                sessions.EndSession(false);
                End(false);
                report(Lang.T("lock_start_fail") + ex.Message);
            }
        }
        private void Tick(object sender, EventArgs args)
        {
            Interlocked.Exchange(ref heartbeat, DateTime.UtcNow.Ticks);
            if (!Locked || guard == null) return;
            DateTime now = DateTime.UtcNow;
            if (demo && (now - started).TotalSeconds >= 15) { End(true); return; }
            if (demoBadge != null)
                ((TextBlock)((Border)demoBadge.Content).Child).Text = Lang.F("demo_badge", Math.Max(0, 15 - (int)(now - started).TotalSeconds));
            if (systemLocked) return;
            bool activity = guard.TakeWake();
            if (activity) { sessions.MouseActivity(); lastActivity = now; ShowPrompt(); }
            int key;
            while (guard.TakeKey(out key))
            {
                sessions.RecordKey(key, now); lastActivity = now; ShowPrompt();
                if (key >= 48 && key <= 57) Append((char)key);
                else if (key >= 96 && key <= 105) Append((char)('0' + key - 96));
                else if (key == 8) Backspace();
                else if (key == 13) Submit();
                else if (key == 27 && !checking) HidePrompt();
            }
            if (PromptVisible)
            {
                int remaining = attempts.Remaining(now);
                if (remaining > 0) SetError(Lang.F("error_many_wait", remaining));
                else if (!checking) SetError(Lang.T("try_again"));
                if (!checking && (now - lastActivity).TotalSeconds > 10) HidePrompt();
            }
            sessions.TickKeyBuffer(now);
            // Losing the active desktop / foreground is an escape risk. Request the OS lock.
            // This is a fallback, not a claim that a user-mode overlay is an OS security boundary.
            if ((now - started).TotalSeconds > 0.8 && !windowsRequested && !systemLocked)
            {
                IntPtr front = Native.GetForegroundWindow();
                if (front == IntPtr.Zero)
                {
                    foreignSince = DateTime.MinValue;
                    return;
                }
                uint process;
                Native.GetWindowThreadProcessId(front, out process);
                if (process == (uint)Process.GetCurrentProcess().Id)
                {
                    foreignSince = DateTime.MinValue;
                    return;
                }
                if (!IsDangerousForeground(process))
                {
                    foreignSince = DateTime.MinValue;
                    return;
                }
                if (foreignSince == DateTime.MinValue) foreignSince = now;
                if ((now - foreignSince).TotalMilliseconds >= DangerousForegroundMs)
                    SecureFallback();
            }
        }
        private void ShowDemoBadge()
        {
            var screen = Forms.Screen.PrimaryScreen;
            demoBadge = new Window { Title = Lang.T("demo_badge_title"), Width = 280, Height = 36, WindowStyle = WindowStyle.None,
                AllowsTransparency = true, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false, ShowActivated = false, Topmost = true };
            demoBadge.Content = new Border { Background = new SolidColorBrush(Color.FromRgb(24, 38, 59)), CornerRadius = new CornerRadius(10),
                Child = new TextBlock { Text = Lang.F("demo_badge", 15), Foreground = Brushes.White, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            demoBadge.Show();
            Native.Rect bounds; Native.GetWindowRect(new WindowInteropHelper(demoBadge).Handle, out bounds);
            Native.SetWindowPos(new WindowInteropHelper(demoBadge).Handle, new IntPtr(-1), screen.WorkingArea.Left + 20, screen.WorkingArea.Bottom - (bounds.Bottom - bounds.Top) - 20, 0, 0, 0x11);
        }
        private void EnsurePrompt()
        {
            if (prompt != null) return;
            prompt = Ui.Load("Prompt.xaml");
            AppAssets.ApplyPromptLogo(prompt);
            BrandTypography.ApplyApplication(prompt);
            prompt.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) { if (!tearingDown) e.Cancel = true; };
            var keypad = (UniformGrid)prompt.FindName("Keypad");
            foreach (Button button in keypad.Children)
                button.Click += delegate(object sender, RoutedEventArgs e)
                {
                    lastActivity = DateTime.UtcNow;
                    string value = (string)((Button)sender).Tag;
                    if (value == "back") Backspace(); else if (value == "enter") Submit(); else Append(value[0]);
                };
            ((Button)prompt.FindName("HidePromptButton")).Click += delegate { if (!checking) HidePrompt(); };
            var winLock = prompt.FindName("WindowsLockButton") as Button;
            if (winLock != null)
                winLock.Click += delegate { UserWorkstationLock(); };
            prompt.LocationChanged += delegate { UpdateHitArea(); };
            prompt.SizeChanged += delegate { UpdateHitArea(); };
            RefreshPromptLanguage();
        }
        internal void RefreshLanguage()
        {
            foreach (Window shield in shields) shield.Title = Lang.T("shield_title");
            if (demoBadge != null) demoBadge.Title = Lang.T("demo_badge_title");
            RefreshPromptLanguage();
        }
        private void RefreshPromptLanguage()
        {
            if (prompt == null) return;
            Lang.ApplyPrompt(prompt);
            ((TextBlock)prompt.FindName("PromptTitle")).Text = demo ? Lang.T("prompt_demo_title") : Lang.T("prompt_title");
            RefreshDots();
        }
        private void ShowPrompt()
        {
            if (!Locked || systemLocked || tearingDown) return;
            EnsurePrompt();
            if (prompt.IsVisible) return;
            entered = ""; RefreshDots();
            SetError(attempts.Remaining(DateTime.UtcNow) > 0 ? Lang.T("error_wait") : Lang.T("error_use_keys"));
            Native.Point cursor; Native.GetCursorPos(out cursor);
            var screen = Forms.Screen.FromPoint(new System.Drawing.Point(cursor.X, cursor.Y));
            // Initial position brings the window onto the target monitor before native centering.
            prompt.Left = screen.WorkingArea.Left; prompt.Top = screen.WorkingArea.Top;
            prompt.Show(); prompt.Activate();
            IntPtr handle = new WindowInteropHelper(prompt).Handle;
            Native.Rect bounds; Native.GetWindowRect(handle, out bounds);
            int width = bounds.Right - bounds.Left, height = bounds.Bottom - bounds.Top;
            Native.SetWindowPos(handle, new IntPtr(-1), screen.WorkingArea.Left + (screen.WorkingArea.Width - width) / 2,
                screen.WorkingArea.Top + (screen.WorkingArea.Height - height) / 2, 0, 0, 0x41);
            Native.SetForegroundWindow(handle); UpdateHitArea();
        }
        private void UpdateHitArea()
        {
            if (guard == null || !PromptVisible) return;
            IntPtr handle = new WindowInteropHelper(prompt).Handle;
            Native.Rect bounds;
            if (Native.GetWindowRect(handle, out bounds)) guard.SetHitArea(new InputGuard.HitArea { Bounds = bounds, Window = handle });
        }
        private void HidePrompt()
        {
            guard.SetHitArea(null); entered = "";
            if (prompt != null) prompt.Hide();
            if (shields.Count > 0) shields[0].Activate();
        }
        private void Append(char digit)
        {
            if (checking || attempts.Remaining(DateTime.UtcNow) > 0 || entered.Length >= 12) return;
            entered += digit; RefreshDots();
        }
        private void Backspace()
        {
            if (checking) return;
            if (entered.Length > 0) entered = entered.Substring(0, entered.Length - 1);
            RefreshDots();
        }
        private void RefreshDots() { if (prompt != null) ((TextBlock)prompt.FindName("PinDots")).Text = entered.Length == 0 ? Lang.T("pin_dots") : new string('●', entered.Length); }
        private void SetError(string text) { if (prompt != null) ((TextBlock)prompt.FindName("ErrorText")).Text = text; }
        private async void Submit()
        {
            if (checking || attempts.Remaining(DateTime.UtcNow) > 0 || entered.Length == 0) return;
            checking = true; SetError(Lang.T("checking"));
            string candidate = entered; entered = "";
            try
            {
                bool accepted = await Task.Run(delegate { return pins.Verify(candidate); });
                candidate = null;
                if (!Locked) return;
                if (accepted)
                {
                    attempts.Reset(); SetError(Lang.T("unlocking"));
                    await Task.Delay(250); // Absorb key-up / double-click tails before removing the shields.
                    End(true);
                }
                else
                {
                    attempts.Failed(DateTime.UtcNow); sessions.WrongPin(); RefreshDots(); SetError(Lang.T("pin_wrong"));
                }
            }
            catch { SecureFallback(); SetError(Lang.T("pin_verify_fail")); }
            finally { checking = false; }
        }
        private static bool IsDangerousForeground(uint processId)
        {
            if (processId == 0)
                return false;
            try
            {
                string name = Process.GetProcessById((int)processId).ProcessName;
                if (string.IsNullOrEmpty(name))
                    return false;
                switch (name.ToLowerInvariant())
                {
                    case "taskmgr":
                    case "mmc":
                    case "perfmon":
                    case "resmon":
                    case "procexp":
                    case "procexp64":
                    case "processhacker":
                        return true;
                }
            }
            catch { return false; }
            return false;
        }

        internal void UserWorkstationLock()
        {
            if (!Locked || tearingDown) return;
            Native.LockWorkStation();
        }

        private void SecureFallback()
        {
            if (!Locked || windowsRequested) return;
            if (demo)
            {
                Native.LockWorkStation();
                return;
            }
            windowsRequested = Native.LockWorkStation();
            if (!windowsRequested) { ShowPrompt(); SetError(Lang.T("win_overlay_fail")); }
        }
        private void SessionChanged(object sender, Microsoft.Win32.SessionSwitchEventArgs e)
        {
            panel.Dispatcher.BeginInvoke(new Action(delegate
            {
                if (!Locked) return;
                if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock) systemLocked = true;
                if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock && systemLocked)
                {
                    systemLocked = false;
                    foreignSince = DateTime.MinValue;
                    ShowPrompt();
                    SetError(Lang.T("win_session_resume"));
                }
            }));
        }
        private void DisplayChanged(object sender, EventArgs e)
        {
            panel.Dispatcher.BeginInvoke(new Action(delegate { if (Locked) { if (demo) End(true); else SecureFallback(); } }));
        }
        private void End(bool success)
        {
            if (!Locked) return;
            tearingDown = true; tick.Stop();
            IntPtr panelHandle = new WindowInteropHelper(panel).Handle;
            if (winLockHotkeyRegistered)
            {
                Native.UnregisterHotKey(panelHandle, Native.HotKeyWinLock);
                winLockHotkeyRegistered = false;
            }
            if (guard != null) guard.SetHitArea(null);
            if (prompt != null) { prompt.Close(); prompt = null; }
            if (demoBadge != null) { demoBadge.Close(); demoBadge = null; }
            foreach (Window shield in shields) shield.Close();
            shields.Clear();
            if (guard != null) { guard.Dispose(); guard = null; }
            ProcessGuard.Disarm();
            sessions.EndSession(success);
            entered = ""; Locked = false; tearingDown = false;
            panel.Show(); panel.Activate();
            if (success) report(demo ? Lang.T("status_demo_done") : Lang.T("status_unlocked"));
            if (Unlocked != null) Unlocked();
        }
        public void Dispose()
        {
            Microsoft.Win32.SystemEvents.SessionSwitch -= SessionChanged;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= DisplayChanged;
            if (Locked) { Native.LockWorkStation(); End(false); }
        }
    }
}
