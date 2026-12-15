using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace SOM
{
    public partial class MainWindow : Window
    {
        public static MainWindow Instance { get; private set; }

        static readonly string[] Pages = { "dashboard", "orders", "calendar", "finance", "clients", "gallery", "prices", "tables", "settings" };

        string currentPage = "dashboard";
        bool building;
        DispatcherTimer timer;

        public MainWindow()
        {
            InitializeComponent();
            Instance = this;
            building = true;
            ApplyLanguage();
            building = false;

            Loc.LanguageChanged += () => { ApplyLanguage(); Open(currentPage); };
            Store.Changed += RefreshNotifications;

            // In-app reminders only: re-check once in a while (e.g. when the day changes while the app is open).
            timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(5) };
            timer.Tick += (s, e) => RefreshNotifications();
            timer.Start();

            Open("dashboard");

            ContentRendered += (s, e) =>
            {
                if (Logic.Notifications(DateTime.Today).Count > 0) NotifPopup.IsOpen = true;
            };
        }

        // ---------- language / chrome ----------

        void ApplyLanguage()
        {
            Ui.ApplyLang(this);
            building = true;
            Nav.Items.Clear();
            foreach (var p in Pages)
                Nav.Items.Add(new ListBoxItem { Content = Loc.T("Nav_" + p), Tag = p, Padding = new Thickness(12, 9, 12, 9), FontSize = 14 });
            building = false;
            SearchLabel.Text = Loc.T("Search") + ":";
            BtnLang.Content = Loc.Language == "en" ? "RU" : "EN";
            BtnLang.ToolTip = Loc.T("SwitchLanguage");
            BtnDismissAll.Content = Loc.T("DismissAll");
            NotifHeader.Text = Loc.T("Notifications");
            RefreshNotifications();
        }

        void Lang_Click(object sender, RoutedEventArgs e)
        {
            Loc.Change(Loc.Language == "en" ? "ru" : "en");
        }

        // ---------- navigation ----------

        void Nav_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (building) return;
            var item = Nav.SelectedItem as ListBoxItem;
            if (item == null) return;
            Open((string)item.Tag);
        }

        /// <summary>Show a page (a fresh instance, so data is always current). id optionally selects a record.</summary>
        public void Open(string page, string id = null)
        {
            currentPage = page;
            building = true;
            foreach (ListBoxItem it in Nav.Items) if ((string)it.Tag == page) Nav.SelectedItem = it;
            if (SearchBox.Text.Length > 0) SearchBox.Text = "";
            building = false;

            UIElement content;
            switch (page)
            {
                case "orders": content = new OrdersPage(); break;
                case "calendar": content = new CalendarPage(); break;
                case "finance": content = new FinancePage(id); break;
                case "clients": content = new ClientsPage(id); break;
                case "gallery": content = new GalleryPage(id); break;
                case "prices": content = new PricesPage(); break;
                case "tables": content = new TablesPage(id); break;
                case "settings": content = new SettingsPage(); break;
                default: content = new DashboardPage(); break;
            }
            Host.Content = content;
        }

        public void RefreshPage()
        {
            if (Host.Content is SearchPage) ((SearchPage)Host.Content).Run();
            else Open(currentPage);
        }

        // ---------- global search ----------

        void Search_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (building) return;
            string q = SearchBox.Text.Trim();
            var sp = Host.Content as SearchPage;
            if (q.Length == 0)
            {
                if (sp != null) Open(currentPage);
                return;
            }
            if (sp == null)
            {
                building = true;
                Nav.SelectedItem = null;
                building = false;
                sp = new SearchPage(SearchBox);
                Host.Content = sp;
            }
            sp.Run();
        }

        void Search_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) SearchBox.Text = "";
        }

        // ---------- in-app notifications ----------

        void Notif_Click(object sender, RoutedEventArgs e)
        {
            NotifPopup.IsOpen = !NotifPopup.IsOpen;
        }

        void RefreshNotifications()
        {
            var list = Logic.Notifications(DateTime.Today);
            BtnNotif.Content = Loc.T("Notifications") + " (" + list.Count + ")";
            BtnNotif.FontWeight = list.Count > 0 ? FontWeights.Bold : FontWeights.Normal;
            NotifEmpty.Text = Loc.T("NoNotifications");
            NotifEmpty.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            BtnDismissAll.Visibility = list.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

            NotifList.Children.Clear();
            foreach (var n in list)
            {
                var order = Logic.FindOrder(n.OrderId);
                if (order == null) continue;
                var note = n;

                string head;
                Brush bg;
                if (n.State == DeadlineState.Overdue) { head = Loc.F("Notif_Overdue", -n.Days); bg = new SolidColorBrush(Color.FromRgb(0xFF, 0xD6, 0xD6)); }
                else if (n.State == DeadlineState.Today) { head = Loc.T("Notif_Today"); bg = new SolidColorBrush(Color.FromRgb(0xFF, 0xE2, 0xB8)); }
                else { head = Loc.F("Notif_Soon", n.Days); bg = new SolidColorBrush(Color.FromRgb(0xFF, 0xF7, 0xC2)); }

                string client = Logic.ClientName(order.ClientId);
                var text = new StackPanel();
                text.Children.Add(new TextBlock { Text = head + " · " + n.Deadline.ToString("d", Loc.Culture), FontWeight = FontWeights.SemiBold });
                text.Children.Add(new TextBlock
                {
                    Text = order.Title + (client.Length > 0 ? " — " + client : ""),
                    TextWrapping = TextWrapping.Wrap
                });

                var open = new Button { Content = Loc.T("Open"), Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 4, 0) };
                open.Click += (s, ev) =>
                {
                    NotifPopup.IsOpen = false;
                    if (OrderWindow.Edit(this, note.OrderId)) RefreshPage();
                };
                var dismiss = new Button { Content = "×", ToolTip = Loc.T("Dismiss"), Padding = new Thickness(7, 3, 7, 3), Margin = new Thickness(0) };
                dismiss.Click += (s, ev) =>
                {
                    Store.Data.Dismissed.Add(note.Key);
                    Store.Save();   // raises Changed -> list is rebuilt
                };
                var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                buttons.Children.Add(open);
                buttons.Children.Add(dismiss);

                var dock = new DockPanel();
                DockPanel.SetDock(buttons, Dock.Right);
                dock.Children.Add(buttons);
                dock.Children.Add(text);

                NotifList.Children.Add(new Border { Child = dock, Background = bg, Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 0, 0, 4) });
            }
        }

        void DismissAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var n in Logic.Notifications(DateTime.Today)) Store.Data.Dismissed.Add(n.Key);
            Store.Save();
        }
    }
}
