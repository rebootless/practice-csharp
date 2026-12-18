using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SOM
{
    /// <summary>Results of the global search box (orders, clients, gallery, finance, price list, tables).</summary>
    public partial class SearchPage : UserControl
    {
        class HitRow
        {
            public SearchHit Hit { get; set; }
            public string Section { get; set; }
            public string Title { get; set; }
            public string Detail { get; set; }
        }

        readonly TextBox box;

        public SearchPage(TextBox box)
        {
            InitializeComponent();
            this.box = box;
            Dg.Columns.Add(Ui.Col("Section", "Section"));
            Dg.Columns.Add(Ui.Col("Title", "Title", null, 1));
            Dg.Columns.Add(Ui.Col("Details", "Detail", null, 2));
        }

        public void Run()
        {
            string q = box.Text.Trim();
            var hits = Logic.Search(q);
            TxtHead.Text = Loc.F("SearchResults", q, hits.Count);
            Dg.ItemsSource = hits.Select(h => new HitRow
            {
                Hit = h,
                Section = Loc.T("Hit_" + h.Type),
                Title = h.Title,
                Detail = h.Detail
            }).ToList();
        }

        void Dg_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) { OpenSelected(); e.Handled = true; }
        }

        void Dg_DoubleClick(object sender, MouseButtonEventArgs e) { OpenSelected(); }

        void OpenSelected()
        {
            var row = Dg.SelectedItem as HitRow;
            if (row == null) return;
            var h = row.Hit;
            switch (h.Type)
            {
                case "order":
                    if (OrderWindow.Edit(Ui.Owner, h.Id)) Run();
                    break;
                case "client": MainWindow.Instance.Open("clients", h.Id); break;
                case "gallery": MainWindow.Instance.Open("gallery", h.Id); break;
                case "finance": MainWindow.Instance.Open("finance", h.Id); break;
                case "price": MainWindow.Instance.Open("prices"); break;
                case "note": MainWindow.Instance.Open("calendar", h.Id); break;
            }
        }
    }
}
