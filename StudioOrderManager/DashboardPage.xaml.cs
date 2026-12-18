using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace SOM
{
    public partial class DashboardPage : UserControl
    {
        DateTime month;   // first day of the month the cards are about
        bool columnsAdded;

        public DashboardPage()
        {
            InitializeComponent();
            month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            BtnToday.Content = Loc.T("Today");

            DgUpcoming.Columns.Add(Ui.Col("Deadline", "Deadline", "DeadlineSort"));
            DgUpcoming.Columns.Add(Ui.Col("Title", "Title", null, 2));
            DgUpcoming.Columns.Add(Ui.Col("Client", "Client", null, 1));
            DgUpcoming.Columns.Add(Ui.Col("Remaining", "Remaining", "RemainingNum", 0, true));
            DgRecent.Columns.Add(Ui.Col("Title", "Title", null, 2));
            DgRecent.Columns.Add(Ui.Col("Client", "Client", null, 1));
            DgRecent.Columns.Add(Ui.Col("Status", "Status"));
            DgRecent.Columns.Add(Ui.Col("Price", "Price", "PriceNum", 0, true));
            columnsAdded = true;
            Ui.PassWheel(DgUpcoming);
            Ui.PassWheel(DgRecent);

            Build();
            Anim.Stagger(Bento, 55, 6);
            Anim.Stagger(Row2, 70, 3);
        }

        static string Cap(string s) { return s.Length == 0 ? s : char.ToUpper(s[0], Loc.Culture) + s.Substring(1); }

        static void Place(Grid g, UIElement el, int col, int row, int rowSpan = 1)
        {
            Grid.SetColumn(el, col);
            Grid.SetRow(el, row);
            if (rowSpan > 1) Grid.SetRowSpan(el, rowSpan);
            g.Children.Add(el);
        }

        void Build()
        {
            if (!columnsAdded) return;
            var today = DateTime.Today;
            var db = Store.Data;
            var paid = Logic.PaidMap();
            int y = month.Year, m = month.Month;
            string monthName = Cap(month.ToString("MMMM yyyy", Loc.Culture));
            TxtMonth.Text = monthName;

            var active = db.Orders.Where(o => Logic.IsActive(o) && Money.Visible(o.Currency)).ToList();
            var codes = Money.Present();
            string main = codes.Contains(Money.Def) ? Money.Def : codes[0];
            Func<string, Totals> mon = c => Logic.TotalsFor(y, m, null, c);
            Func<string, Totals> yr = c => Logic.TotalsFor(y, null, null, c);
            Func<string, Totals> all = c => Logic.TotalsAll(c);
            Func<string, decimal> owed = c => active.Where(o => o.Currency == c)
                .Sum(o => Math.Max(0, o.Price - (paid.ContainsKey(o.Id) ? paid[o.Id] : 0)));

            // ---- big tiles ----
            Bento.Children.Clear();
            var t = mon(main);
            UIElement footer = null;
            if (t.Received > 0)
            {
                double share = (double)Math.Max(0m, Math.Min(1m, t.Expenses / t.Received));
                var cols = new Grid();
                cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(share, GridUnitType.Star) });
                cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - share, GridUnitType.Star) });
                cols.Children.Add(new Border { Background = Brushes.White, CornerRadius = new CornerRadius(4) });
                var track = new Border
                {
                    Height = 8, CornerRadius = new CornerRadius(4), Child = cols, Margin = new Thickness(0, 16, 0, 6),
                    Background = new SolidColorBrush(Color.FromArgb(0x40, 255, 255, 255))
                };
                var cap = Ui.CapLabel(Loc.F("ExpensesShare", Math.Round(share * 100)), new SolidColorBrush(Color.FromArgb(0xC4, 255, 255, 255)));
                var f = new StackPanel();
                f.Children.Add(track);
                f.Children.Add(cap);
                footer = f;
            }
            Place(Bento, Ui.MoneyCard(Loc.F("ProfitFor", monthName), codes, c => mon(c).Profit, false, "blue", true, footer), 0, 0, 3);
            Place(Bento, Ui.MoneyCard(Loc.F("ReceivedFor", monthName), codes, c => mon(c).Received, false, "cyan"), 2, 0);
            Place(Bento, Ui.MoneyCard(Loc.T("Outstanding"), codes, owed, false, "lilac"), 4, 0);
            Place(Bento, Ui.MoneyCard(Loc.T("TotalProfit"), codes, c => all(c).Profit, true), 2, 2);
            Place(Bento, Ui.MoneyCard(Loc.F("YearProfitFor", y.ToString()), codes, c => yr(c).Profit, false, "orange"), 4, 2);

            // ---- heat map of deadlines + counters ----
            Row2.Children.Clear();
            Place(Row2, BuildHeat(active, today), 0, 0);
            Place(Row2, BuildWorkTypes(codes, main, y, m), 2, 0);

            // ---- all currencies at once ----
            if (codes.Count > 1)
            {
                var cols = new List<KeyValuePair<string, Func<string, decimal>>>
                {
                    new KeyValuePair<string, Func<string, decimal>>(Loc.T("ColReceived"), c => mon(c).Received),
                    new KeyValuePair<string, Func<string, decimal>>(Loc.T("ColMonthProfit"), c => mon(c).Profit),
                    new KeyValuePair<string, Func<string, decimal>>(Loc.T("ColOwed"), owed),
                    new KeyValuePair<string, Func<string, decimal>>(Loc.T("ColYearProfit"), c => yr(c).Profit),
                    new KeyValuePair<string, Func<string, decimal>>(Loc.T("ColAllProfit"), c => all(c).Profit)
                };
                CurHost.Content = Ui.CurrencyTable(Loc.T("ByCurrency"), codes, cols);
                CurHost.Visibility = Visibility.Visible;
            }
            else
            {
                CurHost.Content = null;
                CurHost.Visibility = Visibility.Collapsed;
            }

            // ---- tables ----
            DgUpcoming.ItemsSource = active.Where(o => o.Deadline.HasValue)
                .OrderBy(o => o.Deadline.Value).Take(8)
                .Select(o => OrderRow.From(o, paid, today)).ToList();
            DgRecent.ItemsSource = db.Orders.Where(o => Money.Visible(o.Currency)).OrderByDescending(o => o.Created).Take(8)
                .Select(o => OrderRow.From(o, paid, today)).ToList();
        }

        UIElement BuildHeat(List<Order> active, DateTime today)
        {
            int y = month.Year, m = month.Month;
            var byDay = new Dictionary<int, List<Order>>();
            foreach (var o in active)
            {
                if (!o.Deadline.HasValue || o.Deadline.Value.Year != y || o.Deadline.Value.Month != m) continue;
                int d = o.Deadline.Value.Day;
                if (!byDay.ContainsKey(d)) byDay[d] = new List<Order>();
                byDay[d].Add(o);
            }

            var grid = new UniformGrid { Columns = 7, Width = 7 * 38 };
            var names = Loc.Culture.DateTimeFormat.ShortestDayNames;   // Sunday first
            var head = new UniformGrid { Columns = 7, Width = 7 * 38, Margin = new Thickness(0, 0, 0, 4) };
            for (int i = 0; i < 7; i++)
            {
                var cap = Ui.CapLabel(names[(i + 1) % 7]);
                cap.HorizontalAlignment = HorizontalAlignment.Center;
                cap.FontSize = 10;
                head.Children.Add(cap);
            }
            int offset = ((int)month.DayOfWeek + 6) % 7;
            int count = DateTime.DaysInMonth(y, m);
            for (int i = 0; i < offset; i++) grid.Children.Add(new Border { Height = 34 });
            for (int day = 1; day <= count; day++)
            {
                var date = new DateTime(y, m, day);
                List<Order> list;
                byDay.TryGetValue(day, out list);
                int n = list == null ? 0 : list.Count;
                bool overdue = list != null && date < today;
                Brush bg = n == 0 ? Ui.B("Surface2Brush")
                    : overdue ? Ui.B("HeatOverdueBrush")
                    : n == 1 ? Ui.B("Heat1Brush") : n == 2 ? Ui.B("Heat2Brush") : Ui.B("Heat3Brush");
                var cell = new Border
                {
                    Height = 34, Margin = new Thickness(2), CornerRadius = new CornerRadius(8), Background = bg,
                    BorderThickness = new Thickness(1.5), BorderBrush = date == today ? Ui.B("TextBrush") : Brushes.Transparent,
                    Child = new TextBlock
                    {
                        Text = day.ToString(), FontFamily = Ui.Mono, FontSize = 11,
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                        Foreground = n > 0 ? Ui.B("TextBrush") : Ui.B("MutedBrush")
                    }
                };
                if (n > 0) cell.ToolTip = string.Join("\n", list.Select(o => o.Title));
                grid.Children.Add(cell);
            }
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
            left.Children.Add(head);
            left.Children.Add(grid);

            // counters (same figures as before: active / overdue / due soon)
            var today0 = today;
            int overdueCnt = active.Count(o => Logic.StateOf(o, today0) == DeadlineState.Overdue);
            int soonCnt = active.Count(o => { var s = Logic.StateOf(o, today0); return s == DeadlineState.Today || s == DeadlineState.Soon; });
            var stats = new StackPanel { Margin = new Thickness(26, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            stats.Children.Add(Stat(Loc.T("ActiveOrders"), active.Count.ToString(), null));
            stats.Children.Add(Stat(Loc.T("Overdue"), overdueCnt.ToString(), overdueCnt > 0 ? Ui.B("DangerBrush") : null));
            stats.Children.Add(Stat(Loc.T("DueSoon"), soonCnt.ToString(), null));

            var host = new Grid();
            host.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            host.Children.Add(left);
            Grid.SetColumn(stats, 1);
            host.Children.Add(stats);
            return Ui.CardPanel(host, Loc.T("DeadlinesMonth") + " · " + Cap(month.ToString("MMMM", Loc.Culture)));
        }

        static UIElement Stat(string label, string value, Brush brush)
        {
            var p = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            p.Children.Add(Ui.CapLabel(label));
            p.Children.Add(new TextBlock { Text = value, FontSize = 26, FontWeight = FontWeights.Bold, Foreground = brush ?? Ui.B("TextBrush") });
            return p;
        }

        UIElement BuildWorkTypes(List<string> codes, string main, int y, int m)
        {
            var db = Store.Data;
            var groups = db.Entries
                .Where(e => e.Kind != EntryKind.Expense && e.Date.Year == y && e.Date.Month == m && e.Currency == main)
                .GroupBy(e =>
                {
                    var o = Logic.FindOrder(e.OrderId);
                    return (o == null || string.IsNullOrWhiteSpace(o.WorkType)) ? Loc.T("OtherType") : o.WorkType.Trim();
                })
                .Select(g => new KeyValuePair<string, decimal>(g.Key, g.Sum(e => e.Amount)))
                .OrderByDescending(x => x.Value).ToList();

            var content = new StackPanel();
            string title = Loc.T("ByWorkType") + " · " + main;
            decimal total = groups.Sum(x => x.Value);
            if (groups.Count == 0 || total <= 0)
            {
                content.Children.Add(new TextBlock { Text = Loc.T("NoData"), Foreground = Ui.B("MutedBrush"), Margin = new Thickness(0, 8, 0, 0) });
                return Ui.CardPanel(content, title);
            }
            if (groups.Count > 5)
            {
                decimal rest = groups.Skip(4).Sum(x => x.Value);
                groups = groups.Take(4).ToList();
                groups.Add(new KeyValuePair<string, decimal>(Loc.T("OtherType"), rest));
            }
            string[] keys = { "TileBlueBrush", "TileOrangeBrush", "TileYellowBrush", "TileLilacBrush", "TileCyanBrush" };

            var bar = new Grid { Height = 14, Margin = new Thickness(0, 4, 0, 14) };
            for (int i = 0; i < groups.Count; i++)
            {
                bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength((double)groups[i].Value, GridUnitType.Star) });
                var seg = new Border
                {
                    Background = Ui.B(keys[i % keys.Length]), CornerRadius = new CornerRadius(4),
                    Margin = new Thickness(0, 0, i < groups.Count - 1 ? 2 : 0, 0)
                };
                Grid.SetColumn(seg, i);
                bar.Children.Add(seg);
            }
            content.Children.Add(bar);

            for (int i = 0; i < groups.Count; i++)
            {
                var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 90 });
                var dot = new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = Ui.B(keys[i % keys.Length]), Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
                var name = new TextBlock { Text = groups[i].Key, TextTrimming = TextTrimming.CharacterEllipsis };
                Grid.SetColumn(name, 1);
                var pct = new TextBlock { Text = Math.Round(groups[i].Value / total * 100) + "%", FontFamily = Ui.Mono, FontSize = 11, Foreground = Ui.B("MutedBrush"), Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(pct, 2);
                var amount = new TextBlock { Text = Money.Num(groups[i].Value), TextAlignment = TextAlignment.Right };
                Grid.SetColumn(amount, 3);
                row.Children.Add(dot);
                row.Children.Add(name);
                row.Children.Add(pct);
                row.Children.Add(amount);
                content.Children.Add(row);
            }
            return Ui.CardPanel(content, title);
        }

        void Prev_Click(object sender, RoutedEventArgs e) { month = month.AddMonths(-1); Build(); }
        void Next_Click(object sender, RoutedEventArgs e) { month = month.AddMonths(1); Build(); }
        void Today_Click(object sender, RoutedEventArgs e) { month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); Build(); }

        void Grid_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = ((DataGrid)sender).SelectedItem as OrderRow;
            if (row == null) return;
            if (OrderWindow.Edit(Ui.Owner, row.O.Id)) Build();
        }
    }
}
