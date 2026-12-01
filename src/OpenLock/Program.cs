using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("OpenLock")]
[assembly: AssemblyDescription("Live screen PIN guard for Windows")]
[assembly: AssemblyVersion("1.0.2.0")]

namespace OpenLock
{
    internal static class Ui
    {
        internal static Window Load(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) return (Window)XamlReader.Load(stream);
        }
    }
    internal static class Program
    {
        [STAThread]
        internal static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--guard") { ProcessGuard.RunGuard(args); return; }
            Lang.Init(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "lang.txt"));
            if (!BrandTypography.EnsureReady())
            {
                MessageBox.Show(
                    "Space Grotesk fontu yüklenemedi.\r\nKlasörde Assets\\Fonts\\SpaceGrotesk-Regular.ttf olmalıdır.",
                    "OpenLock", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            bool created;
            using (var single = new Mutex(true, "Local\\OpenLock.Desktop.v1", out created))
            {
                if (!created) { MessageBox.Show(Lang.T("already_running"), Lang.T("window_title")); return; }
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                MainPanel controller = null;
                app.DispatcherUnhandledException += delegate(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                {
                    if (controller != null && controller.IsLocked) Native.LockWorkStation();
                    MessageBox.Show(Lang.T("error_unexpected") + e.Exception.Message, Lang.T("window_title"));
                    e.Handled = true; app.Shutdown(1);
                };
                try
                {
                    controller = new MainPanel(forSplashEntrance: true);
                    Splash.PlayEntrance(controller.Window);
                    app.Run(controller.Window);
                }
                catch (IOException)
                {
                    MessageBox.Show(Lang.T("pin_store_fail"), Lang.T("window_title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                catch (Exception ex) { MessageBox.Show(Lang.T("error_start") + ex.Message, Lang.T("window_title")); }
                finally { if (controller != null) controller.Dispose(); }
            }
        }
    }
    internal sealed class MainPanel : IDisposable
    {
        internal Window Window { get; private set; }
        private readonly PinStore pins;
        private readonly AttemptGate attempts;
        private readonly SessionLog sessions;
        private readonly Locker locker;
        private readonly Forms.NotifyIcon tray;
        private readonly System.Windows.Threading.DispatcherTimer powerTimer;
        private readonly Forms.ToolStripMenuItem trayOpen, trayLock, trayExit;
        private LanguagePicker languagePicker;
        private bool exiting, countdown, changingPin;
        private HwndSource source;
        internal bool IsLocked { get { return locker != null && locker.Locked; } }
        internal MainPanel(bool forSplashEntrance = false)
        {
            string dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            ClearStaleLockFlag(dataDir);
            pins = new PinStore(Path.Combine(dataDir, "pin.dat"));
            attempts = new AttemptGate(Path.Combine(dataDir, "attempts.dat"));
            sessions = new SessionLog(Path.Combine(dataDir, "sessions.dat"));
            Window = Ui.Load("Main.xaml");
            AppAssets.ApplyMainLogo(Window);
            BrandTypography.ApplyApplication(Window);
            Window.Opacity = 0;
            locker = new Locker(Window, pins, attempts, sessions, Status);
            locker.Unlocked += delegate { RefreshActivityLog(); };
            Lang.Changed += OnLanguageChanged;
            ((Border)Window.FindName("DragArea")).MouseLeftButtonDown += delegate(object sender, System.Windows.Input.MouseButtonEventArgs e)
            { if (e.OriginalSource is TextBlock || e.OriginalSource is Border) Window.DragMove(); };
            Button("LockButton").Click += delegate { Begin(false); };
            Button("DemoButton").Click += delegate { Begin(true); };
            Button("WindowsButton").Click += delegate
            {
                ApplyPower();
                Status(Native.LockWorkStation() ? Lang.T("win_lock_ok") : Lang.T("win_lock_fail"));
            };
            Button("MinimizeButton").Click += delegate { Window.WindowState = WindowState.Minimized; };
            Button("CloseButton").Click += delegate { Exit(); };
            Button("ChangePinButton").Click += ChangePin;
            var author = (TextBlock)Window.FindName("AuthorLink");
            if (author != null)
            {
                author.MouseLeftButtonUp += delegate
                {
                    try { Process.Start(new ProcessStartInfo("https://kenyoste.com") { UseShellExecute = true }); }
                    catch { }
                };
            }
            ((CheckBox)Window.FindName("AwakeCheck")).Checked += delegate { ApplyPower(); };
            ((CheckBox)Window.FindName("AwakeCheck")).Unchecked += delegate { ApplyPower(); };
            Window.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                if (exiting) return;
                e.Cancel = true;
                if (IsLocked) Native.LockWorkStation(); else Exit();
            };
            tray = new Forms.NotifyIcon { Text = Lang.T("window_title"), Visible = true, Icon = AppAssets.LoadTrayIcon() };
            var menu = new Forms.ContextMenuStrip();
            trayOpen = new Forms.ToolStripMenuItem(Lang.T("tray_open"), null, delegate { ShowPanel(); });
            trayLock = new Forms.ToolStripMenuItem(Lang.T("tray_lock"), null, delegate { Begin(false); });
            trayExit = new Forms.ToolStripMenuItem(Lang.T("tray_exit"), null, delegate { Exit(); });
            menu.Items.Add(trayOpen); menu.Items.Add(trayLock); menu.Items.Add(trayExit);
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowPanel(); };
            Window.SourceInitialized += delegate
            {
                source = HwndSource.FromHwnd(new WindowInteropHelper(Window).Handle); source.AddHook(Messages);
                if (!Native.RegisterHotKey(source.Handle, 1, 0x4003, 0x4C)) Status(Lang.T("hotkey_busy"));
            };
            powerTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            powerTimer.Tick += delegate { ApplyPower(); }; powerTimer.Start();
            ApplyPower();
            SetupLanguage();
            RefreshScreenText();
            RefreshPinSetupState();
            RefreshActivityLog();
            if (!forSplashEntrance)
            {
                Window.Opacity = 1;
            }
        }
        private void RefreshActivityLog()
        {
            var block = (TextBlock)Window.FindName("ActivityLogText");
            if (block != null) block.Text = sessions.BuildDisplayText();
        }
        private static void ClearStaleLockFlag(string dataDir)
        {
            string flag = Path.Combine(dataDir, "lock.active");
            if (!File.Exists(flag))
                return;
            try { File.Delete(flag); }
            catch { }
        }

        private Button Button(string name) { return (Button)Window.FindName(name); }
        private void Status(string text) { ((TextBlock)Window.FindName("StatusText")).Text = text; }
        private void SetupLanguage()
        {
            languagePicker = new LanguagePicker(Window);
            ApplyLanguage();
        }
        private void OnLanguageChanged()
        {
            Window.Dispatcher.BeginInvoke(new Action(ApplyLanguage));
        }
        private void ApplyLanguage()
        {
            Lang.ApplyMain(Window);
            if (languagePicker != null) languagePicker.Refresh();
            if (tray != null) tray.Text = Lang.T("window_title");
            if (trayOpen != null) trayOpen.Text = Lang.T("tray_open");
            if (trayLock != null) trayLock.Text = Lang.T("tray_lock");
            if (trayExit != null) trayExit.Text = Lang.T("tray_exit");
            RefreshScreenText();
            RefreshPinSetupState();
            if (locker != null) locker.RefreshLanguage();
            RefreshActivityLog();
        }
        private void RefreshPinSetupState()
        {
            bool setup = !pins.IsConfigured;
            var banner = (Border)Window.FindName("DefaultPinBanner");
            var hint = (TextBlock)Window.FindName("DefaultPinHint");
            var expander = (Expander)Window.FindName("PinExpander");
            if (banner != null)
            {
                banner.Visibility = setup ? Visibility.Visible : Visibility.Collapsed;
                var text = (TextBlock)Window.FindName("DefaultPinBannerText");
                if (text != null) text.Text = Lang.T("pin_setup_banner");
            }
            if (hint != null)
            {
                hint.Visibility = setup ? Visibility.Visible : Visibility.Collapsed;
                hint.Text = Lang.T("pin_setup_hint");
            }
            if (expander != null && setup) expander.IsExpanded = true;
            var currentLabel = (TextBlock)Window.FindName("CurrentPinLabel");
            var current = (PasswordBox)Window.FindName("CurrentPin");
            if (currentLabel != null) currentLabel.Visibility = setup ? Visibility.Collapsed : Visibility.Visible;
            if (current != null)
            {
                current.Visibility = setup ? Visibility.Collapsed : Visibility.Visible;
                if (setup) current.Clear();
            }
            var changeBtn = Button("ChangePinButton");
            if (changeBtn != null) changeBtn.Content = Lang.T(setup ? "btn_set_pin" : "btn_change_pin");
            var pinStatus = (TextBlock)Window.FindName("PinStatus");
            if (pinStatus != null)
                pinStatus.Text = Lang.T(setup ? "pin_status_setup" : "pin_status_default");
            if (setup && !IsLocked && !countdown)
                Status(Lang.T("pin_required_short"));
            ApplyLockAvailability(pins.IsConfigured);
        }
        private void ApplyLockAvailability(bool canLock)
        {
            Button("LockButton").IsEnabled = canLock;
            Button("DemoButton").IsEnabled = canLock;
            var winBtn = Button("WindowsButton");
            if (winBtn != null) winBtn.IsEnabled = canLock;
            if (trayLock != null) trayLock.Enabled = canLock;
        }
        private void RefreshScreenText()
        {
            string screens = Lang.Code == "tr" ? " ekran · v1.0.2" : Lang.Code == "en" ? " screens · v1.0.2" : " · v1.0.2";
            ((TextBlock)Window.FindName("ScreenText")).Text = Forms.Screen.AllScreens.Length + screens;
        }
        private IntPtr Messages(IntPtr window, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == 0x312)
            {
                int id = w.ToInt32();
                if (id == 1) { handled = true; Begin(false); }
                else if (id == Native.HotKeyWinLock) { handled = true; locker.UserWorkstationLock(); }
            }
            return IntPtr.Zero;
        }
        private void ShowPanel()
        {
            if (IsLocked) return;
            Window.Show();
            Window.WindowState = WindowState.Normal;
            Window.Activate();
        }
        private async void Begin(bool trial)
        {
            if (IsLocked || changingPin) return;
            if (!pins.IsConfigured)
            {
                RefreshPinSetupState();
                return;
            }
            if (countdown) { countdown = false; return; }
            countdown = true;
            Button("DemoButton").IsEnabled = false; Button("WindowsButton").IsEnabled = false;
            for (int i = 3; i > 0 && countdown; i--)
            {
                Button("LockButton").Content = Lang.F("cancel_lock", i);
                Status(trial ? Lang.T("status_trial_prep") : Lang.T("status_lock_prep"));
                await Task.Delay(1000);
            }
            bool start = countdown && !exiting;
            countdown = false;
            Button("LockButton").Content = Lang.T("lock");
            Button("DemoButton").IsEnabled = true; Button("WindowsButton").IsEnabled = true;
            if (start) await locker.Start(trial); else Status(Lang.T("status_cancelled"));
        }
        private void ApplyPower()
        {
            bool awake = ((CheckBox)Window.FindName("AwakeCheck")).IsChecked == true;
            if (Native.SetThreadExecutionState(Native.Continuous | (awake ? Native.SystemRequired | Native.DisplayRequired : 0)) == 0)
                Status(Lang.T("status_awake_fail"));
        }
        private async void ChangePin(object sender, RoutedEventArgs e)
        {
            if (countdown || IsLocked || changingPin) return;
            var status = (TextBlock)Window.FindName("PinStatus");
            var current = (PasswordBox)Window.FindName("CurrentPin");
            var next = (PasswordBox)Window.FindName("NewPin");
            var repeat = (PasswordBox)Window.FindName("RepeatPin");
            if (attempts.Remaining(DateTime.UtcNow) > 0) { status.Text = Lang.F("pin_wait", attempts.Remaining(DateTime.UtcNow)); return; }
            bool setup = !pins.IsConfigured;
            if (!setup && !PinStore.IsValid(current.Password)) { status.Text = Lang.T("pin_wrong_current"); return; }
            if (!PinStore.IsValid(next.Password) || next.Password != repeat.Password) { status.Text = Lang.T("pin_mismatch"); return; }
            changingPin = true; Button("ChangePinButton").IsEnabled = false;
            string oldPin = setup ? null : current.Password, newPin = next.Password;
            current.Clear(); next.Clear(); repeat.Clear();
            try
            {
                if (!setup)
                {
                    bool correct = await Task.Run(delegate { return pins.Verify(oldPin); });
                    if (!correct) { attempts.Failed(DateTime.UtcNow); status.Text = Lang.T("pin_wrong_current"); return; }
                    await Task.Run(delegate { pins.Change(newPin); });
                }
                else
                    await Task.Run(delegate { pins.Create(newPin); });
                attempts.Reset(); status.Text = Lang.T("pin_saved");
                RefreshPinSetupState();
                Status(Lang.T("status_ready"));
            }
            catch { status.Text = Lang.T("pin_save_fail"); }
            finally { oldPin = newPin = null; changingPin = false; Button("ChangePinButton").IsEnabled = true; }
        }
        private void Exit()
        {
            if (IsLocked) return;
            exiting = true; countdown = false; Window.Close(); Application.Current.Shutdown();
        }
        public void Dispose()
        {
            powerTimer.Stop();
            locker.Dispose();
            if (source != null) Native.UnregisterHotKey(source.Handle, 1);
            tray.Visible = false; tray.Dispose();
            Native.SetThreadExecutionState(Native.Continuous);
        }
    }
}
