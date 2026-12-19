using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace SOM
{
    /// <summary>Read-only reports generated automatically from orders, clients and payments. Nothing is typed in by hand.</summary>
    public partial class TablesPage : UserControl
    {
        class Table
        {
            public List<string> Cols = new List<string>();
            public List<bool> Right = new List<bool>();
            public List<List<string>> Rows = new List<List<string>>();
            public void Col(string title, bool right = false) { Cols.Add(title); Right.Add(right); }
            public void Row(params string[] cells) { Rows.Add(cells.ToList()); }
        }

        class Report
        {
            public string Key { get; set; }
            public string Name { get; set; }
            public bool UsesYear;
            public Func<int, Table> Build;
        }

        Table shown;
        string shownName = "";
        readonly bool ready;
        bool loadingYears;

        public TablesPage(string selectKey)
        {
            InitializeComponent();
            LblYear.Text = Loc.T("Year");
            BtnCsv.Content = Loc.T("ExportCsv");
            TxtHint.Text = Loc.T("TablesHint");

            var reports = new List<Report>
            {
                new Report { Key = "orders", Name = Loc.T("Rep_Orders"), Build = OrdersTable },
                new Report { Key = "debts", Name = Loc.T("Rep_Debts"), Build = DebtsTable },
                new Report { Key = "clients", Name = Loc.T("Rep_Clients"), Build = ClientsTable },
                new Report { Key = "types", Name = Loc.T("Rep_WorkTypes"), Build = TypesTable },
                new Report { Key = "months", Name = Loc.T("Rep_Months"), UsesYear = true, Build = MonthsTable },
                new Report { Key = "status", Name = Loc.T("Rep_Status"), Build = StatusTable },
                new Report { Key = "prices", Name = Loc.T("Rep_Prices"), Build = PricesTable },
                new Report { Key = "journal", Name = Loc.T("Rep_Journal"), UsesYear = true, Build = JournalTable }
            };
            ready = true;
            Lb.ItemsSource = reports;
            Lb.SelectedItem = reports.FirstOrDefault(r => r.Key == selectKey) ?? reports[0];
        }

        Report Current { get { return Lb.SelectedItem as Report; } }

        void Lb_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!ready || Current == null) return;
            YearBox.Visibility = Current.UsesYear ? Visibility.Visible : Visibility.Collapsed;
            if (Current.UsesYear && CbYear.Items.Count == 0) FillYears();
            Rebuild();
        }

        void FillYears()
        {
            loadingYears = true;
            var items = new List<Opt> { new Opt(Loc.T("AllTime"), 0) };
            items.AddRange(Logic.Years().Select(y => new Opt(y.ToString(), y)));
            CbYear.ItemsSource = items;
            CbYear.SelectedValue = DateTime.Today.Year;
            loadingYears = false;
        }

        void Year_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!ready || loadingYears) return;
            Rebuild();
        }

        void Rebuild()
        {
            var r = Current;
            if (r == null) return;
            int year = 0;
            if (r.UsesYear && CbYear.SelectedValue is int) year = (int)CbYear.SelectedValue;
            shown = r.Build(year);
            shownName = r.Name;

            Dg.ItemsSource = null;
            Dg.Columns.Clear();
            for (int i = 0; i < shown.Cols.Count; i++)
            {
                var c = new DataGridTextColumn
                {
                    Header = shown.Cols[i],
                    Binding = new Binding("[" + i + "]") { Mode = BindingMode.OneWay },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                    MinWidth = 90,
                    CanUserSort = false
                };
                if (shown.Right[i])
                {
                    var st = new Style(typeof(TextBlock));
                    st.Setters.Add(new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right));
                    c.ElementStyle = st;
                }
                Dg.Columns.Add(c);
            }
            Dg.ItemsSource = shown.Rows;
            TxtHint.Text = Loc.T("TablesHint") + "  " + Loc.F("RowsCount", shown.Rows.Count);
        }

        void Csv_Click(object sender, RoutedEventArgs e)
        {
            if (shown == null) return;
            string name = shownName;
            foreach (char c in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            Ui.SaveCsv(Ui.Owner, name + ".csv", shown.Cols, shown.Rows.Select(r => (IEnumerable<string>)r).ToList());
        }

        // ---------- helpers ----------

        static void Add(Dictionary<string, decimal> m, string cur, decimal v)
        {
            decimal x; m.TryGetValue(cur ?? "", out x); m[cur ?? ""] = x + v;
        }

        /// <summary>"1 200 USD · 300 EUR" for the currencies allowed by the view filter.</summary>
        static string Cur(Dictionary<string, decimal> m)
        {
            var parts = Money.Codes.Where(c => m.ContainsKey(c) && Money.Visible(c)).Select(c => Money.Fmt(m[c], c)).ToList();
            return parts.Count == 0 ? "\u2014" : string.Join(" \u00B7 ", parts);
        }

        static IEnumerable<Order> VisibleOrders()
        {
            return Store.Data.Orders.Where(o => Money.Visible(o.Currency));
        }

        // ---------- reports ----------

        Table OrdersTable(int year)
        {
            var t = new Table();
            t.Col(Loc.T("Title")); t.Col(Loc.T("Client")); t.Col(Loc.T("WorkType")); t.Col(Loc.T("Status"));
            t.Col(Loc.T("StartDate")); t.Col(Loc.T("EndDate")); t.Col(Loc.T("Deadline"));
            t.Col(Loc.T("Price"), true); t.Col(Loc.T("Paid"), true); t.Col(Loc.T("Remaining"), true);
            var paid = Logic.PaidMap();
            foreach (var o in VisibleOrders().OrderByDescending(x => x.Created))
            {
                decimal p; paid.TryGetValue(o.Id, out p);
                t.Row(o.Title, Logic.ClientName(o.ClientId), o.WorkType, Loc.Status(o.Status),
                    Loc.Date(o.StartDate), Loc.Date(o.EndDate), Loc.Date(o.Deadline),
                    Money.Fmt(o.Price, o.Currency), Money.Fmt(p, o.Currency), Money.Fmt(o.Price - p, o.Currency));
            }
            return t;
        }

        Table DebtsTable(int year)
        {
            var t = new Table();
            t.Col(Loc.T("Client")); t.Col(Loc.T("Title")); t.Col(Loc.T("Status")); t.Col(Loc.T("Deadline"));
            t.Col(Loc.T("Price"), true); t.Col(Loc.T("Paid"), true); t.Col(Loc.T("Remaining"), true);
            var paid = Logic.PaidMap();
            var list = VisibleOrders().Where(o => o.Status != OrderStatus.Cancelled).Select(o =>
            {
                decimal p; paid.TryGetValue(o.Id, out p);
                return new { O = o, Paid = p, Rem = o.Price - p };
            }).Where(x => x.Rem > 0).OrderBy(x => x.O.Deadline ?? DateTime.MaxValue).ThenBy(x => x.O.Title);
            var total = new Dictionary<string, decimal>();
            foreach (var x in list)
            {
                t.Row(Logic.ClientName(x.O.ClientId), x.O.Title, Loc.Status(x.O.Status), Loc.Date(x.O.Deadline),
                    Money.Fmt(x.O.Price, x.O.Currency), Money.Fmt(x.Paid, x.O.Currency), Money.Fmt(x.Rem, x.O.Currency));
                Add(total, x.O.Currency, x.Rem);
            }
            if (t.Rows.Count > 0) t.Row("", Loc.T("Total"), "", "", "", "", Cur(total));
            return t;
        }

        Table ClientsTable(int year)
        {
            var t = new Table();
            t.Col(Loc.T("Client")); t.Col(Loc.T("Orders"), true); t.Col(Loc.T("ColActive"), true);
            t.Col(Loc.T("ColBilled"), true); t.Col(Loc.T("ColReceived"), true); t.Col(Loc.T("ColOwed"), true);
            var paid = Logic.PaidMap();
            foreach (var c in Store.Data.Clients.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                var os = VisibleOrders().Where(o => o.ClientId == c.Id).ToList();
                var billed = new Dictionary<string, decimal>();
                var got = new Dictionary<string, decimal>();
                var owed = new Dictionary<string, decimal>();
                foreach (var o in os)
                {
                    decimal p; paid.TryGetValue(o.Id, out p);
                    Add(billed, o.Currency, o.Price);
                    Add(got, o.Currency, p);
                    if (o.Status != OrderStatus.Cancelled && o.Price - p > 0) Add(owed, o.Currency, o.Price - p);
                }
                t.Row(c.Name, os.Count.ToString(), os.Count(Logic.IsActive).ToString(), Cur(billed), Cur(got), Cur(owed));
            }
            return t;
        }

        Table TypesTable(int year)
        {
            var t = new Table();
            t.Col(Loc.T("WorkType")); t.Col(Loc.T("Orders"), true); t.Col(Loc.T("ColBilled"), true); t.Col(Loc.T("ColReceived"), true);
            var paid = Logic.PaidMap();
            var groups = VisibleOrders().GroupBy(o => (o.WorkType ?? "").Trim()).OrderByDescending(g => g.Count()).ThenBy(g => g.Key);
            foreach (var g in groups)
            {
                var billed = new Dictionary<string, decimal>();
                var got = new Dictionary<string, decimal>();
                foreach (var o in g)
                {
                    decimal p; paid.TryGetValue(o.Id, out p);
                    Add(billed, o.Currency, o.Price);
                    Add(got, o.Currency, p);
                }
                t.Row(g.Key.Length == 0 ? Loc.T("OtherType") : g.Key, g.Count().ToString(), Cur(billed), Cur(got));
            }
            return t;
        }

        Table StatusTable(int year)
        {
            var t = new Table();
            t.Col(Loc.T("Status")); t.Col(Loc.T("Count"), true); t.Col(Loc.T("Price"), true);
            var orders = VisibleOrders().ToList();
            foreach (OrderStatus s in Enum.GetValues(typeof(OrderStatus)))
            {
                var sum = new Dictionary<string, decimal>();
                var list = orders.Where(o => o.Status == s).ToList();
                foreach (var o in list) Add(sum, o.Currency, o.Price);
                t.Row(Loc.Status(s), list.Count.ToString(), Cur(sum));
            }
            return t;
        }

        Table PricesTable(int year)
        {
            var t = new Table();
            t.Col(Loc.T("Service")); t.Col(Loc.T("Format")); t.Col(Loc.T("Price"), true); t.Col(Loc.T("Note"));
            foreach (var p in Store.Data.Prices.Where(x => Money.Visible(x.Currency)).OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
                t.Row(p.Name, p.Format, Money.Fmt(p.Price, p.Currency), p.Note);
            return t;
        }

        Table MonthsTable(int year)
        {
            var t = new Table();
            t.Col(year == 0 ? Loc.T("Year") : Loc.T("Month"));
            t.Col(Loc.Kind(EntryKind.Income), true); t.Col(Loc.Kind(EntryKind.Prepayment), true);
            t.Col(Loc.Kind(EntryKind.Expense), true); t.Col(Loc.T("Profit"), true);
            var codes = Money.Present();
            Func<Func<string, Totals>, Func<Totals, decimal>, string> M = (tot, f) => Money.Multi(codes, c => f(tot(c)), " \u00B7 ");
            if (year == 0)
            {
                foreach (int y in Logic.Years().OrderByDescending(v => v))
                {
                    int yy = y;
                    Func<string, Totals> tot = c => Logic.TotalsFor(yy, null, null, c);
                    t.Row(y.ToString(), M(tot, x => x.Income), M(tot, x => x.Prepayments), M(tot, x => x.Expenses), M(tot, x => x.Profit));
                }
            }
            else
            {
                for (int m = 1; m <= 12; m++)
                {
                    int mm = m;
                    Func<string, Totals> tot = c => Logic.TotalsFor(year, mm, null, c);
                    string name = Loc.Culture.DateTimeFormat.GetMonthName(m);
                    t.Row(char.ToUpper(name[0], Loc.Culture) + name.Substring(1),
                        M(tot, x => x.Income), M(tot, x => x.Prepayments), M(tot, x => x.Expenses), M(tot, x => x.Profit));
                }
            }
            return t;
        }

        Table JournalTable(int year)
        {
            var t = new Table();
            t.Col(Loc.T("Date")); t.Col(Loc.T("Type")); t.Col(Loc.T("Order")); t.Col(Loc.T("Client"));
            t.Col(Loc.T("Amount"), true); t.Col(Loc.T("Note"));
            var list = Store.Data.Entries.Where(e => Money.Visible(e.Currency) && (year == 0 || e.Date.Year == year))
                .OrderByDescending(e => e.Date).ThenByDescending(e => e.Id);
            foreach (var e in list)
            {
                var o = Logic.FindOrder(e.OrderId);
                t.Row(Loc.Date(e.Date), Loc.Kind(e.Kind), o == null ? "" : o.Title, o == null ? "" : Logic.ClientName(o.ClientId),
                    (e.Kind == EntryKind.Expense ? "\u2212" : "") + Money.Fmt(e.Amount, e.Currency), e.Note);
            }
            return t;
        }
    }
}
