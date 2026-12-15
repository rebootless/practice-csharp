using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace SOM
{
    /// <summary>Asks for the category and (optional) order of gallery files.</summary>
    public partial class FileTargetWindow : Window
    {
        public static bool Ask(Window owner, GalleryCategory initCat, string initOrderId,
            out GalleryCategory cat, out string orderId)
        {
            var w = new FileTargetWindow(initCat, initOrderId);
            if (owner != null && owner.IsVisible) w.Owner = owner;
            bool ok = w.ShowDialog() == true;
            cat = ok ? (GalleryCategory)w.CbCat.SelectedValue : initCat;
            string oid = ok ? (string)w.CbOrder.SelectedValue : initOrderId;
            orderId = string.IsNullOrEmpty(oid) ? null : oid;
            return ok;
        }

        FileTargetWindow(GalleryCategory initCat, string initOrderId)
        {
            InitializeComponent();
            Ui.ApplyLang(this);
            BtnCancel.Content = Loc.T("Cancel");

            var cats = new List<Opt>();
            foreach (GalleryCategory c in new[] { GalleryCategory.Reference, GalleryCategory.Sketch, GalleryCategory.Final, GalleryCategory.Other })
                cats.Add(new Opt(Loc.Cat(c), c));
            CbCat.ItemsSource = cats;
            CbCat.SelectedValue = initCat;

            var orders = new List<Opt> { new Opt("—", "") };
            foreach (var o in Store.Data.Orders.OrderByDescending(x => x.Created))
            {
                string cl = Logic.ClientName(o.ClientId);
                orders.Add(new Opt(o.Title + (cl.Length > 0 ? " — " + cl : ""), o.Id));
            }
            CbOrder.ItemsSource = orders;
            CbOrder.SelectedValue = initOrderId ?? "";
            if (CbOrder.SelectedIndex < 0) CbOrder.SelectedIndex = 0;
        }

        void Ok_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}
