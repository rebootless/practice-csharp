using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SOM
{
    /// <summary>
    /// Month calendar: orders are bars from work start to work end (red = not started, yellow = in progress,
    /// green = finished), deadlines and free notes are chips inside the day. Click an empty place in a day to add a note.
    /// </summary>
    public partial class CalendarPage : UserControl
    {
        const int MaxLanes = 4;      // bars shown per week row
        const double NumberH = 36;   // room for the day number
        const double LaneH = 21;

        DateTime month;   // first day of the shown month

        class BarItem
        {
            public Order O;
            public DateTime From, To;
            public int Si, Ei, Lane;
            public bool Left, Right;
        }

        public CalendarPage(string noteId = null)
        {
            InitializeComponent();
            BtnToday.Content = Loc.T("Today");
            TxtAttention.Text = Loc.T("NeedsAttention");
            TxtHint.Text = Loc.T("NotesHint");
            BuildLegend();

            var names = Loc.Culture.DateTimeFormat.AbbreviatedDayNames;   // Sunday first
            for (int i = 0; i < 7; i++)
            {
                var cap = Ui.CapLabel(names[(i + 1) % 7]);
                cap.HorizontalAlignment = HorizontalAlignment.Center;
                cap.Margin = new Thickness(0, 12, 0, 10);
                DayNames.Children.Add(cap);
            }

            DgAttention.Columns.Add(Ui.Col("Deadline", "Deadline", "DeadlineSort"));
            DgAttention.Columns.Add(Ui.Col("Title", "Title", null, 1));
            DgAttention.Columns.Add(Ui.Col("Client", "Client", null, 1));

            var note = noteId == null ? null : Store.Data.Notes.FirstOrDefault(n => n.Id == noteId);
            var start = note != null ? note.Date : DateTime.Today;
            month = new DateTime(start.Year, start.Month, 1);
            Build(true);
        }

        // ---------- legend ----------

        void BuildLegend()
        {
            Legend.Children.Add(LegendBadge(WorkPhase.NotStarted, Loc.T("Phase_NotStarted")));
            Legend.Children.Add(LegendBadge(WorkPhase.InProgress, Loc.T("Phase_InProgress")));
            Legend.Children.Add(LegendBadge(WorkPhase.Finished, Loc.T("Phase_Finished")));
            Legend.Children.Add(LegendBadge(WorkPhase.Cancelled, Loc.T("Phase_Cancelled")));
            Legend.Children.Add(LegendUrgency(3, Loc.T("Overdue")));
            Legend.Children.Add(LegendUrgency(2, Loc.T("DueToday")));
            Legend.Children.Add(LegendUrgency(1, Loc.F("DueWithin", Store.Data.Settings.ReminderDays)));
        }

        static UIElement LegendBadge(WorkPhase ph, string text)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 16, 2) };
            p.Children.Add(Ui.StatusBadge(ph, 16));
            p.Children.Add(new TextBlock { Text = text, Margin = new Thickness(6, 0, 0, 0), FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
            return p;
        }

        static UIElement LegendUrgency(int n, string text)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 16, 2) };
            p.Children.Add(Ui.UrgencyBadge(n, 18));
            p.Children.Add(new TextBlock { Text = text, Margin = new Thickness(6, 0, 0, 0), FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
            return p;
        }

        static UIElement LegendItem(Brush color, string text, double radius)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 16, 2) };
            p.Children.Add(new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(radius), Background = color, BorderBrush = Ui.B("LineBrush"), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center });
            p.Children.Add(new TextBlock { Text = text, Margin = new Thickness(6, 0, 0, 0), FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
            return p;
        }

        // ---------- month ----------

        void Build(bool animate)
        {
            var today = DateTime.Today;
            string title = month.ToString("MMMM yyyy", Loc.Culture);
            TxtMonth.Text = char.ToUpper(title[0], Loc.Culture) + title.Substring(1);

            Weeks.Children.Clear();
            int offset = ((int)month.DayOfWeek + 6) % 7;   // Monday first
            int count = DateTime.DaysInMonth(month.Year, month.Month);
            int weeks = (offset + count + 6) / 7;
            var first = month.AddDays(-offset);
            var orders = Store.Data.Orders.ToList();
            for (int w = 0; w < weeks; w++)
                Weeks.Children.Add(BuildWeek(first.AddDays(w * 7), orders, today, w == weeks - 1));

            var paid = Logic.PaidMap();
            DgAttention.ItemsSource = Store.Data.Orders
                .Where(o => Money.Visible(o.Currency))
                .Where(o => { var s = Logic.StateOf(o, today); return s == DeadlineState.Overdue || s == DeadlineState.Today || s == DeadlineState.Soon; })
                .OrderBy(o => o.Deadline.Value)
                .Select(o => OrderRow.From(o, paid, today)).ToList();

            if (animate) Anim.Stagger(Weeks, 40, 5);
        }

        UIElement BuildWeek(DateTime start, List<Order> orders, DateTime today, bool last)
        {
            var end = start.AddDays(6);

            // ---- order bars (start..end), packed into lanes ----
            var items = new List<BarItem>();
            foreach (var o in orders)
            {
                DateTime a, b;
                if (!Logic.SpanOf(o, out a, out b)) continue;
                if (b < start || a > end) continue;
                items.Add(new BarItem
                {
                    O = o, From = a, To = b,
                    Si = Math.Max(0, (a - start).Days), Ei = Math.Min(6, (b - start).Days),
                    Left = a < start, Right = b > end
                });
            }
            items = items.OrderBy(x => x.Si).ThenByDescending(x => x.Ei - x.Si).ThenBy(x => x.O.Title).ToList();
            var laneEnd = new List<int>();
            var hidden = new int[7];
            foreach (var it in items)
            {
                int lane = laneEnd.FindIndex(e => e < it.Si);
                if (lane < 0) { laneEnd.Add(it.Ei); lane = laneEnd.Count - 1; }
                else laneEnd[lane] = it.Ei;
                it.Lane = lane;
                if (lane >= MaxLanes)
                    for (int d = it.Si; d <= it.Ei; d++) hidden[d]++;
            }
            int lanesUsed = Math.Min(MaxLanes, laneEnd.Count);
            bool anyHidden = hidden.Any(h => h > 0);
            double barsH = NumberH + lanesUsed * LaneH + (anyHidden ? 16 : 0) + (lanesUsed > 0 ? 4 : 0);

            // cell layout: day number + deadline marker (top), bars (middle), one note line (fixed at the bottom)
            double height = Math.Max(100, barsH + 28);

            var week = new Grid { Height = height };
            for (int i = 0; i < 7; i++) week.ColumnDefinitions.Add(new ColumnDefinition());

            // ---- day cells ----
            for (int i = 0; i < 7; i++)
            {
                var date = start.AddDays(i);
                bool inMonth = date.Month == month.Month && date.Year == month.Year;
                var captured = date;

                var cell = new Grid { Background = Brushes.Transparent };
                var hover = new Border { Background = Ui.B("Surface2Brush"), Opacity = 0, IsHitTestVisible = false };
                cell.Children.Add(hover);
                cell.MouseEnter += (s, e) => Anim.Fade(hover, 0.8);
                cell.MouseLeave += (s, e) => Anim.Fade(hover, 0);
                cell.MouseLeftButtonUp += (s, e) => { if (NoteWindow.New(Ui.Owner, captured)) Build(false); };

                UIElement num;
                if (date == today)
                    num = new Border
                    {
                        Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = Ui.B("AccentBrush"),
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 5, 0, 0),
                        IsHitTestVisible = false,
                        Child = new TextBlock { Text = date.Day.ToString(), Foreground = Ui.B("AccentTextBrush"), FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    };
                else
                    num = new TextBlock
                    {
                        Text = date.Day.ToString(), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(0, 9, 0, 0), IsHitTestVisible = false,
                        Foreground = inMonth ? Ui.B("TextBrush") : Ui.B("MutedBrush"), Opacity = inMonth ? 1 : 0.45
                    };
                cell.Children.Add(num);

                if (hidden[i] > 0)
                    cell.Children.Add(new TextBlock
                    {
                        Text = "+" + hidden[i], Foreground = Ui.B("MutedBrush"), FontSize = 11.5, Height = 16, IsHitTestVisible = false,
                        VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(8, barsH - 16, 0, 0)
                    });

                var dls = orders.Where(x => x.Deadline.HasValue && x.Deadline.Value.Date == date).OrderBy(x => x.Title).ToList();
                if (dls.Count > 0) cell.Children.Add(DeadlineMarker(dls, today));
                var note = Logic.NotesOn(date).FirstOrDefault();
                if (note != null) cell.Children.Add(NoteLine(note));

                var frame = new Border
                {
                    BorderBrush = Ui.B("LineBrush"), BorderThickness = new Thickness(0, 0, i < 6 ? 1 : 0, last ? 0 : 1), Child = cell,
                    Background = Brushes.Transparent
                };
                Grid.SetColumn(frame, i);
                week.Children.Add(frame);
            }

            // ---- bars on top of the cells ----
            foreach (var it in items)
            {
                if (it.Lane >= MaxLanes) continue;
                var o = it.O;
                var phase = Logic.PhaseOf(o);
                Color baseColor;
                bool hasColor = Ui.TryColor(o.Color, out baseColor);   // no colour chosen = neutral bar
                Brush fill = hasColor ? Ui.Solid(baseColor) : Ui.B("ChipNeutralBgBrush");
                Brush fg = hasColor ? Ui.BestFg(fill) : Ui.B("TextBrush");
                var label = new TextBlock
                {
                    Text = o.Title, Foreground = fg, FontSize = 11.5, FontWeight = FontWeights.SemiBold,
                    TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 4, 0)
                };
                var dock = new DockPanel { LastChildFill = true };
                if (!it.Right)
                {
                    var badge = Ui.StatusBadge(phase, 15);
                    ((FrameworkElement)badge).Margin = new Thickness(2, 0, 5, 0);
                    DockPanel.SetDock(badge, Dock.Right);
                    dock.Children.Add(badge);
                }
                dock.Children.Add(label);
                var bar = new Border
                {
                    Child = dock, Background = fill, BorderBrush = hasColor ? Ui.Solid(Ui.Darken(baseColor, 0.14)) : Ui.B("LineBrush"), BorderThickness = new Thickness(1),
                    Height = LaneH - 4, VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(it.Left ? 0 : 6, NumberH + it.Lane * LaneH, it.Right ? 0 : 6, 0),
                    CornerRadius = new CornerRadius(it.Left ? 0 : 8, it.Right ? 0 : 8, it.Right ? 0 : 8, it.Left ? 0 : 8),
                    Cursor = Cursors.Hand,
                    ToolTip = BarTip(o, it.From, it.To)
                };
                Grid.SetColumn(bar, it.Si);
                Grid.SetColumnSpan(bar, it.Ei - it.Si + 1);
                string id = o.Id;
                bar.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (OrderWindow.Edit(Ui.Owner, id)) Build(false); };
                week.Children.Add(bar);
            }
            return week;
        }

        static string BarTip(Order o, DateTime from, DateTime to)
        {
            string client = Logic.ClientName(o.ClientId);
            var sb = new System.Text.StringBuilder(o.Title);
            if (client.Length > 0) sb.Append("\n").Append(client);
            sb.Append("\n").Append(Loc.Status(o.Status));
            sb.Append("\n").Append(Loc.T("WorkSpan")).Append(": ").Append(Loc.Date(from)).Append(" – ").Append(Loc.Date(to));
            if (o.Deadline.HasValue) sb.Append("\n").Append(Loc.T("Deadline")).Append(": ").Append(Loc.Date(o.Deadline.Value));
            return sb.ToString();
        }

        UIElement DeadlineMarker(List<Order> list, DateTime today)
        {
            int rank = 0;
            foreach (var o in list)
            {
                var st = Logic.StateOf(o, today);
                int r = st == DeadlineState.Overdue ? 3 : st == DeadlineState.Today ? 2 : st == DeadlineState.Soon ? 1 : 0;
                if (r > rank) rank = r;
            }
            var sp = new StackPanel
            {
                Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 9, 8, 0), Cursor = Cursors.Hand, Background = Brushes.Transparent
            };
            sp.Children.Add(rank > 0 ? Ui.UrgencyBadge(rank, 16) : Ui.Flag(14));
            if (list.Count > 1)
                sp.Children.Add(new TextBlock
                {
                    Text = "\u00D7" + list.Count, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 0, 0),
                    Foreground = rank > 0 ? Ui.B("DangerBrush") : Ui.B("MutedBrush")
                });
            sp.ToolTip = string.Join("\n\n", list.Select(o =>
                Loc.T("Deadline") + ": " + o.Title + "\n" + Logic.ClientName(o.ClientId) + "\n" + Loc.Status(o.Status)));
            sp.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (list.Count == 1)
                {
                    if (OrderWindow.Edit(Ui.Owner, list[0].Id)) Build(false);
                    return;
                }
                var menu = new ContextMenu { PlacementTarget = sp };
                foreach (var o in list)
                {
                    string id = o.Id;
                    var mi = new MenuItem { Header = o.Title };
                    mi.Click += (s2, e2) => { if (OrderWindow.Edit(Ui.Owner, id)) Build(false); };
                    menu.Items.Add(mi);
                }
                menu.IsOpen = true;
            };
            return sp;
        }

        UIElement NoteLine(CalendarNote n)
        {
            string firstLine = n.Text.Replace("\r", "").Split('\n')[0];
            string id = n.Id;
            Color nc;
            bool has = Ui.TryColor(n.Color, out nc);
            var dot = new System.Windows.Shapes.Ellipse
            {
                Width = 8, Height = 8, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center,
                Fill = has ? Ui.Solid(nc) : Ui.B("MutedBrush"),
                Stroke = has ? Ui.Solid(Ui.Darken(nc, 0.25)) : null, StrokeThickness = has ? 1 : 0
            };
            var tb = new TextBlock { Text = firstLine, FontSize = 11.5, Foreground = Ui.B("TextBrush"), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            var dp = new DockPanel
            {
                Height = 16, Margin = new Thickness(8, 0, 8, 6), VerticalAlignment = VerticalAlignment.Bottom, Background = Brushes.Transparent,
                Cursor = Cursors.Hand, ToolTip = n.Text
            };
            DockPanel.SetDock(dot, Dock.Left);
            dp.Children.Add(dot);
            dp.Children.Add(tb);
            dp.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (NoteWindow.Edit(Ui.Owner, id)) Build(false); };
            return dp;
        }

        void Prev_Click(object sender, RoutedEventArgs e) { month = month.AddMonths(-1); Build(true); }
        void Next_Click(object sender, RoutedEventArgs e) { month = month.AddMonths(1); Build(true); }
        void Today_Click(object sender, RoutedEventArgs e) { month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); Build(true); }

        void Attention_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = DgAttention.SelectedItem as OrderRow;
            if (row == null) return;
            if (OrderWindow.Edit(Ui.Owner, row.O.Id)) Build(false);
        }
    }
}
