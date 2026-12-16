using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SOM
{
    public partial class OrdersPage : UserControl
    {
        readonly bool ready;

        public OrdersPage()
        {
            InitializeComponent();
            BtnNew.Content = Loc.T("NewOrder");
            BtnEdit.Content = Loc.T("Edit");
            BtnDup.Content = Loc.T("Duplicate");
            BtnDel.Content = Loc.T("Delete");

            var statuses = new List<Opt> { new Opt(Loc.T("AllStatuses"), "all") };
            foreach (OrderStatus s in Enum.GetValues(typeof(OrderStatus))) statuses.Add(new Opt(Loc.Status(s), s));
            CbStatus.ItemsSource = statuses;
            CbStatus.SelectedIndex = 0;

            Ui.AddOrderColumns(Dg, true);
            ready = true;
            Refresh();
        }

        void Refresh()
        {
            if (!ready) return;
            string selectedId = SelectedOrder() == null ? null : SelectedOrder().Id;
            var today = DateTime.Today;
            var paid = Logic.PaidMap();
            var tokens = TbSearch.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            object st = CbStatus.SelectedValue;

            var rows = new List<OrderRow>();
            foreach (var o in Store.Data.Orders.OrderByDescending(x => x.Created))
            {
                if (!Money.Visible(o.Currency)) continue;
                if (st is OrderStatus && o.Status != (OrderStatus)st) continue;
                if (tokens.Length > 0)
                {
                    string h = o.Title + " " + o.WorkType + " " + o.Description + " " + Logic.ClientName(o.ClientId) + " " + Loc.Status(o.Status);
                    bool all = true;
                    foreach (var t in tokens)
                        if (h.IndexOf(t, StringComparison.CurrentCultureIgnoreCase) < 0) { all = false; break; }
                    if (!all) continue;
                }
                var r = OrderRow.From(o, paid, today);
                if (ChkUnpaid.IsChecked == true && (r.RemainingNum <= 0 || o.Status == OrderStatus.Cancelled)) continue;
                rows.Add(r);
            }
            Dg.ItemsSource = rows;
            if (selectedId != null) Dg.SelectedItem = rows.FirstOrDefault(r => r.O.Id == selectedId);
            var codes = Money.Present(rows.Select(r => r.O.Currency));
            TxtFooter.Text = Loc.F("OrdersFooter", rows.Count, Money.Multi(codes, c => rows.Where(r => r.O.Currency == c).Sum(r => r.PriceNum), " / "),
                Money.Multi(codes, c => rows.Where(r => r.O.Currency == c).Sum(r => r.RemainingNum), " / "));
        }

        Order SelectedOrder()
        {
            var row = Dg.SelectedItem as OrderRow;
            return row == null ? null : row.O;
        }

        void Filter_Changed(object sender, RoutedEventArgs e) { Refresh(); }

        void New_Click(object sender, RoutedEventArgs e)
        {
            if (OrderWindow.New(Ui.Owner)) Refresh();
        }

        void Edit_Click(object sender, RoutedEventArgs e)
        {
            var o = SelectedOrder();
            if (o == null) return;
            if (OrderWindow.Edit(Ui.Owner, o.Id)) Refresh();
        }

        void Dup_Click(object sender, RoutedEventArgs e)
        {
            var o = SelectedOrder();
            if (o == null) return;
            var copy = Logic.Duplicate(o);
            Refresh();
            Dg.SelectedItem = Dg.Items.OfType<OrderRow>().FirstOrDefault(r => r.O.Id == copy.Id);
        }

        void Del_Click(object sender, RoutedEventArgs e)
        {
            var o = SelectedOrder();
            if (o == null) return;
            int pays = Store.Data.Entries.Count(x => x.OrderId == o.Id);
            int files = Store.Data.Gallery.Count(x => x.OrderId == o.Id);
            if (!Dialogs.Confirm(Ui.Owner, Loc.F("ConfirmDeleteOrder", o.Title, pays, files))) return;
            Logic.DeleteOrder(o);
            Refresh();
        }
    }
}
