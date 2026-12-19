using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SOM
{
    public partial class OrderWindow : Window
    {
        class PayRow
        {
            public FinanceEntry E { get; set; }
            public string Date { get; set; }
            public string Kind { get; set; }
            public string Amount { get; set; }
            public string Note { get; set; }
        }

        class FileRow
        {
            public GalleryItem Item { get; set; }
            public string Text { get; set; }
        }

        readonly Order order;
        readonly bool isNew;
        readonly List<FinanceEntry> pays;      // working copies of this order's payments
        readonly List<GalleryItem> files;      // working list of attached files
        readonly List<GalleryItem> addedFiles = new List<GalleryItem>();   // copied during this session
        readonly List<string> links;

        public static bool Edit(Window owner, string orderId)
        {
            var o = Logic.FindOrder(orderId);
            if (o == null) return false;
            var w = new OrderWindow(o.Clone(), false);
            if (owner != null && owner.IsVisible) w.Owner = owner;
            return w.ShowDialog() == true;
        }

        public static bool New(Window owner, string clientId = null)
        {
            var w = new OrderWindow(new Order { ClientId = clientId }, true);
            if (owner != null && owner.IsVisible) w.Owner = owner;
            return w.ShowDialog() == true;
        }

        OrderWindow(Order o, bool isNew)
        {
            InitializeComponent();
            Ui.ApplyLang(this);
            order = o;
            this.isNew = isNew;
            links = new List<string>(o.Links);
            pays = Store.Data.Entries.Where(e => e.OrderId == o.Id && e.Kind != EntryKind.Expense).Select(e => e.Clone()).ToList();
            files = Store.Data.Gallery.Where(g => g.OrderId == o.Id).Select(g => g.Clone()).ToList();

            // texts
            BtnOk.Content = Loc.T("Save");
            BtnCancel.Content = Loc.T("Cancel");
            LblPrice.Text = Loc.T("Price");
            BtnAddLink.Content = Loc.T("Add");
            BtnOpenLink.Content = Loc.T("Open");
            BtnRemoveLink.Content = Loc.T("Remove");
            BtnAddPay.Content = Loc.T("AddPayment");
            BtnEditPay.Content = Loc.T("Edit");
            BtnDelPay.Content = Loc.T("Delete");
            BtnAddFile.Content = Loc.T("AddFiles");
            BtnOpenFile.Content = Loc.T("Open");
            BtnRemoveFile.Content = Loc.T("Remove");
            Title = isNew ? Loc.T("NewOrder") : Loc.T("OrderCard");

            DgPay.Columns.Add(Ui.Col("Date", "Date"));
            DgPay.Columns.Add(Ui.Col("Type", "Kind"));
            DgPay.Columns.Add(Ui.Col("Amount", "Amount", null, 0, true));
            DgPay.Columns.Add(Ui.Col("Note", "Note", null, 1));

            // combos
            CbCurrency.ItemsSource = Money.Codes;
            CbCurrency.SelectedItem = Array.IndexOf(Money.Codes, o.Currency) >= 0 ? o.Currency : Money.Def;
            CbClient.ItemsSource = Store.Data.Clients.OrderBy(c => c.Name).Select(c => c.Name).ToList();
            CbStatus.ItemsSource = Enum.GetValues(typeof(OrderStatus)).Cast<OrderStatus>().Select(s => new Opt(Loc.Status(s), s)).ToList();
            CbCat.ItemsSource = new[] { GalleryCategory.Reference, GalleryCategory.Sketch, GalleryCategory.Final, GalleryCategory.Other }
                .Select(c => new Opt(Loc.Cat(c), c)).ToList();
            CbCat.SelectedIndex = 0;

            // fields
            TbTitle.Text = o.Title;
            CbClient.Text = Logic.ClientName(o.ClientId);
            FillServices(o.WorkType, null);
            CbStatus.SelectedValue = o.Status;
            DpStart.SelectedDate = o.StartDate;
            DpEnd.SelectedDate = o.EndDate;
            CpColor.Hex = o.Color;
            TbPrice.Text = o.Price > 0 ? o.Price.ToString("0.##", Loc.Culture) : "";
            TbDesc.Text = o.Description;

            RefreshLinks();
            RefreshPays();
            RefreshFiles();
            Loaded += (s, e) => { TbTitle.Focus(); };
            Closing += (s, e) =>
            {
                // cancelled: remove files that were copied into the data folder during this session
                if (DialogResult != true)
                    foreach (var f in addedFiles) Store.DeleteStoredFile(f);
            };
        }

        // ---------- service (from the price list) ----------

        class ServiceOpt
        {
            public string Text { get; set; }
            public string Name;
            public PriceItem P;
            public bool IsNew;
            public override string ToString() { return Text; }
        }

        string currentType = "";
        bool loadingType;

        void FillServices(string select, PriceItem pick)
        {
            var items = new List<ServiceOpt> { new ServiceOpt { Text = Loc.T("NoService"), Name = "" } };
            foreach (var p in Store.Data.Prices.Where(x => !string.IsNullOrWhiteSpace(x.Name)).OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
                items.Add(new ServiceOpt
                {
                    P = p, Name = p.Name.Trim(),
                    Text = p.Name.Trim() + (string.IsNullOrWhiteSpace(p.Format) ? "" : " \u00B7 " + p.Format.Trim()) + " \u2014 " + Money.Fmt(p.Price, p.Currency)
                });
            select = select ?? "";
            if (select.Length > 0 && !items.Any(i => i.Name == select)) items.Insert(1, new ServiceOpt { Name = select, Text = select });   // value of an old order that is not in the price list
            items.Add(new ServiceOpt { IsNew = true, Text = Loc.T("NewPriceItem") });
            loadingType = true;
            CbType.ItemsSource = items;
            CbType.SelectedItem = (pick != null ? items.FirstOrDefault(i => i.P == pick) : null) ?? items.FirstOrDefault(i => !i.IsNew && i.Name == select) ?? items[0];
            currentType = ((ServiceOpt)CbType.SelectedItem).Name;
            loadingType = false;
        }

        void ApplyPrice(PriceItem p)
        {
            // the order keeps its own copy of the price: later edits in the price list never touch it
            if (pays != null && pays.Count > 0 && p.Currency != Cur) return;
            if (pays == null || pays.Count == 0) CbCurrency.SelectedItem = p.Currency;
            TbPrice.Text = p.Price > 0 ? p.Price.ToString("0.##", Loc.Culture) : "";
        }

        void Type_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (loadingType) return;
            var o = CbType.SelectedItem as ServiceOpt;
            if (o == null) return;
            if (o.IsNew)
            {
                var np = PriceWindow.Create(this);
                if (np == null) { FillServices(currentType, null); return; }
                FillServices(np.Name, np);
                ApplyPrice(np);
                return;
            }
            currentType = o.Name;
            if (o.P != null) ApplyPrice(o.P);
        }

        string Cur { get { return (string)CbCurrency.SelectedItem ?? Money.Def; } }

        void Currency_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (pays == null) return;
            UpdateSummary();
        }

        // ---------- summary ----------

        void UpdateSummary()
        {
            decimal price;
            Money.TryParse(TbPrice.Text, out price);
            decimal paid = pays.Sum(p => p.Amount);
            TxtSummary.Text = Loc.F("OrderSummary", Money.Fmt(price, Cur), Money.Fmt(paid, Cur), Money.Fmt(price - paid, Cur));
        }

        void Price_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (pays == null) return;
            UpdateSummary();
        }

        // ---------- links ----------

        void RefreshLinks()
        {
            LbLinks.ItemsSource = null;
            LbLinks.ItemsSource = links.ToList();
        }

        void AddLink_Click(object sender, RoutedEventArgs e)
        {
            string t = TbLink.Text.Trim();
            if (t.Length == 0) return;
            links.Add(t);
            TbLink.Text = "";
            RefreshLinks();
        }

        void TbLink_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) { AddLink_Click(sender, e); e.Handled = true; }
        }

        void OpenLink_Click(object sender, RoutedEventArgs e)
        {
            var s = LbLinks.SelectedItem as string;
            if (s != null) Ui.OpenUrl(s);
        }

        void RemoveLink_Click(object sender, RoutedEventArgs e)
        {
            var s = LbLinks.SelectedItem as string;
            if (s == null) return;
            links.Remove(s);
            RefreshLinks();
        }

        // ---------- payments ----------

        void RefreshPays()
        {
            DgPay.ItemsSource = pays.OrderBy(p => p.Date).Select(p => new PayRow
            {
                E = p,
                Date = Loc.Date(p.Date),
                Kind = Loc.Kind(p.Kind),
                Amount = Money.Fmt(p.Amount, Cur),
                Note = p.Note
            }).ToList();
            CbCurrency.IsEnabled = pays.Count == 0;   // payments are in the order's currency
            UpdateSummary();
        }

        void AddPay_Click(object sender, RoutedEventArgs e)
        {
            decimal price;
            Money.TryParse(TbPrice.Text, out price);
            decimal rem = price - pays.Sum(p => p.Amount);
            var en = new FinanceEntry
            {
                OrderId = order.Id,
                Currency = Cur,
                Kind = pays.Count == 0 ? EntryKind.Prepayment : EntryKind.Income,
                Amount = rem > 0 ? rem : 0
            };
            if (EntryWindow.Edit(this, en, true))
            {
                pays.Add(en);
                RefreshPays();
            }
        }

        void EditPay_Click(object sender, RoutedEventArgs e)
        {
            var row = DgPay.SelectedItem as PayRow;
            if (row == null) return;
            var copy = row.E.Clone();
            if (EntryWindow.Edit(this, copy, true))
            {
                int i = pays.IndexOf(row.E);
                pays[i] = copy;
                RefreshPays();
            }
        }

        void DelPay_Click(object sender, RoutedEventArgs e)
        {
            var row = DgPay.SelectedItem as PayRow;
            if (row == null) return;
            if (!Dialogs.Confirm(this, Loc.T("ConfirmDeletePayment"))) return;
            pays.Remove(row.E);
            RefreshPays();
        }

        // ---------- files ----------

        void RefreshFiles()
        {
            LbFiles.ItemsSource = files.Select(f => new FileRow
            {
                Item = f,
                Text = f.FileName + "   [" + Loc.Cat(f.Category) + "]"
            }).ToList();
        }

        void AddFile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Multiselect = true };
            if (dlg.ShowDialog(this) != true) return;
            var cat = (GalleryCategory)CbCat.SelectedValue;
            foreach (string path in dlg.FileNames)
            {
                try
                {
                    var it = Store.ImportFile(path, cat, order.Id);
                    files.Add(it);
                    addedFiles.Add(it);
                }
                catch (Exception ex)
                {
                    Dialogs.Info(this, ex.Message);
                }
            }
            RefreshFiles();
        }

        void OpenFile_Click(object sender, RoutedEventArgs e)
        {
            var row = LbFiles.SelectedItem as FileRow;
            if (row != null) Ui.OpenFile(Store.PathOf(row.Item));
        }

        void RemoveFile_Click(object sender, RoutedEventArgs e)
        {
            var row = LbFiles.SelectedItem as FileRow;
            if (row == null) return;
            if (!Dialogs.Confirm(this, Loc.F("ConfirmDeleteFile", row.Item.FileName))) return;
            files.RemoveAll(f => f.Id == row.Item.Id);
            var added = addedFiles.FirstOrDefault(f => f.Id == row.Item.Id);
            if (added != null)
            {
                Store.DeleteStoredFile(added);   // never saved, remove right away
                addedFiles.Remove(added);
            }
            RefreshFiles();
        }

        // ---------- save ----------

        void Ok_Click(object sender, RoutedEventArgs e)
        {
            string title = TbTitle.Text.Trim();
            if (title.Length == 0)
            {
                Dialogs.Info(this, Loc.T("EnterTitle"));
                TbTitle.Focus();
                return;
            }
            decimal price = 0;
            if (TbPrice.Text.Trim().Length > 0 && (!Money.TryParse(TbPrice.Text, out price) || price < 0))
            {
                Dialogs.Info(this, Loc.T("EnterAmount"));
                TbPrice.Focus();
                return;
            }

            var start = DpStart.SelectedDate;
            var endD = DpEnd.SelectedDate;
            if (start.HasValue && endD.HasValue && endD.Value.Date < start.Value.Date)
            {
                Dialogs.Info(this, Loc.T("EndBeforeStart"));
                DpEnd.Focus();
                return;
            }

            var db = Store.Data;
            order.Title = title;
            order.ClientId = Logic.ClientIdForName(CbClient.Text);
            order.WorkType = currentType ?? "";
            order.Description = TbDesc.Text.Trim();
            order.Price = price;
            order.Currency = Cur;
            foreach (var p in pays) p.Currency = Cur;
            order.StartDate = DpStart.SelectedDate.HasValue ? (DateTime?)DpStart.SelectedDate.Value.Date : null;
            order.EndDate = DpEnd.SelectedDate.HasValue ? (DateTime?)DpEnd.SelectedDate.Value.Date : null;
            order.Status = (OrderStatus)CbStatus.SelectedValue;
            order.Color = CpColor.Hex;
            order.Links = new List<string>(links);

            if (isNew) db.Orders.Add(order);
            else
            {
                int i = db.Orders.FindIndex(x => x.Id == order.Id);
                if (i >= 0) db.Orders[i] = order; else db.Orders.Add(order);
            }

            // payments (expenses linked to the order are left untouched)
            db.Entries.RemoveAll(x => x.OrderId == order.Id && x.Kind != EntryKind.Expense);
            db.Entries.AddRange(pays);

            // files
            var removed = db.Gallery.Where(g => g.OrderId == order.Id && !files.Any(f => f.Id == g.Id)).ToList();
            foreach (var g in removed) { Store.DeleteStoredFile(g); db.Gallery.Remove(g); }
            foreach (var f in addedFiles) if (files.Any(x => x.Id == f.Id)) db.Gallery.Add(f);

            Store.Save();
            DialogResult = true;
        }
    }
}
