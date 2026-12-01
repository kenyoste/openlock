using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace OpenLock
{
    internal static class AppAssets
    {
        private const string LogoFile = "logo.png";
        private const string LogoResource = "Assets.logo.png";
        private const string AssetsFolder = "Assets";

        private static System.Windows.Media.ImageSource logoImage;

        internal static System.Windows.Media.ImageSource LogoImage
        {
            get
            {
                if (logoImage == null)
                    logoImage = LoadLogoImage();
                return logoImage;
            }
        }

        internal static void ApplyMainLogo(Window window)
        {
            ApplyWindowIcon(window);
            var image = window.FindName("AppLogo") as System.Windows.Controls.Image;
            if (image != null && LogoImage != null)
                image.Source = LogoImage;
        }

        internal static void ApplyWindowIcon(Window window)
        {
            if (window == null)
                return;
            ImageSource icon = LoadWindowIcon();
            if (icon != null)
                window.Icon = icon;
        }

        private static ImageSource LoadWindowIcon()
        {
            string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AssetsFolder, "app.ico");
            if (!File.Exists(icoPath))
            {
                string embeddedIco = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AssetsFolder, "app.ico");
                EnsureIcoOnDisk();
                icoPath = embeddedIco;
            }
            if (File.Exists(icoPath))
            {
                try
                {
                    using (var fs = new FileStream(icoPath, FileMode.Open, FileAccess.Read))
                    {
                        var decoder = IconBitmapDecoder.Create(
                            fs,
                            BitmapCreateOptions.None,
                            BitmapCacheOption.OnLoad);
                        if (decoder.Frames.Count > 0)
                        {
                            var best = decoder.Frames[0];
                            for (int i = 1; i < decoder.Frames.Count; i++)
                            {
                                if (decoder.Frames[i].PixelWidth > best.PixelWidth)
                                    best = decoder.Frames[i];
                            }
                            best.Freeze();
                            return best;
                        }
                    }
                }
                catch { }
            }
            return LogoImage;
        }

        private static void EnsureIcoOnDisk()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AssetsFolder);
            string icoPath = Path.Combine(dir, "app.ico");
            if (File.Exists(icoPath))
                return;
            // app.ico is copied next to exe at build time; at runtime use embedded exe icon path
        }

        internal static void ApplyPromptLogo(Window prompt)
        {
            var image = prompt.FindName("PromptLogo") as System.Windows.Controls.Image;
            if (image != null && LogoImage != null)
                image.Source = LogoImage;
        }

        internal static Icon LoadTrayIcon()
        {
            string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AssetsFolder, "app.ico");
            if (File.Exists(icoPath))
            {
                using (var stream = new FileStream(icoPath, FileMode.Open, FileAccess.Read))
                    return new Icon(stream);
            }
            string exe = Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(exe))
            {
                var icon = Icon.ExtractAssociatedIcon(exe);
                if (icon != null)
                    return icon;
            }
            return SystemIcons.Shield;
        }

        private static System.Windows.Media.ImageSource LoadLogoImage()
        {
            string path = EnsureLogoOnDisk();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;
            try
            {
                using (var source = new Bitmap(path))
                using (Bitmap square = LogoSquare.FitSquare(source, 256))
                {
                    if (square == null)
                        return null;
                    using (var stream = new MemoryStream())
                    {
                        square.Save(stream, ImageFormat.Png);
                        stream.Position = 0;
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.StreamSource = stream;
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                        bmp.EndInit();
                        bmp.Freeze();
                        return bmp;
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        private static string EnsureLogoOnDisk()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AssetsFolder);
            string path = Path.Combine(dir, LogoFile);
            if (File.Exists(path))
                return path;

            Directory.CreateDirectory(dir);
            using (Stream embedded = Assembly.GetExecutingAssembly().GetManifestResourceStream(LogoResource))
            {
                if (embedded == null)
                    return null;
                using (var disk = File.Create(path))
                    embedded.CopyTo(disk);
            }
            return path;
        }
    }
}