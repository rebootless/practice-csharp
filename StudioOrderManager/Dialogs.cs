using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace SOM
{
    /// <summary>Small localized dialogs (system MessageBox buttons follow the OS language, not the app language).</summary>
    public static class Dialogs
    {
        static Window Make(Window owner, string title, double width)
        {
            var w = new Window
            {
                Title = title,
                Width = width,
                SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            owner = owner ?? Application.Current.MainWindow;
            if (owner != null && owner.IsVisible) w.Owner = owner;
            else w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Ui.ApplyLang(w);
            w.Style = (Style)Application.Current.FindResource("AppWindow");
            return w;
        }

        static Button Btn(string text, bool isDefault, bool isCancel, RoutedEventHandler click)
        {
            var b = new Button { Content = text, MinWidth = 84, IsDefault = isDefault, IsCancel = isCancel, Margin = new Thickness(8, 0, 0, 0) };
            b.Style = (Style)Application.Current.FindResource(isDefault ? "BtnPrimary" : "Btn");
            b.Margin = new Thickness(8, 0, 0, 0);
            b.Click += click;
            return b;
        }

        public static bool Confirm(Window owner, string message)
        {
            var w = Make(owner, "SOM - Studio Order Manager", 420);
            var root = new StackPanel { Margin = new Thickness(16) };
            root.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            row.Children.Add(Btn(Loc.T("Yes"), false, false, (s, e) => { w.DialogResult = true; }));
            row.Children.Add(Btn(Loc.T("No"), true, true, (s, e) => { w.DialogResult = false; }));
            root.Children.Add(row);
            w.Content = root;
            return w.ShowDialog() == true;
        }

        public static void Info(Window owner, string message)
        {
            var w = Make(owner, "SOM - Studio Order Manager", 420);
            var root = new StackPanel { Margin = new Thickness(16) };
            root.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            row.Children.Add(Btn("OK", true, true, (s, e) => { w.DialogResult = true; }));
            root.Children.Add(row);
            w.Content = root;
            w.ShowDialog();
        }

        /// <summary>Returns the entered text, or null if cancelled / empty.</summary>
        public static string Input(Window owner, string title, string label, string initial)
        {
            var w = Make(owner, title, 380);
            var root = new StackPanel { Margin = new Thickness(16) };
            root.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 4) });
            var tb = new TextBox { Text = initial ?? "" };
            root.Children.Add(tb);
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            row.Children.Add(Btn("OK", true, false, (s, e) => { w.DialogResult = true; }));
            row.Children.Add(Btn(Loc.T("Cancel"), false, true, (s, e) => { w.DialogResult = false; }));
            root.Children.Add(row);
            w.Content = root;
            w.Loaded += (s, e) => { tb.Focus(); tb.SelectAll(); };
            if (w.ShowDialog() != true) return null;
            string text = tb.Text.Trim();
            return text.Length == 0 ? null : text;
        }
    }
}
