using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SOM
{
    public class GalleryRow
    {
        public GalleryItem Item { get; set; }
        public ImageSource Thumb { get; set; }
        public string Ext { get; set; }
        public string Caption { get; set; }
        public string Sub { get; set; }
    }

    public partial class GalleryPage : UserControl
    {
        readonly bool ready;
        readonly string selectId;

        public GalleryPage(string selectId)
        {
            InitializeComponent();
            this.selectId = selectId;
            LblSearch.Text = Loc.T("Search") + ":";
            BtnAdd.Content = Loc.T("AddFiles");
            BtnOpen.Content = Loc.T("Open");
            BtnFolder.Content = Loc.T("ShowInFolder");
            BtnProps.Content = Loc.T("FileProperties");
            BtnDel.Content = Loc.T("Delete");

            var cats = new List<Opt> { new Opt(Loc.T("AllCategories"), "all") };
            foreach (GalleryCategory c in new[] { GalleryCategory.Reference, GalleryCategory.Sketch, GalleryCategory.Final, GalleryCategory.Other })
                cats.Add(new Opt(Loc.Cat(c), c));
            CbCat.ItemsSource = cats;
            CbCat.SelectedIndex = 0;

            var orders = new List<Opt> { new Opt(Loc.T("AllOrders"), "*"), new Opt(Loc.T("NoOrder"), "") };
            foreach (var o in Store.Data.Orders.OrderByDescending(x => x.Created))
            {
                string cl = Logic.ClientName(o.ClientId);
                orders.Add(new Opt(o.Title + (cl.Length > 0 ? " — " + cl : ""), o.Id));
            }
            CbOrder.ItemsSource = orders;
            CbOrder.SelectedIndex = 0;

            ready = true;
            Refresh();
        }

        void Refresh()
        {
            if (!ready) return;
            object cat = CbCat.SelectedValue;
            string order = CbOrder.SelectedValue as string ?? "*";
            var tokens = TbSearch.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string keep = SelectedItem() == null ? selectId : SelectedItem().Id;

            var rows = new List<GalleryRow>();
            foreach (var g in Store.Data.Gallery.OrderByDescending(x => x.Added))
            {
                if (cat is GalleryCategory && g.Category != (GalleryCategory)cat) continue;
                if (order != "*" && (g.OrderId ?? "") != order) continue;
                string ot = Logic.OrderTitle(g.OrderId);
                if (tokens.Length > 0)
                {
                    string h = g.FileName + " " + Loc.Cat(g.Category) + " " + ot;
                    if (!tokens.All(t => h.IndexOf(t, StringComparison.CurrentCultureIgnoreCase) >= 0)) continue;
                }
                string path = Store.PathOf(g);
                rows.Add(new GalleryRow
                {
                    Item = g,
                    Thumb = Ui.IsImage(g.FileName) && File.Exists(path) ? Ui.Thumb(path, 164) : null,
                    Ext = Path.GetExtension(g.FileName).TrimStart('.').ToUpperInvariant(),
                    Caption = g.FileName,
                    Sub = Loc.Cat(g.Category) + (ot.Length > 0 ? " · " + ot : "")
                });
            }
            Lb.ItemsSource = rows;
            if (keep != null)
            {
                Lb.SelectedItem = rows.FirstOrDefault(r => r.Item.Id == keep);
                if (Lb.SelectedItem != null) Lb.ScrollIntoView(Lb.SelectedItem);
            }
            TxtFooter.Text = Loc.F("GalleryFooter", rows.Count);
        }

        GalleryItem SelectedItem()
        {
            var r = Lb.SelectedItem as GalleryRow;
            return r == null ? null : r.Item;
        }

        void Filter_Changed(object sender, RoutedEventArgs e) { Refresh(); }

        // ---------- adding ----------

        void ImportPaths(IEnumerable<string> paths)
        {
            var files = paths.Where(File.Exists).ToList();
            if (files.Count == 0) return;

            // preselect from the current filters
            GalleryCategory cat = CbCat.SelectedValue is GalleryCategory ? (GalleryCategory)CbCat.SelectedValue : GalleryCategory.Reference;
            string order = CbOrder.SelectedValue as string;
            if (order == "*") order = null;

            GalleryCategory pickedCat;
            string pickedOrder;
            if (!FileTargetWindow.Ask(Ui.Owner, cat, order, out pickedCat, out pickedOrder)) return;

            foreach (string p in files)
            {
                try
                {
                    Store.Data.Gallery.Add(Store.ImportFile(p, pickedCat, pickedOrder));
                }
                catch (Exception ex)
                {
                    Dialogs.Info(Ui.Owner, ex.Message);
                }
            }
            Store.Save();
            Refresh();
        }

        void Add_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Multiselect = true };
            if (dlg.ShowDialog(Ui.Owner) != true) return;
            ImportPaths(dlg.FileNames);
        }

        void Page_Drop(object sender, DragEventArgs e)
        {
            var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths != null) ImportPaths(paths);
        }

        // ---------- actions ----------

        void Open_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedItem();
            if (g != null) Ui.OpenFile(Store.PathOf(g));
        }

        void Folder_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedItem();
            if (g != null) Ui.ShowInFolder(Store.PathOf(g));
        }

        void Props_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedItem();
            if (g == null) return;
            GalleryCategory cat;
            string order;
            if (!FileTargetWindow.Ask(Ui.Owner, g.Category, g.OrderId, out cat, out order)) return;
            g.Category = cat;
            g.OrderId = order;
            Store.Save();
            Refresh();
        }

        void Del_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedItem();
            if (g == null) return;
            if (!Dialogs.Confirm(Ui.Owner, Loc.F("ConfirmDeleteFile", g.FileName))) return;
            Logic.DeleteGalleryItem(g);
            Refresh();
        }
    }
}
