using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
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
                Deadline = o.Deadline.HasValue ? o.Deadline.Value.ToString("d", Loc.Culture) : "",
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

    public static class Ui
    {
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

        public static Border Card(string title, string value, Brush valueBrush = null, string iconKey = null)
        {
            var text = new StackPanel();
            text.Children.Add(new TextBlock { Text = title, Foreground = B("MutedBrush"), FontSize = 12 });
            text.Children.Add(new TextBlock
            {
                Text = value, FontSize = 22, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 4, 0, 0),
                Foreground = valueBrush ?? B("TextBrush")
            });
            var dock = new DockPanel();
            if (iconKey != null)
            {
                var badge = new Border
                {
                    Width = 38, Height = 38, CornerRadius = new CornerRadius(19), Margin = new Thickness(14, 0, 0, 0),
                    Background = B("AccentSoftBrush"), VerticalAlignment = VerticalAlignment.Top,
                    Child = Icon(iconKey, 20, "AccentFgBrush")
                };
                DockPanel.SetDock(badge, Dock.Right);
                dock.Children.Add(badge);
            }
            dock.Children.Add(text);
            return new Border
            {
                Child = dock, Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 12, 12),
                MinWidth = 190, BorderThickness = new Thickness(1), BorderBrush = B("LineBrush"),
                Background = B("SurfaceBrush"), CornerRadius = new CornerRadius(10)
            };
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
