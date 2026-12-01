using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace AcikKilit
{
    internal sealed class LanguagePicker
    {
        private readonly Button trigger;
        private readonly TextBlock label;
        private readonly Popup popup;
        private readonly StackPanel list;
        private bool sync;

        internal LanguagePicker(Window window)
        {
            trigger = (Button)window.FindName("LanguageButton");
            label = (TextBlock)window.FindName("LanguageLabel");
            popup = (Popup)window.FindName("LanguagePopup");
            list = (StackPanel)window.FindName("LanguageList");
            popup.PlacementTarget = (UIElement)window.FindName("LanguageHost") ?? trigger;
            trigger.Click += delegate { popup.IsOpen = !popup.IsOpen; };
            foreach (Lang.Option option in Lang.Options)
            {
                var row = new Button
                {
                    Tag = option,
                    Content = option.NativeName,
                    Cursor = System.Windows.Input.Cursors.Hand,
                    FontSize = 12,
                    Padding = new Thickness(12, 9, 12, 9),
                    Margin = new Thickness(2),
                    BorderThickness = new Thickness(0),
                    Background = Brushes.Transparent,
                    HorizontalContentAlignment = HorizontalAlignment.Left
                };
                row.Click += delegate
                {
                    if (sync) return;
                    popup.IsOpen = false;
                    Lang.Set(((Lang.Option)((Button)row).Tag).Code);
                };
                list.Children.Add(row);
            }
            Refresh();
        }

        internal void Refresh()
        {
            sync = true;
            Lang.Option current = null;
            foreach (Lang.Option option in Lang.Options)
                if (option.Code == Lang.Code) { current = option; break; }
            if (current != null) label.Text = current.NativeName;
            foreach (Button row in list.Children)
            {
                var option = row.Tag as Lang.Option;
                bool selected = option != null && option.Code == Lang.Code;
                row.Background = selected ? new SolidColorBrush(Color.FromRgb(235, 243, 255)) : Brushes.Transparent;
                row.Foreground = selected ? new SolidColorBrush(Color.FromRgb(32, 117, 207)) : new SolidColorBrush(Color.FromRgb(32, 50, 74));
                row.FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal;
            }
            sync = false;
        }
    }
}