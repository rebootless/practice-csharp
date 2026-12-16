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
            HdChart1.Text = Loc.T("ChartIncomeExpenses");
            HdChart2.Text = Loc.T("ChartProfit");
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

        void AddTotals(Panel panel, Totals t)
        {
            panel.Children.Add(Ui.Card(Loc.Kind(EntryKind.Income), Money.Fmt(t.Income)));
            panel.Children.Add(Ui.Card(Loc.Kind(EntryKind.Prepayment), Money.Fmt(t.Prepayments)));
            panel.Children.Add(Ui.Card(Loc.Kind(EntryKind.Expense), Money.Fmt(t.Expenses)));
            panel.Children.Add(Ui.Card(Loc.T("Profit"), Money.Fmt(t.Profit), Ui.ProfitBrush(t.Profit)));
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
            var allT = Logic.TotalsAll();
            CardsAll.Children.Add(Ui.Card(Loc.T("TotalProfit"), Money.Fmt(allT.Profit), Ui.ProfitBrush(allT.Profit)));
            CardsAll.Children.Add(Ui.Card(Loc.Kind(EntryKind.Income), Money.Fmt(allT.Income)));
            CardsAll.Children.Add(Ui.Card(Loc.Kind(EntryKind.Prepayment), Money.Fmt(allT.Prepayments)));
            CardsAll.Children.Add(Ui.Card(Loc.Kind(EntryKind.Expense), Money.Fmt(allT.Expenses)));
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
                AddTotals(CardsDay, Logic.TotalsFor(year, month, day));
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
                AddTotals(CardsMonth, Logic.TotalsFor(year, month));
            }
            HdYear.Text = Loc.T("Year") + " " + year;
            AddTotals(CardsYear, Logic.TotalsFor(year, null));

            // charts + monthly table
            var labels = new string[12];
            var income = new double[12];
            var prepay = new double[12];
            var expense = new double[12];
            var profit = new double[12];
            var rows = new List<MonthRow>();
            for (int m = 1; m <= 12; m++)
            {
                var t = Logic.TotalsFor(year, m);
                labels[m - 1] = Loc.Culture.DateTimeFormat.GetAbbreviatedMonthName(m);
                income[m - 1] = (double)t.Income;
                prepay[m - 1] = (double)t.Prepayments;
                expense[m - 1] = (double)t.Expenses;
                profit[m - 1] = (double)t.Profit;
                rows.Add(new MonthRow
                {
                    Month = Cap(Loc.Culture.DateTimeFormat.GetMonthName(m)),
                    Income = Money.Fmt(t.Income),
                    Prepayments = Money.Fmt(t.Prepayments),
                    Expenses = Money.Fmt(t.Expenses),
                    Profit = Money.Fmt(t.Profit)
                });
            }
            Chart1.SetData(labels, new List<ChartSeries>
            {
                new ChartSeries { Name = Loc.Kind(EntryKind.Income), Color = Ui.B("SuccessBrush"), Values = income },
                new ChartSeries { Name = Loc.Kind(EntryKind.Prepayment), Color = Ui.B("AccentBrush"), Values = prepay },
                new ChartSeries { Name = Loc.Kind(EntryKind.Expense), Color = Ui.B("DangerBrush"), Values = expense }
            });
            Chart2.SetData(labels, new List<ChartSeries>
            {
                new ChartSeries { Name = Loc.T("Profit"), Color = Ui.B("SuccessBrush"), NegativeColor = Ui.B("DangerBrush"), Values = profit }
            });
            DgMonths.ItemsSource = rows;

            RefreshAnalytics();
        }

        void RefreshAnalytics()
        {
            var db = Store.Data;
            var paid = Logic.PaidMap();
            CardsAnalytics.Children.Clear();

            var done = db.Orders.Where(o => o.Status == OrderStatus.Done).ToList();
            decimal avg = done.Count > 0 ? done.Average(o => o.Price) : 0;
            decimal outstanding = db.Orders.Where(Logic.IsActive)
                .Sum(o => Math.Max(0, o.Price - (paid.ContainsKey(o.Id) ? paid[o.Id] : 0)));
            CardsAnalytics.Children.Add(Ui.Card(Loc.T("TotalOrders"), db.Orders.Count.ToString()));
            CardsAnalytics.Children.Add(Ui.Card(Loc.T("CompletedOrders"), done.Count.ToString()));
            CardsAnalytics.Children.Add(Ui.Card(Loc.T("AvgOrder"), Money.Fmt(avg)));
            CardsAnalytics.Children.Add(Ui.Card(Loc.T("Outstanding"), Money.Fmt(outstanding)));
            CardsAnalytics.Children.Add(Ui.Card(Loc.T("Nav_clients"), db.Clients.Count.ToString()));

            DgByStatus.ItemsSource = Enum.GetValues(typeof(OrderStatus)).Cast<OrderStatus>().Select(s => new StatusRow
            {
                Status = Loc.Status(s),
                Count = db.Orders.Count(o => o.Status == s),
                Sum = Money.Fmt(db.Orders.Where(o => o.Status == s).Sum(o => o.Price))
            }).ToList();


            var top = db.Clients.Select(c =>
            {
                var ids = new HashSet<string>(db.Orders.Where(o => o.ClientId == c.Id).Select(o => o.Id));
                decimal p = ids.Sum(id => paid.ContainsKey(id) ? paid[id] : 0);
                return new { c.Name, Count = ids.Count, Paid = p };
            }).Where(x => x.Count > 0).OrderByDescending(x => x.Paid).Take(5)
              .Select(x => new ClientRow { Client = x.Name, Orders = x.Count, Paid = Money.Fmt(x.Paid) }).ToList();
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
                    Amount = Money.Fmt(en.Amount),
                    AmountNum = en.Amount,
                    Order = order,
                    Note = en.Note
                });
            }
            DgJournal.ItemsSource = list;
            if (selectedId != null) DgJournal.SelectedItem = list.FirstOrDefault(r => r.E.Id == selectedId);

            decimal inc = list.Where(r => r.E.Kind == EntryKind.Income).Sum(r => r.AmountNum);
            decimal pre = list.Where(r => r.E.Kind == EntryKind.Prepayment).Sum(r => r.AmountNum);
            decimal exp = list.Where(r => r.E.Kind == EntryKind.Expense).Sum(r => r.AmountNum);
            TxtJournalFooter.Text = Loc.F("JournalFooter", list.Count, Money.Fmt(inc), Money.Fmt(pre), Money.Fmt(exp), Money.Fmt(inc + pre - exp));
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
            if (!Dialogs.Confirm(Ui.Owner, Loc.F("ConfirmDeleteEntry", Loc.Kind(en.Kind), Money.Fmt(en.Amount)))) return;
            Store.Data.Entries.Remove(en);
            Store.Save();
            Reload();
        }

        void Csv_Click(object sender, RoutedEventArgs e)
        {
            var rows = DgJournal.Items.OfType<JournalRow>().Select(r => (IEnumerable<string>)new[]
            {
                r.E.Date.ToString("yyyy-MM-dd"), r.Type, r.E.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture), r.Order, r.Note
            }).ToList();
            Ui.SaveCsv(Ui.Owner, "finance.csv",
                new[] { Loc.T("Date"), Loc.T("Type"), Loc.T("Amount"), Loc.T("Order"), Loc.T("Note") }, rows);
        }
    }
}
