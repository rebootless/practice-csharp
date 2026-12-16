using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SOM
{
    public partial class DashboardPage : UserControl
    {
        public DashboardPage()
        {
            InitializeComponent();
            var today = DateTime.Today;
            var db = Store.Data;
            var paid = Logic.PaidMap();

            var active = db.Orders.Where(o => Logic.IsActive(o) && Money.Visible(o.Currency)).ToList();
            int overdue = active.Count(o => Logic.StateOf(o, today) == DeadlineState.Overdue);
            int soon = active.Count(o => { var s = Logic.StateOf(o, today); return s == DeadlineState.Today || s == DeadlineState.Soon; });
            var codes = Money.Present();
            Func<Func<string, decimal>, string> M = f => Money.Multi(codes, f, "\n");
            Func<string, Totals> mon = c => Logic.TotalsFor(today.Year, today.Month, null, c);
            Func<string, Totals> yr = c => Logic.TotalsFor(today.Year, null, null, c);
            Func<string, Totals> all = c => Logic.TotalsAll(c);

            Cards.Children.Add(Ui.Card(Loc.T("ActiveOrders"), active.Count.ToString()));
            Cards.Children.Add(Ui.Card(Loc.T("Overdue"), overdue.ToString(), overdue > 0 ? Ui.B("DangerBrush") : null));
            Cards.Children.Add(Ui.Card(Loc.T("DueSoon"), soon.ToString()));
            Cards.Children.Add(Ui.Card(Loc.T("Outstanding"), M(c => active.Where(o => o.Currency == c)
                .Sum(o => Math.Max(0, o.Price - (paid.ContainsKey(o.Id) ? paid[o.Id] : 0))))));
            Cards.Children.Add(Ui.Card(Loc.T("MonthReceived"), M(c => mon(c).Received)));
            Cards.Children.Add(Ui.Card(Loc.T("MonthProfit"), M(c => mon(c).Profit), Ui.ProfitBrush(codes.Select(c => mon(c).Profit))));
            Cards.Children.Add(Ui.Card(Loc.T("TotalProfit"), M(c => all(c).Profit), Ui.ProfitBrush(codes.Select(c => all(c).Profit))));
            Cards.Children.Add(Ui.Card(Loc.T("YearProfit"), M(c => yr(c).Profit), Ui.ProfitBrush(codes.Select(c => yr(c).Profit))));

            DgUpcoming.Columns.Add(Ui.Col("Deadline", "Deadline", "DeadlineSort"));
            DgUpcoming.Columns.Add(Ui.Col("Title", "Title", null, 2));
            DgUpcoming.Columns.Add(Ui.Col("Client", "Client", null, 1));
            DgUpcoming.Columns.Add(Ui.Col("Remaining", "Remaining", "RemainingNum", 0, true));
            DgUpcoming.ItemsSource = active.Where(o => o.Deadline.HasValue)
                .OrderBy(o => o.Deadline.Value).Take(8)
                .Select(o => OrderRow.From(o, paid, today)).ToList();

            DgRecent.Columns.Add(Ui.Col("Title", "Title", null, 2));
            DgRecent.Columns.Add(Ui.Col("Client", "Client", null, 1));
            DgRecent.Columns.Add(Ui.Col("Status", "Status"));
            DgRecent.Columns.Add(Ui.Col("Price", "Price", "PriceNum", 0, true));
            DgRecent.ItemsSource = db.Orders.Where(o => Money.Visible(o.Currency)).OrderByDescending(o => o.Created).Take(8)
                .Select(o => OrderRow.From(o, paid, today)).ToList();

            Ui.PassWheel(DgUpcoming);
            Ui.PassWheel(DgRecent);
        }

        void Grid_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = ((DataGrid)sender).SelectedItem as OrderRow;
            if (row == null) return;
            if (OrderWindow.Edit(Ui.Owner, row.O.Id)) MainWindow.Instance.RefreshPage();
        }
    }
}
