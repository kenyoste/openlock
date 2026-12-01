using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace OpenLock
{
    internal static class Splash
    {
        private static double Clamp(double x) { return Math.Max(0, Math.Min(1, x)); }
        private static double Phase(double t, double a, double b) { return Clamp((t - a) / (b - a)); }
        private static double Ease(double x) { return x * x * (3 - 2 * x); }
        private static double Out(double x) { return 1 - Math.Pow(1 - x, 3); }
        private static T Part<T>(Window w, string name) where T : class
        {
            T item = w.FindName(name) as T;
            if (item == null) throw new InvalidOperationException("Missing splash element: " + name);
            return item;
        }

        internal static void PlayEntrance(Window main)
        {
            Window splash = null;
            EventHandler render = null;
            DispatcherTimer watchdog = null;
            DispatcherFrame frame = new DispatcherFrame();
            FrameworkElement chrome = main.FindName("MainChrome") as FrameworkElement;
            Transform originalTransform = chrome == null ? null : chrome.RenderTransform;
            Effect originalEffect = chrome == null ? null : chrome.Effect;
            Point originalOrigin = chrome == null ? new Point() : chrome.RenderTransformOrigin;
            bool originalHit = main.IsHitTestVisible;
            bool mainClosed = false;
            EventHandler closed = delegate { mainClosed = true; frame.Continue = false; };
            main.Closed += closed;
            ScaleTransform panelScale = null;
            BlurEffect blur = null;
            try
            {
                var screen = Forms.Screen.PrimaryScreen.WorkingArea;
                if (main.Width <= 0) main.Width = 570;
                if (main.Height <= 0) main.Height = 780;
                main.WindowStartupLocation = WindowStartupLocation.Manual;
                main.Left = screen.Left + (screen.Width - main.Width) / 2;
                main.Top = screen.Top + (screen.Height - main.Height) / 2;

                main.Opacity = 0;
                main.IsHitTestVisible = false;
                if (!main.IsVisible) main.Show();
                main.UpdateLayout();

                splash = Ui.Load("SplashView.xaml");
                BrandTypography.ApplySplashBrand(splash);
                splash.WindowStartupLocation = WindowStartupLocation.Manual;
                splash.Left = screen.Left;
                splash.Top = screen.Top;
                splash.Width = screen.Width;
                splash.Height = screen.Height;

                var art = Part<FrameworkElement>(splash, "LockArt");
                var shackle = Part<FrameworkElement>(splash, "Shackle");
                var brand = Part<FrameworkElement>(splash, "Brand");
                var key = Part<FrameworkElement>(splash, "Keyhole");
                var check = Part<FrameworkElement>(splash, "Check");
                var halo = Part<FrameworkElement>(splash, "Halo");
                var r1 = Part<FrameworkElement>(splash, "Ring1");
                var r2 = Part<FrameworkElement>(splash, "Ring2");
                var artScale = new ScaleTransform(1, 1);
                art.RenderTransform = artScale;
                var shackleMove = new TranslateTransform(0, -38);
                var shackleRotate = new RotateTransform(-12, 78, 179);
                var shackleGroup = new TransformGroup();
                shackleGroup.Children.Add(shackleRotate);
                shackleGroup.Children.Add(shackleMove);
                shackle.RenderTransform = shackleGroup;
                var s1 = new ScaleTransform(0.8, 0.8);
                r1.RenderTransform = s1;
                var s2 = new ScaleTransform(0.8, 0.8);
                r2.RenderTransform = s2;
                panelScale = new ScaleTransform(0.88, 0.88);
                blur = new BlurEffect { Radius = 12, RenderingBias = RenderingBias.Performance };
                if (chrome != null)
                {
                    chrome.RenderTransformOrigin = new Point(0.5, 0.5);
                    chrome.RenderTransform = panelScale;
                    chrome.Effect = blur;
                }

                splash.Show();
                var clock = Stopwatch.StartNew();
                render = delegate
                {
                    try
                    {
                        double t = clock.Elapsed.TotalMilliseconds;
                        double close = Ease(Phase(t, 350, 920));
                        shackleRotate.Angle = -12 * (1 - close);
                        shackleMove.Y = -38 * (1 - close);
                        double impact = Phase(t, 920, 1100);
                        double bounce = t >= 920 && t < 1100 ? 0.035 * Math.Sin(impact * Math.PI * 2) * (1 - impact) : 0;
                        double exit = Ease(Phase(t, 1650, 2250));
                        artScale.ScaleX = artScale.ScaleY = (1 - bounce) * (1 - 0.45 * exit);
                        art.Opacity = 1 - exit;
                        brand.Opacity = 1 - Ease(Phase(t, 1450, 2000));
                        double confirm = Ease(Phase(t, 1120, 1420));
                        key.Opacity = 1 - confirm;
                        check.Opacity = confirm;
                        double h = Phase(t, 920, 1800);
                        halo.Opacity = t < 920 ? 0 : Math.Sin(Math.PI * h) * 0.9;
                        Pulse(t, 940, 1800, r1, s1);
                        Pulse(t, 1090, 2000, r2, s2);
                        double reveal = Out(Phase(t, 1850, 2700));
                        if (panelScale != null)
                        {
                            panelScale.ScaleX = panelScale.ScaleY = 0.88 + 0.12 * reveal;
                        }
                        if (blur != null) blur.Radius = 12 * (1 - reveal);
                        main.Opacity = reveal;
                        splash.Opacity = 1 - Ease(Phase(t, 1850, 2650));
                        if (t >= 2800) frame.Continue = false;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(ex);
                        frame.Continue = false;
                    }
                };
                CompositionTarget.Rendering += render;
                watchdog = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromSeconds(5) };
                watchdog.Tick += delegate { frame.Continue = false; };
                watchdog.Start();
                Dispatcher.PushFrame(frame);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }
            finally
            {
                if (render != null) CompositionTarget.Rendering -= render;
                if (watchdog != null) watchdog.Stop();
                main.Closed -= closed;
                if (!mainClosed)
                {
                    if (chrome != null)
                    {
                        chrome.RenderTransform = originalTransform;
                        chrome.RenderTransformOrigin = originalOrigin;
                        chrome.Effect = originalEffect;
                    }
                    main.Opacity = 1;
                    main.IsHitTestVisible = originalHit;
                }
                if (splash != null && splash.IsVisible) splash.Close();
                splash = null;
                if (!mainClosed) main.Activate();
            }
        }

        private static void Pulse(double t, double a, double b, FrameworkElement ring, ScaleTransform scale)
        {
            double p = Phase(t, a, b);
            scale.ScaleX = scale.ScaleY = 0.65 + 1.25 * Out(p);
            ring.Opacity = t < a || t >= b ? 0 : 0.8 * (1 - p) * Math.Min(1, p * 12);
        }
    }
}