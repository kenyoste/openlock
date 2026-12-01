using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace OpenLock
{
    internal static class BrandTypography
    {
        internal const string FamilyName = "Space Grotesk";
        private const string RegularFile = "SpaceGrotesk-Regular.ttf";
        private const string BoldFile = "SpaceGrotesk-Bold.ttf";
        private const string AssetsFolder = "Assets";
        private const string FontsFolder = "Fonts";
        private const string EmbeddedRegular = "Assets.Fonts.SpaceGrotesk-Regular.ttf";
        private const string EmbeddedBold = "Assets.Fonts.SpaceGrotesk-Bold.ttf";

        private static FontFamily family;
        private static string fontsDir;
        private static bool ready;
        private static string verifiedFamilyName;

        internal static bool IsReady { get { return ready; } }
        internal static string VerifiedFamilyName { get { return verifiedFamilyName ?? string.Empty; } }

        internal static bool UsesSynthesizedBold
        {
            get
            {
                if (string.IsNullOrEmpty(fontsDir))
                    return true;
                return !File.Exists(Path.Combine(fontsDir, BoldFile));
            }
        }

        internal static FontFamily SpaceGrotesk
        {
            get
            {
                EnsureReady();
                return family;
            }
        }

        internal static bool EnsureReady()
        {
            if (ready)
                return true;
            family = Resolve();
            ready = family != null;
            return ready;
        }

        internal static void WarmUp()
        {
            EnsureReady();
        }

        private static FontFamily Resolve()
        {
            try
            {
                fontsDir = EnsureFontsOnDisk();
                if (string.IsNullOrEmpty(fontsDir) || !Directory.Exists(fontsDir))
                    return null;

                var folderUri = new Uri(fontsDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar, UriKind.Absolute);

                foreach (FontFamily candidate in Fonts.GetFontFamilies(folderUri))
                {
                    if (!FamilyNameMatch(candidate))
                        continue;
                    if (ResolvesGlyphs(candidate, FontWeights.Normal, out verifiedFamilyName))
                        return candidate;
                }

                var direct = new FontFamily(folderUri, "./#" + FamilyName);
                if (ResolvesGlyphs(direct, FontWeights.Normal, out verifiedFamilyName))
                    return direct;

                var fileUri = new FontFamily(folderUri, "./" + RegularFile + "#" + FamilyName);
                if (ResolvesGlyphs(fileUri, FontWeights.Normal, out verifiedFamilyName))
                    return fileUri;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("BrandTypography: " + ex.Message);
            }
            return null;
        }

        private static bool FamilyNameMatch(FontFamily candidate)
        {
            string source = candidate.Source ?? string.Empty;
            string name = candidate.ToString() ?? string.Empty;
            return source.IndexOf(FamilyName, StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf(FamilyName, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string EnsureFontsOnDisk()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string folder = Path.Combine(baseDir, AssetsFolder, FontsFolder);
            Directory.CreateDirectory(folder);
            Extract(EmbeddedRegular, Path.Combine(folder, RegularFile));
            Extract(EmbeddedBold, Path.Combine(folder, BoldFile));
            if (!File.Exists(Path.Combine(folder, RegularFile)))
                return null;
            return folder;
        }

        private static void Extract(string resource, string path)
        {
            if (File.Exists(path))
                return;
            using (Stream embedded = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
            {
                if (embedded == null)
                    return;
                using (var disk = File.Create(path))
                    embedded.CopyTo(disk);
            }
        }

        private static bool ResolvesGlyphs(FontFamily candidate, FontWeight weight, out string displayName)
        {
            displayName = null;
            try
            {
                var typeface = new Typeface(candidate, FontStyles.Normal, weight, FontStretches.Normal);
                GlyphTypeface glyph;
                if (!typeface.TryGetGlyphTypeface(out glyph))
                    return false;

                foreach (var pair in glyph.FamilyNames)
                {
                    if (pair.Key != null && pair.Key.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                    {
                        displayName = pair.Value;
                        break;
                    }
                }
                if (displayName == null)
                {
                    foreach (var pair in glyph.FamilyNames)
                    {
                        displayName = pair.Value;
                        break;
                    }
                }

                if (displayName == null || displayName.IndexOf("Space", StringComparison.OrdinalIgnoreCase) < 0)
                    return false;

                string source = candidate.Source ?? string.Empty;
                return source.IndexOf("segoe", StringComparison.OrdinalIgnoreCase) < 0
                    && source.IndexOf("arial", StringComparison.OrdinalIgnoreCase) < 0;
            }
            catch
            {
                return false;
            }
        }

        internal static bool VerifyForDiagnostics()
        {
            if (!EnsureReady() || family == null)
                return false;

            string name400;
            if (!ResolvesGlyphs(family, FontWeights.Normal, out name400))
                return false;

            string name700;
            if (!ResolvesGlyphs(family, FontWeights.Bold, out name700))
                return false;

            var boldFace = new Typeface(family, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            GlyphTypeface boldGlyph;
            if (!boldFace.TryGetGlyphTypeface(out boldGlyph))
                return false;

            if (!UsesSynthesizedBold)
            {
                string uri = boldGlyph.FontUri != null ? boldGlyph.FontUri.ToString() : string.Empty;
                if (uri.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }
            return true;
        }

        internal static void ApplySplashBrand(Window splash)
        {
            if (!EnsureReady())
                return;
            ApplyApplication(splash);
            SetBrand(splash.FindName("BrandOpen") as TextBlock, FontWeights.Bold);
            SetBrand(splash.FindName("BrandLock") as TextBlock, FontWeights.Bold);
            SetBrand(splash.FindName("BrandSlogan") as TextBlock, FontWeights.Normal);
        }

        internal static void ApplyApplication(Window window)
        {
            if (!EnsureReady() || window == null)
                return;
            window.FontFamily = family;
            window.FontWeight = FontWeights.Normal;
            window.FontStyle = FontStyles.Normal;
            ApplyRecursive(window);
        }

        private static void ApplyRecursive(DependencyObject node)
        {
            if (node == null)
                return;

            var text = node as TextBlock;
            if (text != null && !IsReservedFont(text.FontFamily))
            {
                text.FontFamily = family;
                if (text.FontWeight == FontWeights.SemiBold)
                    text.FontWeight = FontWeights.Bold;
            }

            var password = node as PasswordBox;
            if (password != null)
            {
                password.FontFamily = family;
                password.FontWeight = FontWeights.Normal;
            }

            var button = node as ButtonBase;
            if (button != null)
            {
                button.FontFamily = family;
                if (button.FontWeight == FontWeights.SemiBold)
                    button.FontWeight = FontWeights.Bold;
            }

            var check = node as CheckBox;
            if (check != null)
            {
                check.FontFamily = family;
                check.FontWeight = FontWeights.Normal;
            }

            var expander = node as Expander;
            if (expander != null)
            {
                expander.FontFamily = family;
                expander.FontWeight = FontWeights.Normal;
            }

            var label = node as Label;
            if (label != null && !IsReservedFont(label.FontFamily))
            {
                label.FontFamily = family;
            }

            int count = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < count; i++)
                ApplyRecursive(VisualTreeHelper.GetChild(node, i));
        }

        private static bool IsReservedFont(FontFamily current)
        {
            if (current == null)
                return false;
            string source = current.Source ?? string.Empty;
            return source.IndexOf("Segoe MDL2", StringComparison.OrdinalIgnoreCase) >= 0
                || source.IndexOf("Consolas", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void SetBrand(TextBlock block, FontWeight weight)
        {
            if (block == null || family == null)
                return;
            block.FontFamily = family;
            block.FontWeight = weight;
            block.FontStyle = FontStyles.Normal;
        }
    }
}