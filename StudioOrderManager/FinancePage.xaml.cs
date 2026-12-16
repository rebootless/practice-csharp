using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SOM
{
    public partial class FinancePage : UserControl
    {
        class MonthRow
        {
            public string Month { get; set; }
            public string Income { get; set; }
            public string Prepayments { get; set; }
            public string Expenses { get; set; }
            public string Profit { get; set; }
        }

        class StatusRow
        {
            public string Status { get; set; }
            public int Count { get; set; }
            public string Sum { get; set; }
        }

        class ClientRow
        {
            public string Client { get; set; }
            public int Orders { get; set; }
            public string Paid { get; set; }
        }

        class JournalRow
        {
            public FinanceEntry E { get; set; }
            public string Date { get; set; }
            public string Type { get; set; }
            public string Kind { get; set; }   // enum name, used for coloring
            public string Amount { get; set; }
            public decimal AmountNum { get; set; }
            public string Order { get; set; }
            public string Note { get; set; }
        }

        readonly bool ready;

        public FinancePage(string selectEntryId)
        {
            InitializeComponent();

            TabOverview.Header = Loc.T("Overview");
            TabJournal.Header = Loc.T("Journal");
            LblYear.Text = Loc.T("Year") + ":";
            LblMonth.Text = Loc.T("Month") + ":";
            LblDay.Text = Loc.T("Day") + ":";
            HdAll.Text = Loc.T("AllTime");
            HdTable.Text = Loc.T("ByMonth");
            HdAnalytics.Text = Loc.T("Analytics");
            HdByStatus.Text = Loc.T("OrdersByStatus");
            HdTopClients.Text = Loc.T("TopClients");
            LblSearch.Text = Loc.T("Search") + ":";
            BtnAdd.Content = Loc.T("Add");
            BtnEdit.Content = Loc.T("Edit");
            BtnDel.Content = Loc.T("Delete");
            BtnCsv.Content = Loc.T("ExportCsv");

            // overview selectors
            CbYear.ItemsSource = Logic.Years();
            CbYear.SelectedIndex = 0;
            var months = new List<Opt>();
            months.Add(new Opt(Loc.T("WholeYear"), 0));
            for (int m = 1; m <= 12; m++) months.Add(new Opt(Cap(Loc.Culture.DateTimeFormat.GetMonthName(m)), m));
            CbMonth.ItemsSource = months;
            CbMonth.SelectedValue = DateTime.Today.Month;
            FillDays(DateTime.Today.Year, DateTime.Today.Month);
            CbDay.SelectedValue = 0;

            DgMonths.Columns.Add(Ui.Col("Month", "Month"));
            DgMonths.Columns.Add(Ui.Col("Kind_Income", "Income", null, 1, true));
            DgMonths.Columns.Add(Ui.Col("Kind_Prepayment", "Prepayments", null, 1, true));
            DgMonths.Columns.Add(Ui.Col("Kind_Expense", "Expenses", null, 1, true));
            DgMonths.Columns.Add(Ui.Col("Profit", "Profit", null, 1, true));
            DgByStatus.Columns.Add(Ui.Col("Status", "Status", null, 1));
            DgByStatus.Columns.Add(Ui.Col("Count", "Count", null, 0, true));
            DgByStatus.Columns.Add(Ui.Col("Price", "Sum", null, 1, true));
            DgTopClients.Columns.Add(Ui.Col("Client", "Client", null, 1));
            DgTopClients.Columns.Add(Ui.Col("Orders", "Orders", null, 0, true));
            DgTopClients.Columns.Add(Ui.Col("Paid", "Paid", null, 1, true));
            Ui.PassWheel(DgMonths);
            Ui.PassWheel(DgByStatus);
            Ui.PassWheel(DgTopClients);

            // journal
            var kinds = new List<Opt> { new Opt(Loc.T("AllTypes"), "all") };
            foreach (EntryKind k in Enum.GetValues(typeof(EntryKind))) kinds.Add(new Opt(Loc.Kind(k), k));
            CbKind.ItemsSource = kinds;
            CbKind.SelectedIndex = 0;

            DgJournal.Columns.Add(Ui.Col("Date", "Date"));
            DgJournal.Columns.Add(Ui.Col("Type", "Type"));
            DgJournal.Columns.Add(Ui.Col("Amount", "Amount", "AmountNum", 0, true));
            DgJournal.Columns.Add(Ui.Col("Order", "Order", null, 1));
            DgJournal.Columns.Add(Ui.Col("Note", "Note", null, 1.5));
            var rs = new Style(typeof(DataGridRow));
            var tr = new DataTrigger { Binding = new System.Windows.Data.Binding("Kind"), Value = "Expense" };
            tr.Setters.Add(new Setter(Control.ForegroundProperty, Ui.B("DangerBrush")));
            rs.Triggers.Add(tr);
            DgJournal.RowStyle = rs;

            ready = true;
            RefreshOverview();
            RefreshJournal();

            if (selectEntryId != null)
            {
                Tabs.SelectedItem = TabJournal;
                DgJournal.SelectedItem = DgJournal.Items.OfType<JournalRow>().FirstOrDefault(r => r.E.Id == selectEntryId);
                if (DgJournal.SelectedItem != null) DgJournal.ScrollIntoView(DgJournal.SelectedItem);
            }
        }

        static string Cap(string s) { return s.Length == 0 ? s : char.ToUpper(s[0], Loc.Culture) + s.Substring(1); }

        // ---------- overview ----------

        void FillDays(int year, int month)
        {
            var days = new List<Opt> { new Opt(Loc.T("WholeMonth"), 0) };
            if (month > 0)
                for (int d = 1; d <= DateTime.DaysInMonth(year, month); d++) days.Add(new Opt(d.ToString(), d));
            object keep = CbDay.SelectedValue;
            CbDay.ItemsSource = days;
            CbDay.SelectedValue = (keep is int && days.Any(o => (int)o.Value == (int)keep)) ? keep : 0;
            CbDay.IsEnabled = month > 0;
        }

        void Period_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!ready) return;
            if (ReferenceEquals(sender, CbYear) || ReferenceEquals(sender, CbMonth))
            {
                if (CbYear.SelectedItem != null && CbMonth.SelectedValue != null)
                    FillDays((int)CbYear.SelectedItem, (int)CbMonth.SelectedValue);
            }
            RefreshOverview();
        }

        List<string> codes;

        string M(Func<string, decimal> f) { return Money.Multi(codes, f, "\n"); }

        void AddTotals(Panel panel, Func<string, Totals> t)
        {
            panel.Children.Add(Ui.Card(Loc.Kind(EntryKind.Income), M(c => t(c).Income)));
            panel.Children.Add(Ui.Card(Loc.Kind(EntryKind.Prepayment), M(c => t(c).Prepayments)));
            panel.Children.Add(Ui.Card(Loc.Kind(EntryKind.Expense), M(c => t(c).Expenses)));
            panel.Children.Add(Ui.Card(Loc.T("Profit"), M(c => t(c).Profit), Ui.ProfitBrush(codes.Select(c => t(c).Profit))));
        }

        void RefreshOverview()
        {
            if (!ready || CbYear.SelectedItem == null || CbMonth.SelectedValue == null) return;
            int year = (int)CbYear.SelectedItem;
            int month = (int)CbMonth.SelectedValue;

            CardsMonth.Children.Clear();
            CardsYear.Children.Clear();
            CardsAll.Children.Clear();
            CardsDay.Children.Clear();
            codes = Money.Present();
            Func<string, Totals> allT = c => Logic.TotalsAll(c);
            CardsAll.Children.Add(Ui.Card(Loc.T("TotalProfit"), M(c => allT(c).Profit), Ui.ProfitBrush(codes.Select(c => allT(c).Profit))));
            CardsAll.Children.Add(Ui.Card(Loc.Kind(EntryKind.Income), M(c => allT(c).Income)));
            CardsAll.Children.Add(Ui.Card(Loc.Kind(EntryKind.Prepayment), M(c => allT(c).Prepayments)));
            CardsAll.Children.Add(Ui.Card(Loc.Kind(EntryKind.Expense), M(c => allT(c).Expenses)));
            object dv = CbDay.SelectedValue;
            int day = dv is int ? (int)dv : 0;
            if (month == 0 || day == 0)
            {
                HdDay.Visibility = Visibility.Collapsed;
                CardsDay.Visibility = Visibility.Collapsed;
            }
            else
            {
                HdDay.Visibility = Visibility.Visible;
                CardsDay.Visibility = Visibility.Visible;
                HdDay.Text = new DateTime(year, month, day).ToString("D", Loc.Culture);
                AddTotals(CardsDay, c => Logic.TotalsFor(year, month, day, c));
            }
            if (month == 0)
            {
                HdMonth.Visibility = Visibility.Collapsed;
                CardsMonth.Visibility = Visibility.Collapsed;
            }
            else
            {
                HdMonth.Visibility = Visibility.Visible;
                CardsMonth.Visibility = Visibility.Visible;
                HdMonth.Text = Cap(Loc.Culture.DateTimeFormat.GetMonthName(month)) + " " + year;
                AddTotals(CardsMonth, c => Logic.TotalsFor(year, month, null, c));
            }
            HdYear.Text = Loc.T("Year") + " " + year;
            AddTotals(CardsYear, c => Logic.TotalsFor(year, null, null, c));

            // monthly table (all shown currencies) + one pair of charts per currency
            var tot = new Dictionary<string, Totals[]>();
            foreach (string cc in codes)
            {
                var arr = new Totals[13];
                for (int m = 1; m <= 12; m++) arr[m] = Logic.TotalsFor(year, m, null, cc);
                tot[cc] = arr;
            }
            var labels = new string[12];
            var rows = new List<MonthRow>();
            for (int m = 1; m <= 12; m++)
            {
                int mm = m;
                labels[m - 1] = Loc.Culture.DateTimeFormat.GetAbbreviatedMonthName(m);
                rows.Add(new MonthRow
                {
                    Month = Cap(Loc.Culture.DateTimeFormat.GetMonthName(m)),
                    Income = M(c => tot[c][mm].Income),
                    Prepayments = M(c => tot[c][mm].Prepayments),
                    Expenses = M(c => tot[c][mm].Expenses),
                    Profit = M(c => tot[c][mm].Profit)
                });
            }
            ChartsHost.Children.Clear();
            foreach (string cc in codes)
            {
                var arr = tot[cc];
                var income = new double[12]; var prepay = new double[12]; var expense = new double[12]; var profit = new double[12];
                for (int m = 1; m <= 12; m++)
                {
                    income[m - 1] = (double)arr[m].Income; prepay[m - 1] = (double)arr[m].Prepayments;
                    expense[m - 1] = (double)arr[m].Expenses; profit[m - 1] = (double)arr[m].Profit;
                }
                var h1 = new TextBlock { Text = Loc.T("ChartIncomeExpenses") + " — " + cc, Style = (Style)FindResource("Head") };
                var c1 = new BarChart { Height = 240, Margin = new Thickness(0, 0, 0, 6) };
                var h2 = new TextBlock { Text = Loc.T("ChartProfit") + " — " + cc, Style = (Style)FindResource("Head") };
                var c2 = new BarChart { Height = 200, Margin = new Thickness(0, 0, 0, 6) };
                ChartsHost.Children.Add(h1); ChartsHost.Children.Add(c1); ChartsHost.Children.Add(h2); ChartsHost.Children.Add(c2);
                c1.SetData(labels, new List<ChartSeries>
                {
                    new ChartSeries { Name = Loc.Kind(EntryKind.Income), Color = Ui.B("SuccessBrush"), Values = income },
                    new ChartSeries { Name = Loc.Kind(EntryKind.Prepayment), Color = Ui.B("AccentBrush"), Values = prepay },
                    new ChartSeries { Name = Loc.Kind(EntryKind.Expense), Color = Ui.B("DangerBrush"), Values = expense }
                });
                c2.SetData(labels, new List<ChartSeries>
                {
                    new ChartSeries { Name = Loc.T("Profit"), Color = Ui.B("SuccessBrush"), NegativeColor = Ui.B("DangerBrush"), Values = profit }
                });
            }
            DgMonths.ItemsSource = rows;

            RefreshAnalytics();
        }

        void RefreshAnalytics()
        {
            var db = Store.Data;
            var paid = Logic.PaidMap();
            CardsAnalytics.Children.Clear();

            var orders = db.Orders.Where(o => Money.Visible(o.Currency)).ToList();
            var done = orders.Where(o => o.Status == OrderStatus.Done).ToList();
            var active = orders.Where(Logic.IsActive).ToList();
            CardsAnalytics.Children.Add(Ui.Card(Loc.T("TotalOrders"), orders.Count.ToString()));
            CardsAnalytics.Children.Add(Ui.Card(Loc.T("CompletedOrders"), done.Count.ToString()));
            CardsAnalytics.Children.Add(Ui.Card(Loc.T("AvgOrder"), M(c =>
            {
                var l = done.Where(o => o.Currency == c).ToList();
                return l.Count > 0 ? l.Average(o => o.Price) : 0m;
            })));
            CardsAnalytics.Children.Add(Ui.Card(Loc.T("Outstanding"), M(c => active.Where(o => o.Currency == c)
                .Sum(o => Math.Max(0, o.Price - (paid.ContainsKey(o.Id) ? paid[o.Id] : 0))))));
            CardsAnalytics.Children.Add(Ui.Card(Loc.T("Nav_clients"), db.Clients.Count.ToString()));

            DgByStatus.ItemsSource = Enum.GetValues(typeof(OrderStatus)).Cast<OrderStatus>().Select(s => new StatusRow
            {
                Status = Loc.Status(s),
                Count = orders.Count(o => o.Status == s),
                Sum = M(c => orders.Where(o => o.Status == s && o.Currency == c).Sum(o => o.Price))
            }).ToList();

            var top = db.Clients.Select(c =>
            {
                var own = orders.Where(o => o.ClientId == c.Id).ToList();
                return new { c.Name, Own = own };
            }).Where(x => x.Own.Count > 0).OrderByDescending(x => x.Own.Count).ThenBy(x => x.Name).Take(5)
              .Select(x => new ClientRow
              {
                  Client = x.Name,
                  Orders = x.Own.Count,
                  Paid = M(cc => x.Own.Where(o => o.Currency == cc).Sum(o => paid.ContainsKey(o.Id) ? paid[o.Id] : 0))
              }).ToList();
            DgTopClients.ItemsSource = top;
        }

        // ---------- journal ----------

        void Journal_Filter(object sender, RoutedEventArgs e) { RefreshJournal(); }

        void RefreshJournal()
        {
            if (!ready) return;
            object k = CbKind.SelectedValue;
            var tokens = TbSearch.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string selectedId = SelectedEntry() == null ? null : SelectedEntry().Id;

            var list = new List<JournalRow>();
            foreach (var en in Store.Data.Entries.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id))
            {
                if (!Money.Visible(en.Currency)) continue;
                if (k is EntryKind && en.Kind != (EntryKind)k) continue;
                string order = Logic.OrderTitle(en.OrderId);
                if (tokens.Length > 0)
                {
                    string h = en.Note + " " + order + " " + Loc.Kind(en.Kind) + " " + en.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    bool all = true;
                    foreach (var t in tokens)
                        if (h.IndexOf(t, StringComparison.CurrentCultureIgnoreCase) < 0) { all = false; break; }
                    if (!all) continue;
                }
                list.Add(new JournalRow
                {
                    E = en,
                    Date = en.Date.ToString("d", Loc.Culture),
                    Type = Loc.Kind(en.Kind),
                    Kind = en.Kind.ToString(),
                    Amount = Money.Fmt(en.Amount, en.Currency),
                    AmountNum = en.Amount,
                    Order = order,
                    Note = en.Note
                });
            }
            DgJournal.ItemsSource = list;
            if (selectedId != null) DgJournal.SelectedItem = list.FirstOrDefault(r => r.E.Id == selectedId);

            var jc = Money.Present(list.Select(r => r.E.Currency));
            Func<EntryKind, string, decimal> sum = (kind, cur) => list.Where(r => r.E.Kind == kind && r.E.Currency == cur).Sum(r => r.AmountNum);
            TxtJournalFooter.Text = Loc.F("JournalFooter", list.Count,
                Money.Multi(jc, c => sum(EntryKind.Income, c), " / "),
                Money.Multi(jc, c => sum(EntryKind.Prepayment, c), " / "),
                Money.Multi(jc, c => sum(EntryKind.Expense, c), " / "),
                Money.Multi(jc, c => sum(EntryKind.Income, c) + sum(EntryKind.Prepayment, c) - sum(EntryKind.Expense, c), " / "));
        }

        FinanceEntry SelectedEntry()
        {
            var r = DgJournal.SelectedItem as JournalRow;
            return r == null ? null : r.E;
        }

        void Reload()
        {
            RefreshJournal();
            var y = CbYear.SelectedItem;
            CbYear.ItemsSource = Logic.Years();
            CbYear.SelectedItem = y ?? Logic.Years()[0];
            if (CbYear.SelectedItem == null) CbYear.SelectedIndex = 0;
            RefreshOverview();
        }

        void Add_Click(object sender, RoutedEventArgs e)
        {
            object k = CbKind.SelectedValue;
            var en = new FinanceEntry { Kind = k is EntryKind ? (EntryKind)k : EntryKind.Income };
            if (!EntryWindow.Edit(Ui.Owner, en, false)) return;
            Store.Data.Entries.Add(en);
            Store.Save();
            Reload();
        }

        void Edit_Click(object sender, RoutedEventArgs e)
        {
            var en = SelectedEntry();
            if (en == null) return;
            var copy = en.Clone();
            if (!EntryWindow.Edit(Ui.Owner, copy, false)) return;
            int i = Store.Data.Entries.IndexOf(en);
            Store.Data.Entries[i] = copy;
            Store.Save();
            Reload();
        }

        void Del_Click(object sender, RoutedEventArgs e)
        {
            var en = SelectedEntry();
            if (en == null) return;
            if (!Dialogs.Confirm(Ui.Owner, Loc.F("ConfirmDeleteEntry", Loc.Kind(en.Kind), Money.Fmt(en.Amount, en.Currency)))) return;
            Store.Data.Entries.Remove(en);
            Store.Save();
            Reload();
        }

        void Csv_Click(object sender, RoutedEventArgs e)
        {
            var rows = DgJournal.Items.OfType<JournalRow>().Select(r => (IEnumerable<string>)new[]
            {
                r.E.Date.ToString("yyyy-MM-dd"), r.Type, r.E.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture), r.E.Currency, r.Order, r.Note
            }).ToList();
            Ui.SaveCsv(Ui.Owner, "finance.csv",
                new[] { Loc.T("Date"), Loc.T("Type"), Loc.T("Amount"), Loc.T("Currency"), Loc.T("Order"), Loc.T("Note") }, rows);
        }
    }
}
