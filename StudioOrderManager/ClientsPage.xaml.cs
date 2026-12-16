using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SOM
{
    public partial class ClientsPage : UserControl
    {
        Client current;
        bool loading;
        readonly bool ready;

        public ClientsPage(string selectId)
        {
            InitializeComponent();
            BtnNew.Content = Loc.T("NewClient");
            BtnDel.Content = Loc.T("Delete");
            BtnNewOrder.Content = Loc.T("NewOrderForClient");
            HdHistory.Text = Loc.T("OrderHistory");
            TxtNone.Text = Loc.T("NoClientSelected");
            TbSearch.ToolTip = Loc.T("Search");
            Ui.AddOrderColumns(DgOrders, false);
            Ui.PassWheel(DgOrders);
            ready = true;
            RefreshList(selectId);
        }

        void RefreshList(string selectId)
        {
            if (!ready) return;
            var tokens = TbSearch.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var list = Store.Data.Clients
                .Where(c =>
                {
                    string h = c.Name + " " + c.Phone + " " + c.Email + " " + c.Social + " " + c.Notes;
                    return tokens.All(t => h.IndexOf(t, StringComparison.CurrentCultureIgnoreCase) >= 0);
                })
                .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            string keep = selectId ?? (current == null ? null : current.Id);
            Lb.ItemsSource = list;
            var sel = list.FirstOrDefault(c => c.Id == keep) ?? (selectId == null ? list.FirstOrDefault() : null);
            Lb.SelectedItem = sel;
            if (sel == null) Load(null);
        }

        void Search_Changed(object sender, TextChangedEventArgs e) { RefreshList(null); }

        void Lb_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var c = Lb.SelectedItem as Client;
            if (c != null) Load(c);
            else if (Lb.Items.Count == 0) Load(null);
        }

        void Load(Client c)
        {
            loading = true;
            current = c;
            CardScroll.Visibility = c == null ? Visibility.Collapsed : Visibility.Visible;
            TxtNone.Visibility = c == null ? Visibility.Visible : Visibility.Collapsed;
            BtnDel.IsEnabled = c != null;
            if (c != null)
            {
                TbName.Text = c.Name;
                TbPhone.Text = c.Phone;
                TbEmail.Text = c.Email;
                TbSocial.Text = c.Social;
                TbNotes.Text = c.Notes;
                RefreshHistory();
            }
            loading = false;
        }

        void RefreshHistory()
        {
            var today = DateTime.Today;
            var paid = Logic.PaidMap();
            var orders = Store.Data.Orders.Where(o => o.ClientId == current.Id && Money.Visible(o.Currency)).OrderByDescending(o => o.Created).ToList();
            DgOrders.ItemsSource = orders.Select(o => OrderRow.From(o, paid, today)).ToList();
            var codes = Money.Present(orders.Select(o => o.Currency));
            Func<string, decimal> total = c => orders.Where(o => o.Currency == c).Sum(o => o.Price);
            Func<string, decimal> got = c => orders.Where(o => o.Currency == c).Sum(o => paid.ContainsKey(o.Id) ? paid[o.Id] : 0);
            TxtStats.Text = Loc.F("ClientStats", orders.Count, Money.Multi(codes, total, " / "), Money.Multi(codes, got, " / "),
                Money.Multi(codes, c => total(c) - got(c), " / "));
        }

        void Field_LostFocus(object sender, RoutedEventArgs e)
        {
            if (loading || current == null) return;
            bool nameChanged = false;
            string name = TbName.Text.Trim();
            if (name.Length == 0) TbName.Text = current.Name;       // a client needs a name
            else if (name != current.Name) { current.Name = name; nameChanged = true; }
            current.Phone = TbPhone.Text.Trim();
            current.Email = TbEmail.Text.Trim();
            current.Social = TbSocial.Text.Trim();
            current.Notes = TbNotes.Text.Trim();
            Store.Save();
            if (nameChanged) RefreshList(current.Id);
        }

        void New_Click(object sender, RoutedEventArgs e)
        {
            string name = Dialogs.Input(Ui.Owner, Loc.T("NewClient"), Loc.T("ClientName"), "");
            if (name == null) return;
            var c = new Client { Name = name };
            Store.Data.Clients.Add(c);
            Store.Save();
            TbSearch.Text = "";
            RefreshList(c.Id);
            TbPhone.Focus();
        }

        void Del_Click(object sender, RoutedEventArgs e)
        {
            if (current == null) return;
            int n = Store.Data.Orders.Count(o => o.ClientId == current.Id);
            if (!Dialogs.Confirm(Ui.Owner, Loc.F("ConfirmDeleteClient", current.Name, n))) return;
            Logic.DeleteClient(current);
            current = null;
            RefreshList(null);
        }

        void NewOrder_Click(object sender, RoutedEventArgs e)
        {
            if (current == null) return;
            if (OrderWindow.New(Ui.Owner, current.Id)) RefreshHistory();
        }

        void Orders_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = DgOrders.SelectedItem as OrderRow;
            if (row == null) return;
            if (OrderWindow.Edit(Ui.Owner, row.O.Id)) RefreshHistory();
        }
    }
}
