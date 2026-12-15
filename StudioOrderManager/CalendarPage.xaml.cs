using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SOM
{
    public partial class CalendarPage : UserControl
    {
        DateTime month;   // first day of the shown month

        static readonly Brush Red = new SolidColorBrush(Color.FromRgb(0xFF, 0xD6, 0xD6));
        static readonly Brush Orange = new SolidColorBrush(Color.FromRgb(0xFF, 0xE2, 0xB8));
        static readonly Brush Yellow = new SolidColorBrush(Color.FromRgb(0xFF, 0xF7, 0xC2));

        public CalendarPage()
        {
            InitializeComponent();
            BtnPrev.Content = "<";
            BtnNext.Content = ">";
            BtnToday.Content = Loc.T("Today");
            LgOverdue.Text = Loc.T("Overdue");
            LgToday.Text = Loc.T("DueToday");
            LgSoon.Text = Loc.F("DueWithin", Store.Data.Settings.ReminderDays);
            TxtAttention.Text = Loc.T("NeedsAttention");

            var names = Loc.Culture.DateTimeFormat.AbbreviatedDayNames;   // Sunday first
            for (int i = 0; i < 7; i++)
                DayNames.Children.Add(new TextBlock { Text = names[(i + 1) % 7], FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 0, 0, 4) });

            DgAttention.Columns.Add(Ui.Col("Deadline", "Deadline", "DeadlineSort"));
            DgAttention.Columns.Add(Ui.Col("Title", "Title", null, 1));
            DgAttention.Columns.Add(Ui.Col("Client", "Client", null, 1));

            month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            Build();
        }

        void Build()
        {
            var today = DateTime.Today;
            string title = month.ToString("MMMM yyyy", Loc.Culture);
            TxtMonth.Text = char.ToUpper(title[0], Loc.Culture) + title.Substring(1);

            Days.Children.Clear();
            int offset = ((int)month.DayOfWeek + 6) % 7;   // Monday first
            int count = DateTime.DaysInMonth(month.Year, month.Month);
            int weeks = (offset + count + 6) / 7;
            Days.Rows = weeks;

            var orders = Store.Data.Orders.Where(o => o.Deadline.HasValue).ToList();
            for (int cell = 0; cell < weeks * 7; cell++)
            {
                int day = cell - offset + 1;
                var border = new Border { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(0.5) };
                if (day < 1 || day > count)
                {
                    border.Background = new SolidColorBrush(Color.FromRgb(0xF4, 0xF4, 0xF4));
                    Days.Children.Add(border);
                    continue;
                }
                var date = new DateTime(month.Year, month.Month, day);
                var stack = new StackPanel { Margin = new Thickness(3) };
                var num = new TextBlock { Text = day.ToString(), FontWeight = date == today ? FontWeights.Bold : FontWeights.Normal, Foreground = Brushes.Gray };
                stack.Children.Add(num);
                if (date == today)
                {
                    border.BorderBrush = SystemColors.HighlightBrush;
                    border.BorderThickness = new Thickness(2);
                }

                var dayOrders = orders.Where(o => o.Deadline.Value.Date == date).ToList();
                int shown = 0;
                foreach (var o in dayOrders)
                {
                    if (shown >= 3) break;
                    shown++;
                    var st = Logic.StateOf(o, today);
                    var tb = new TextBlock
                    {
                        Text = o.Title,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Margin = new Thickness(0, 1, 0, 0),
                        Padding = new Thickness(3, 1, 3, 1),
                        Cursor = Cursors.Hand,
                        ToolTip = o.Title + "\n" + Logic.ClientName(o.ClientId) + "\n" + Loc.Status(o.Status)
                    };
                    if (st == DeadlineState.Overdue) tb.Background = Red;
                    else if (st == DeadlineState.Today) tb.Background = Orange;
                    else if (st == DeadlineState.Soon) tb.Background = Yellow;
                    else if (!Logic.IsActive(o)) { tb.Foreground = Brushes.Gray; tb.TextDecorations = TextDecorations.Strikethrough; }
                    else tb.Background = new SolidColorBrush(Color.FromRgb(0xE6, 0xEF, 0xFA));
                    string id = o.Id;
                    tb.MouseLeftButtonUp += (s, e) => { if (OrderWindow.Edit(Ui.Owner, id)) MainWindow.Instance.RefreshPage(); };
                    stack.Children.Add(tb);
                }
                if (dayOrders.Count > shown)
                    stack.Children.Add(new TextBlock { Text = "+" + (dayOrders.Count - shown), Foreground = Brushes.Gray, Margin = new Thickness(3, 1, 0, 0) });

                border.Child = stack;
                Days.Children.Add(border);
            }

            var paid = Logic.PaidMap();
            DgAttention.ItemsSource = Store.Data.Orders
                .Where(o => { var s = Logic.StateOf(o, today); return s == DeadlineState.Overdue || s == DeadlineState.Today || s == DeadlineState.Soon; })
                .OrderBy(o => o.Deadline.Value)
                .Select(o => OrderRow.From(o, paid, today)).ToList();
        }

        void Prev_Click(object sender, RoutedEventArgs e) { month = month.AddMonths(-1); Build(); }
        void Next_Click(object sender, RoutedEventArgs e) { month = month.AddMonths(1); Build(); }
        void Today_Click(object sender, RoutedEventArgs e) { month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); Build(); }

        void Attention_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = DgAttention.SelectedItem as OrderRow;
            if (row == null) return;
            if (OrderWindow.Edit(Ui.Owner, row.O.Id)) MainWindow.Instance.RefreshPage();
        }
    }
}
