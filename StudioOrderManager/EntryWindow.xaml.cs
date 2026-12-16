using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace SOM
{
    public partial class EntryWindow : Window
    {
        readonly FinanceEntry entry;
        readonly bool locked;

        /// <summary>Edits the given entry in place. Returns true if the user pressed OK.</summary>
        public static bool Edit(Window owner, FinanceEntry e, bool orderLocked)
        {
            var w = new EntryWindow(e, orderLocked);
            if (owner != null && owner.IsVisible) w.Owner = owner;
            return w.ShowDialog() == true;
        }

        EntryWindow(FinanceEntry e, bool orderLocked)
        {
            InitializeComponent();
            Ui.ApplyLang(this);
            entry = e;
            locked = orderLocked;
            BtnCancel.Content = Loc.T("Cancel");

            var kinds = new List<Opt>();
            if (orderLocked)
            {
                kinds.Add(new Opt(Loc.Kind(EntryKind.Prepayment), EntryKind.Prepayment));
                kinds.Add(new Opt(Loc.Kind(EntryKind.Income), EntryKind.Income));
            }
            else
            {
                kinds.Add(new Opt(Loc.Kind(EntryKind.Income), EntryKind.Income));
                kinds.Add(new Opt(Loc.Kind(EntryKind.Prepayment), EntryKind.Prepayment));
                kinds.Add(new Opt(Loc.Kind(EntryKind.Expense), EntryKind.Expense));
            }
            CbKind.ItemsSource = kinds;
            CbKind.SelectedValue = e.Kind;
            if (CbKind.SelectedIndex < 0) CbKind.SelectedIndex = 0;

            var orders = new List<Opt> { new Opt("—", "") };
            foreach (var o in Store.Data.Orders.OrderByDescending(x => x.Created))
            {
                string c = Logic.ClientName(o.ClientId);
                orders.Add(new Opt(o.Title + (c.Length > 0 ? " — " + c : ""), o.Id));
            }
            CbOrder.ItemsSource = orders;
            CbOrder.SelectedValue = e.OrderId ?? "";
            if (CbOrder.SelectedIndex < 0) CbOrder.SelectedIndex = 0;
            CbOrder.IsEnabled = !orderLocked;

            CbCur.ItemsSource = Money.Codes;
            CbCur.SelectedItem = Array.IndexOf(Money.Codes, e.Currency) >= 0 ? e.Currency : Money.Def;
            SyncCurrency();
            CbOrder.SelectionChanged += (s, ev) => SyncCurrency();

            DpDate.SelectedDate = e.Date;
            TbAmount.Text = e.Amount > 0 ? e.Amount.ToString("0.##", Loc.Culture) : "";
            TbNote.Text = e.Note;
            Loaded += (s, ev) => { TbAmount.Focus(); TbAmount.SelectAll(); };
        }

        /// <summary>A payment of an order is always in the order's currency.</summary>
        void SyncCurrency()
        {
            var o = Logic.FindOrder((string)CbOrder.SelectedValue);
            if (o != null) { CbCur.SelectedItem = o.Currency; CbCur.IsEnabled = false; }
            else CbCur.IsEnabled = !locked;
        }

        void Ok_Click(object sender, RoutedEventArgs ev)
        {
            decimal amount;
            if (!Money.TryParse(TbAmount.Text, out amount) || amount <= 0)
            {
                Dialogs.Info(this, Loc.T("EnterAmount"));
                TbAmount.Focus();
                return;
            }
            entry.Kind = (EntryKind)CbKind.SelectedValue;
            entry.Date = (DpDate.SelectedDate ?? DateTime.Today).Date;
            entry.Amount = amount;
            entry.Currency = (string)CbCur.SelectedItem ?? Money.Def;
            string oid = (string)CbOrder.SelectedValue;
            entry.OrderId = string.IsNullOrEmpty(oid) ? null : oid;
            entry.Note = TbNote.Text.Trim();
            DialogResult = true;
        }
    }
}
