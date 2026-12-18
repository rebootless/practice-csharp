using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SOM
{
    /// <summary>Order colour chooser: fixed pastel swatches plus a custom RGB mixer. Hex is "#RRGGBB" or null (default).</summary>
    public class ColorPicker : UserControl
    {
        public static readonly string[] Pastels =
        {
            "#FFC9D6", "#FFD3B6", "#FFE9A8", "#D4EFAE", "#B8EBCB", "#B5EDE4",
            "#BFE3FA", "#C7D2FE", "#DCCBFA", "#F3C8F0", "#E5D5C5", "#D9DEE6"
        };

        public event EventHandler Changed;

        string hex;
        bool syncing;
        readonly WrapPanel swatches = new WrapPanel();
        readonly StackPanel custom = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 8, 0, 0) };
        readonly Slider[] sl = new Slider[3];
        readonly TextBlock[] lb = new TextBlock[3];
        readonly TextBox tbHex = new TextBox { Width = 96, Margin = new Thickness(0, 6, 8, 0), MaxLength = 7 };
        readonly Border preview = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 6, 0, 0), BorderThickness = new Thickness(1) };
        readonly Button toggle = new Button { Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        Border none;

        public string Hex
        {
            get { return hex; }
            set { SetHex(value, false); }
        }

        public ColorPicker()
        {
            var root = new StackPanel();
            Content = root;

            none = Swatch(null, Res("Surface2Brush"));
            none.Child = new TextBlock { Text = "\u00D7", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = Res("MutedBrush"), FontSize = 15 };
            swatches.Children.Add(none);
            foreach (var p in Pastels)
            {
                Color c; Ui.TryColor(p, out c);
                swatches.Children.Add(Swatch(p, Ui.Solid(c)));
            }
            root.Children.Add(swatches);

            toggle.Style = (Style)FindResource("Btn");
            toggle.Content = Loc.T("ColorCustom");
            toggle.Click += (s, e) => custom.Visibility = custom.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            root.Children.Add(toggle);

            string[] names = { "R", "G", "B" };
            for (int i = 0; i < 3; i++)
            {
                var row = new Grid { Margin = new Thickness(0, 2, 0, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
                var n = new TextBlock { Text = names[i], Foreground = Res("MutedBrush"), FontFamily = Ui.Mono, VerticalAlignment = VerticalAlignment.Center };
                sl[i] = new Slider { Style = (Style)FindResource("RgbSlider") };
                Grid.SetColumn(sl[i], 1);
                lb[i] = new TextBlock { Foreground = Res("TextBrush"), FontFamily = Ui.Mono, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(lb[i], 2);
                sl[i].ValueChanged += Slider_Changed;
                row.Children.Add(n); row.Children.Add(sl[i]); row.Children.Add(lb[i]);
                custom.Children.Add(row);
            }
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            line.Children.Add(tbHex);
            line.Children.Add(preview);
            custom.Children.Add(line);
            root.Children.Add(custom);

            tbHex.LostFocus += (s, e) => ApplyHexBox();
            tbHex.KeyDown += (s, e) => { if (e.Key == Key.Enter) { ApplyHexBox(); e.Handled = true; } };
            SetHex(null, false);
        }

        static Brush Res(string key) { return Ui.B(key); }

        Border Swatch(string value, Brush fill)
        {
            var b = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = fill, Margin = new Thickness(0, 0, 8, 8),
                BorderThickness = new Thickness(2), Cursor = Cursors.Hand, Tag = value,
                ToolTip = value ?? Loc.T("ColorDefault")
            };
            b.MouseLeftButtonUp += (s, e) => SetHex((string)((Border)s).Tag, true);
            return b;
        }

        void Slider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (syncing) return;
            SetHex(Ui.ToHex(Color.FromRgb((byte)sl[0].Value, (byte)sl[1].Value, (byte)sl[2].Value)), true);
        }

        void ApplyHexBox()
        {
            Color c;
            if (Ui.TryColor(tbHex.Text, out c)) SetHex(Ui.ToHex(c), true);
            else tbHex.Text = hex ?? "";
        }

        void SetHex(string value, bool raise)
        {
            Color c;
            hex = Ui.TryColor(value, out c) ? Ui.ToHex(c) : null;
            syncing = true;
            Color shown = hex != null ? c : Colors.Transparent;
            if (hex != null)
            {
                sl[0].Value = c.R; sl[1].Value = c.G; sl[2].Value = c.B;
                if (!tbHex.IsKeyboardFocused) tbHex.Text = hex;
            }
            else if (!tbHex.IsKeyboardFocused) tbHex.Text = "";
            for (int i = 0; i < 3; i++) lb[i].Text = ((int)sl[i].Value).ToString();
            Color cur = hex != null ? c : Color.FromRgb((byte)sl[0].Value, (byte)sl[1].Value, (byte)sl[2].Value);
            sl[0].Background = Grad(Color.FromRgb(0, cur.G, cur.B), Color.FromRgb(255, cur.G, cur.B));
            sl[1].Background = Grad(Color.FromRgb(cur.R, 0, cur.B), Color.FromRgb(cur.R, 255, cur.B));
            sl[2].Background = Grad(Color.FromRgb(cur.R, cur.G, 0), Color.FromRgb(cur.R, cur.G, 255));
            preview.Background = hex != null ? Ui.Solid(shown) : Res("Surface2Brush");
            preview.BorderBrush = Res("LineBrush");
            foreach (Border b in swatches.Children)
            {
                bool sel = (hex == null && b.Tag == null) || (hex != null && b.Tag != null && string.Equals((string)b.Tag, hex, StringComparison.OrdinalIgnoreCase));
                b.BorderBrush = sel ? Res("TextBrush") : Res("LineBrush");
            }
            syncing = false;
            if (raise && Changed != null) Changed(this, EventArgs.Empty);
        }

        static Brush Grad(Color a, Color b)
        {
            var g = new LinearGradientBrush(a, b, 0);
            g.Freeze();
            return g;
        }
    }
}
