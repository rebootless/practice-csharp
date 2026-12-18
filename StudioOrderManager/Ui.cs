using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SOM
{
    /// <summary>Combo box item.</summary>
    public class Opt
    {
        public string Text { get; set; }
        public object Value { get; set; }
        public Opt(string text, object value) { Text = text; Value = value; }
        public override string ToString() { return Text; }
    }

    /// <summary>Flat view of an order for grids.</summary>
    public class OrderRow
    {
        public Order O { get; set; }
        public string Title { get; set; }
        public string Client { get; set; }
        public string WorkType { get; set; }
        public string Deadline { get; set; }
        public DateTime DeadlineSort { get; set; }
        public string Status { get; set; }
        public string StatusCode { get; set; }
        public string Price { get; set; }
        public decimal PriceNum { get; set; }
        public string Paid { get; set; }
        public string Remaining { get; set; }
        public decimal RemainingNum { get; set; }
        public string State { get; set; }

        public static OrderRow From(Order o, Dictionary<string, decimal> paidMap, DateTime today)
        {
            decimal paid;
            paidMap.TryGetValue(o.Id, out paid);
            decimal rem = o.Price - paid;
            return new OrderRow
            {
                O = o,
                Title = o.Title,
                Client = Logic.ClientName(o.ClientId),
                WorkType = o.WorkType,
                Deadline = Loc.Date(o.Deadline),
                DeadlineSort = o.Deadline ?? DateTime.MaxValue,
                Status = Loc.Status(o.Status),
                StatusCode = o.Status.ToString(),
                Price = Money.Fmt(o.Price, o.Currency),
                PriceNum = o.Price,
                Paid = Money.Fmt(paid, o.Currency),
                Remaining = Money.Fmt(rem, o.Currency),
                RemainingNum = rem,
                State = Logic.StateOf(o, today).ToString()
            };
        }
    }

    /// <summary>Upper-cases text for small caption labels (table headers); other content passes through.</summary>
    public class UpperConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var s = value as string;
            return s == null ? value : s.ToUpper(Loc.Culture);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value;
        }
    }

    public static class Ui
    {
        // ---------- rounded corners for controls that have none (DataGrid): attached clip ----------

        public static readonly DependencyProperty RoundProperty =
            DependencyProperty.RegisterAttached("Round", typeof(double), typeof(Ui), new PropertyMetadata(0.0, OnRoundChanged));

        public static double GetRound(DependencyObject d) { return (double)d.GetValue(RoundProperty); }
        public static void SetRound(DependencyObject d, double value) { d.SetValue(RoundProperty, value); }

        static void OnRoundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var fe = d as FrameworkElement;
            if (fe == null) return;
            fe.SizeChanged -= RoundSizeChanged;
            if ((double)e.NewValue > 0) { fe.SizeChanged += RoundSizeChanged; ApplyRound(fe); }
            else fe.Clip = null;
        }

        static void RoundSizeChanged(object sender, SizeChangedEventArgs e) { ApplyRound((FrameworkElement)sender); }

        static void ApplyRound(FrameworkElement fe)
        {
            double r = GetRound(fe);
            if (r <= 0 || fe.ActualWidth <= 0 || fe.ActualHeight <= 0) { fe.Clip = null; return; }
            fe.Clip = new RectangleGeometry(new Rect(0, 0, fe.ActualWidth, fe.ActualHeight), r, r);
        }

        public static Window Owner { get { return MainWindow.Instance; } }

        public static void ApplyLang(FrameworkElement el)
        {
            el.Language = XmlLanguage.GetLanguage(Loc.Culture.IetfLanguageTag);
        }

        public static DataGridTextColumn Col(string headerKey, string path, string sortPath = null, double starWidth = 0, bool right = false)
        {
            var c = new DataGridTextColumn
            {
                Header = Loc.T(headerKey),
                Binding = new Binding(path) { Mode = BindingMode.OneWay },
                Width = starWidth > 0 ? new DataGridLength(starWidth, DataGridLengthUnitType.Star) : DataGridLength.Auto
            };
            if (sortPath != null) c.SortMemberPath = sortPath;
            if (right)
            {
                var st = new Style(typeof(TextBlock));
                st.Setters.Add(new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right));
                c.ElementStyle = st;
            }
            return c;
        }

        public static void AddOrderColumns(DataGrid dg, bool withClient)
        {
            dg.Columns.Add(Col("Title", "Title", null, 2));
            if (withClient) dg.Columns.Add(Col("Client", "Client", null, 1.2));
            dg.Columns.Add(Col("WorkType", "WorkType", null, 1));
            dg.Columns.Add(Col("Deadline", "Deadline", "DeadlineSort"));
            dg.Columns.Add(StatusCol());
            dg.Columns.Add(Col("Price", "Price", "PriceNum", 0, true));
            dg.Columns.Add(Col("Paid", "Paid", null, 0, true));
            dg.Columns.Add(Col("Remaining", "Remaining", "RemainingNum", 0, true));
        }

        public static Brush B(string key) { return Theme.B(key); }

        /// <summary>Material icon (24x24 path) as a Path; fill follows the given brush resource (default: text colour).</summary>
        public static System.Windows.Shapes.Path Icon(string key, double size = 18, string brushKey = "TextBrush")
        {
            var p = new System.Windows.Shapes.Path
            {
                Data = Theme.G(key),
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center
            };
            p.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, brushKey);
            return p;
        }

        /// <summary>Version as shown everywhere: always four numbers, e.g. 1.0.1.0</summary>
        public static string Version
        {
            get { return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(4); }
        }

        public static DataGridTemplateColumn StatusCol()
        {
            return new DataGridTemplateColumn
            {
                Header = Loc.T("Status"),
                CellTemplate = (DataTemplate)Application.Current.FindResource("StatusChipTemplate"),
                SortMemberPath = "Status",
                Width = DataGridLength.Auto
            };
        }

        // ---------- cards ----------

        static Brush Frozen(byte a, byte r, byte g, byte bl)
        {
            var br = new SolidColorBrush(Color.FromArgb(a, r, g, bl));
            br.Freeze();
            return br;
        }

        static readonly Brush InkMain = Frozen(255, 0x0E, 0x0E, 0x10);
        static readonly Brush InkSub = Frozen(0xC8, 0x0E, 0x0E, 0x10);
        static readonly Brush WhiteMain = Frozen(255, 255, 255, 255);
        static readonly Brush WhiteSub = Frozen(0xD0, 255, 255, 255);

        class TilePalette
        {
            public Brush Bg, Main, Sub, Line;
        }

        /// <summary>tile: "blue", "cyan", "lilac", "orange" (bright tiles) or null (plain surface card).</summary>
        static TilePalette Palette(string tile)
        {
            switch (tile)
            {
                case "blue": return new TilePalette { Bg = B("TileBlueBrush"), Main = WhiteMain, Sub = WhiteSub, Line = Brushes.Transparent };
                case "cyan": return new TilePalette { Bg = B("TileCyanBrush"), Main = InkMain, Sub = InkSub, Line = Brushes.Transparent };
                case "lilac": return new TilePalette { Bg = B("TileLilacBrush"), Main = InkMain, Sub = InkSub, Line = Brushes.Transparent };
                case "orange": return new TilePalette { Bg = B("TileOrangeBrush"), Main = InkMain, Sub = InkSub, Line = Brushes.Transparent };
                default: return new TilePalette { Bg = B("SurfaceBrush"), Main = B("TextBrush"), Sub = B("MutedBrush"), Line = B("LineBrush") };
            }
        }

        // ---------- order colour & status badge ----------

        public static bool TryColor(string hex, out Color c)
        {
            c = Colors.Transparent;
            if (string.IsNullOrEmpty(hex)) return false;
            string h = hex.Trim().TrimStart('#');
            if (h.Length == 3) h = "" + h[0] + h[0] + h[1] + h[1] + h[2] + h[2];
            int v;
            if (h.Length != 6 || !int.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return false;
            c = Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);
            return true;
        }

        public static string ToHex(Color c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }

        /// <summary>Transparent badge: just 1-3 red exclamation marks: 3 = overdue, 2 = due today, 1 = due soon. Null when no urgency.</summary>
        public static UIElement UrgencyBadge(DeadlineState st, double size)
        {
            int n = st == DeadlineState.Overdue ? 3 : st == DeadlineState.Today ? 2 : st == DeadlineState.Soon ? 1 : 0;
            return n == 0 ? null : UrgencyBadge(n, size);
        }

        /// <summary>Small muted flag: a deadline with no urgency yet.</summary>
        public static UIElement Flag(double size)
        {
            var canvas = new Canvas { Width = 24, Height = 24 };
            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M6,3 L6,21 M6,4.5 L18.5,4.5 L15,9.5 L18.5,14.5 L6,14.5"), Stroke = B("MutedBrush"), StrokeThickness = 2.2,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
            });
            return new Viewbox { Width = size, Height = size, Child = canvas, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        }

        public static UIElement UrgencyBadge(int n, double size)
        {
            double[] xs = n == 1 ? new[] { 12.0 } : n == 2 ? new[] { 8.2, 15.8 } : new[] { 5.5, 12.0, 18.5 };
            var canvas = new Canvas { Width = 24, Height = 24 };
            var data = new System.Text.StringBuilder();
            foreach (double x in xs)
                data.AppendFormat(CultureInfo.InvariantCulture, "M{0},3.5 L{0},14.5 M{0},19.6 L{0},19.7 ", x);
            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(data.ToString()), Stroke = B("DangerBrush"), StrokeThickness = n == 3 ? 2.6 : 3,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            });
            return new Viewbox { Width = size, Height = size, Child = canvas, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        }

        public static Brush Solid(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

        public static Color Darken(Color c, double k)
        {
            return Color.FromRgb((byte)(c.R * (1 - k)), (byte)(c.G * (1 - k)), (byte)(c.B * (1 - k)));
        }

        /// <summary>Ink or white, whichever contrasts more with the solid background.</summary>
        public static Brush BestFg(Brush bg)
        {
            var sb = bg as SolidColorBrush;
            if (sb == null) return B("TextBrush");
            var c = sb.Color;
            Func<double, double> lin = x => x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
            double l = 0.2126 * lin(c.R / 255.0) + 0.7152 * lin(c.G / 255.0) + 0.0722 * lin(c.B / 255.0);
            return 1.05 / (l + 0.05) > (l + 0.05) / 0.055 ? Brushes.White : B("TileInkBrush");
        }

        /// <summary>Round status symbol: check = finished, timer = in progress, cross = not started, dash = cancelled.</summary>
        public static UIElement StatusBadge(WorkPhase p, double size)
        {
            Brush fill; string data;
            switch (p)
            {
                case WorkPhase.Finished: fill = B("PhaseGreenBrush"); data = "M6.5,12.5 L10.5,16.5 L17.5,8"; break;
                case WorkPhase.InProgress: fill = B("PhaseYellowBrush"); data = "M12,6.5 L12,12 L15.5,14.2"; break;
                case WorkPhase.NotStarted: fill = B("PhaseRedBrush"); data = "M8.2,8.2 L15.8,15.8 M15.8,8.2 L8.2,15.8"; break;
                default: fill = B("PhaseGreyBrush"); data = "M7.5,12 L16.5,12"; break;
            }
            var canvas = new Canvas { Width = 24, Height = 24 };
            canvas.Children.Add(new System.Windows.Shapes.Ellipse { Width = 24, Height = 24, Fill = fill });
            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(data), Stroke = BestFg(fill), StrokeThickness = 2.3,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
            });
            return new Viewbox { Width = size, Height = size, Child = canvas, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        }

        public static FontFamily Mono { get { return (FontFamily)Application.Current.FindResource("MonoFont"); } }

        /// <summary>Small monospace caption in capitals.</summary>
        public static TextBlock CapLabel(string text, Brush fg = null)
        {
            return new TextBlock
            {
                Text = (text ?? "").ToUpper(Loc.Culture),
                FontFamily = Mono,
                FontSize = 11,
                Foreground = fg ?? B("MutedBrush"),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
        }

        /// <summary>Plain rounded card around any content (charts, heat map, small tables).</summary>
        public static Border CardPanel(UIElement child, string title = null, double padding = 18)
        {
            var host = new DockPanel();
            if (title != null)
            {
                var cap = CapLabel(title);
                cap.Margin = new Thickness(0, 0, 0, 12);
                DockPanel.SetDock(cap, Dock.Top);
                host.Children.Add(cap);
            }
            host.Children.Add(child);
            return new Border
            {
                Child = host, Padding = new Thickness(padding), CornerRadius = new CornerRadius(16),
                Background = B("SurfaceBrush"), BorderBrush = B("LineBrush"), BorderThickness = new Thickness(1)
            };
        }

        static Border TileShell(string title, UIElement body, TilePalette p, string iconKey)
        {
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var cap = CapLabel(title, p.Sub);
            grid.Children.Add(cap);
            if (iconKey != null)
            {
                var ico = Icon(iconKey, 20, "AccentFgBrush");
                ico.HorizontalAlignment = HorizontalAlignment.Right;
                ico.VerticalAlignment = VerticalAlignment.Top;
                grid.Children.Add(ico);
            }
            var bodyHost = new Grid { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 14, 0, 0) };
            bodyHost.Children.Add(body);
            Grid.SetRow(bodyHost, 1);
            grid.Children.Add(bodyHost);
            return new Border
            {
                Child = grid, Padding = new Thickness(20, 18, 20, 18), CornerRadius = new CornerRadius(18),
                Background = p.Bg, BorderBrush = p.Line, BorderThickness = new Thickness(1),
                MinWidth = 200, MinHeight = 128
            };
        }

        /// <summary>Card with one value (a count or any text).</summary>
        public static Border Card(string title, string value, Brush valueBrush = null, string iconKey = null, string tile = null)
        {
            var p = Palette(tile);
            var tb = new TextBlock
            {
                Text = value, FontSize = 28, FontWeight = FontWeights.Bold,
                Foreground = valueBrush != null && tile == null ? valueBrush : p.Main
            };
            return TileShell(title, tb, p, iconKey);
        }

        /// <summary>
        /// Money card for several currencies: the main currency (default one, else the first) is big, up to two more are
        /// shown as small lines, the rest as "+N more"; hovering shows every currency.
        /// colorBySign: green/red for profit values on plain cards.
        /// </summary>
        public static Border MoneyCard(string title, IList<string> codes, Func<string, decimal> f, bool colorBySign = false, string tile = null, bool hero = false, UIElement footer = null)
        {
            var p = Palette(tile);
            string main = codes.Contains(Money.Def) ? Money.Def : codes[0];
            decimal mv = f(main);
            Brush big = p.Main;
            if (colorBySign && tile == null)
            {
                var vals = codes.Select(f).ToList();
                big = Ui.ProfitBrush(vals);
            }
            var stack = new StackPanel();
            var line = new TextBlock { FontWeight = FontWeights.Bold, Foreground = big, TextTrimming = TextTrimming.CharacterEllipsis };
            line.Inlines.Add(new Run(Money.Num(mv)) { FontSize = hero ? 46 : 28 });
            line.Inlines.Add(new Run(" " + main) { FontSize = hero ? 18 : 13, FontWeight = FontWeights.Normal, Foreground = p.Sub });
            stack.Children.Add(line);

            var others = codes.Where(c => c != main).ToList();
            for (int i = 0; i < others.Count && i < 2; i++)
                stack.Children.Add(new TextBlock { Text = Money.Fmt(f(others[i]), others[i]), FontSize = hero ? 15 : 13, Foreground = p.Sub, Margin = new Thickness(0, 3, 0, 0) });
            if (others.Count > 2)
                stack.Children.Add(new TextBlock { Text = Loc.F("MoreCurrencies", others.Count - 2), FontSize = 12, Foreground = p.Sub, Margin = new Thickness(0, 3, 0, 0) });

            if (footer != null) stack.Children.Add(footer);
            var card = TileShell(title, stack, p, null);
            if (hero) { card.MinHeight = 230; card.Padding = new Thickness(26, 22, 26, 22); }
            if (codes.Count > 1)
                card.ToolTip = string.Join("\n", codes.Select(c => Money.Fmt(f(c), c)));
            return card;
        }

        /// <summary>"By currency": one row per currency, one column per measure (the full picture when many currencies are shown).</summary>
        public static Border CurrencyTable(string title, IList<string> codes, IList<KeyValuePair<string, Func<string, decimal>>> columns)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 56 });
            foreach (var c in columns) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 90 });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < columns.Count; i++)
            {
                var h = CapLabel(columns[i].Key);
                h.HorizontalAlignment = HorizontalAlignment.Right;
                h.Margin = new Thickness(0, 0, 0, 8);
                Grid.SetColumn(h, i + 1);
                g.Children.Add(h);
            }
            for (int r = 0; r < codes.Count; r++)
            {
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var code = new TextBlock { Text = codes[r], FontFamily = Mono, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 5, 14, 5), Foreground = B("TextBrush") };
                Grid.SetRow(code, r + 1);
                g.Children.Add(code);
                for (int i = 0; i < columns.Count; i++)
                {
                    decimal v = columns[i].Value(codes[r]);
                    var t = new TextBlock
                    {
                        Text = Money.Num(v), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 5, 0, 5),
                        Foreground = B("TextBrush")
                    };
                    Grid.SetRow(t, r + 1);
                    Grid.SetColumn(t, i + 1);
                    g.Children.Add(t);
                }
            }
            return CardPanel(g, title);
        }

        public static Brush ProfitBrush(decimal v)
        {
            return B(v < 0 ? "DangerBrush" : "SuccessBrush");
        }

        /// <summary>Several currencies: red if all negative, green if none negative, neutral if mixed.</summary>
        public static Brush ProfitBrush(IEnumerable<decimal> values)
        {
            var l = values.ToList();
            if (l.Count > 0 && l.All(v => v < 0)) return B("DangerBrush");
            if (l.Count > 0 && l.All(v => v >= 0)) return B("SuccessBrush");
            return B("TextBrush");
        }

        public static void OpenFile(string path)
        {
            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Dialogs.Info(Owner, ex.Message);
            }
        }

        public static void OpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            url = url.Trim();
            if (url.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) url = "http://" + url;
            OpenFile(url);
        }

        public static void ShowInFolder(string path)
        {
            try
            {
                if (File.Exists(path)) Process.Start("explorer.exe", "/select,\"" + path + "\"");
                else Process.Start("explorer.exe", "\"" + Path.GetDirectoryName(path) + "\"");
            }
            catch (Exception ex)
            {
                Dialogs.Info(Owner, ex.Message);
            }
        }

        static readonly string[] ImageExt = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".ico" };

        public static bool IsImage(string fileName)
        {
            string ext = Path.GetExtension(fileName ?? "").ToLowerInvariant();
            return Array.IndexOf(ImageExt, ext) >= 0;
        }

        /// <summary>Loads a small preview without keeping the file locked. Returns null on failure.</summary>
        public static ImageSource Thumb(string path, int width)
        {
            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.DecodePixelWidth = width;
                bi.UriSource = new Uri(path, UriKind.Absolute);
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
            catch
            {
                return null;
            }
        }

        public static bool SaveCsv(Window owner, string defaultName, IEnumerable<string> header, IEnumerable<IEnumerable<string>> rows)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                FileName = defaultName,
                DefaultExt = ".csv",
                Filter = "CSV (*.csv)|*.csv"
            };
            if (dlg.ShowDialog(owner) != true) return false;
            try
            {
                Csv.Write(dlg.FileName, header, rows);
                return true;
            }
            catch (Exception ex)
            {
                Dialogs.Info(owner, ex.Message);
                return false;
            }
        }

        /// <summary>A DataGrid inside a ScrollViewer swallows the mouse wheel; pass it on to the parent.</summary>
        public static void PassWheel(DataGrid dg)
        {
            dg.PreviewMouseWheel += (s, e) =>
            {
                e.Handled = true;
                var parent = ((FrameworkElement)s).Parent as UIElement;
                if (parent == null) return;
                var ev = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
                {
                    RoutedEvent = UIElement.MouseWheelEvent,
                    Source = s
                };
                parent.RaiseEvent(ev);
            };
        }
    }
}
