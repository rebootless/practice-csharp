using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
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

        HashSet<string> notificationKeys = new HashSet<string>();
        bool notificationsInitialized;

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
            foreach (var p in Pages) Nav.Items.Add(MakeNavItem(p));
            building = false;
            SearchHint.Text = Loc.T("SearchHint");
            SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            TxtVersion.Text = "v" + Ui.Version;
            BtnDismissAll.Content = Loc.T("DismissAll");
            UpdateCurButton();
            BuildCurrencyMenu();
            NotifHeader.Text = Loc.T("Notifications");
            RefreshNotifications();
        }

        // ---------- currency view filter ----------

        void UpdateCurButton()
        {
            var sel = Store.Data.Settings.ViewCurrencies;
            BtnCur.Content = Loc.T("Currencies") + ": " + (sel.Count == 0 ? Loc.T("AllCurrencies") : string.Join(", ", sel));
        }

        void Cur_Click(object sender, RoutedEventArgs e)
        {
            BuildCurrencyMenu();
            CurPopup.IsOpen = true;
        }

        void BuildCurrencyMenu()
        {
            var sel = Store.Data.Settings.ViewCurrencies;
            CurList.Children.Clear();
            var all = new CheckBox { Content = Loc.T("AllCurrencies"), IsChecked = sel.Count == 0, Margin = new Thickness(0, 0, 0, 8), FontWeight = FontWeights.SemiBold };
            all.Click += (s, ev) => { sel.Clear(); CurrencyFilterChanged(); };
            CurList.Children.Add(all);
            foreach (string code in Money.Codes)
            {
                string cc = code;
                var cb = new CheckBox { Content = cc + " — " + Loc.T("Cur_" + cc), IsChecked = sel.Count == 0 || sel.Contains(cc), Margin = new Thickness(0, 3, 0, 3) };
                cb.Click += (s, ev) => ToggleCurrency(cc, cb.IsChecked == true);
                CurList.Children.Add(cb);
            }
        }

        void ToggleCurrency(string code, bool on)
        {
            var sel = Store.Data.Settings.ViewCurrencies;
            var cur = sel.Count == 0 ? new List<string>(Money.Codes) : new List<string>(sel);
            if (on) { if (!cur.Contains(code)) cur.Add(code); } else cur.Remove(code);
            sel.Clear();
            // nothing selected or everything selected = "all"
            if (cur.Count > 0 && cur.Count < Money.Codes.Length)
                foreach (string c in Money.Codes) if (cur.Contains(c)) sel.Add(c);
            CurrencyFilterChanged();
        }

        void CurrencyFilterChanged()
        {
            Store.Save();
            UpdateCurButton();
            BuildCurrencyMenu();
            RefreshPage();
        }

        // ---------- navigation ----------

        static readonly Dictionary<string, string> NavIcons = new Dictionary<string, string>
        {
            { "dashboard", "IconViewDashboard" }, { "orders", "IconClipboardText" }, { "calendar", "IconCalendarMonth" },
            { "finance", "IconCashMultiple" }, { "clients", "IconAccountGroup" }, { "gallery", "IconImageMultiple" },
            { "prices", "IconTagText" }, { "tables", "IconTable" }, { "settings", "IconCog" }
        };

        ListBoxItem MakeNavItem(string page)
        {
            var item = new ListBoxItem { Tag = page };
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            var icon = Ui.Icon(NavIcons[page], 20);
            icon.Margin = new Thickness(0, 0, 14, 0);
            // the icon follows the item's text colour (accent when selected)
            icon.SetBinding(System.Windows.Shapes.Shape.FillProperty, new Binding("Foreground")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ListBoxItem), 1)
            });
            row.Children.Add(icon);
            row.Children.Add(new TextBlock { Text = Loc.T("Nav_" + page), FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
            item.Content = row;
            return item;
        }

        void Nav_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (building) return;
            var item = Nav.SelectedItem as ListBoxItem;
            if (item == null) return;
            Open((string)item.Tag);
        }

        /// <summary>Show a page (a fresh instance, so data is always current). id optionally selects a record.</summary>
        public void Open(string page, string id = null, bool animate = true)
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
                case "calendar": content = new CalendarPage(id); break;
                case "finance": content = new FinancePage(id); break;
                case "clients": content = new ClientsPage(id); break;
                case "gallery": content = new GalleryPage(id); break;
                case "prices": content = new PricesPage(); break;
                case "tables": content = new TablesPage(id); break;
                case "settings": content = new SettingsPage(); break;
                default: content = new DashboardPage(); break;
            }
            Host.Content = content;
            if (animate) Anim.In(content, 0, 12, 240);
        }

        /// <summary>Rebuilds the current page with fresh data (no entrance animation).</summary>
        public void RefreshPage()
        {
            if (Host.Content is SearchPage) ((SearchPage)Host.Content).Run();
            else Open(currentPage, null, false);
        }

        /// <summary>Applies a theme with a short cross-fade from a snapshot of the old look.</summary>
        public void ChangeTheme(string theme)
        {
            bool shot = false;
            if (Anim.Enabled && Root.ActualWidth > 0 && Root.ActualHeight > 0)
            {
                try
                {
                    var dpi = VisualTreeHelper.GetDpi(this);
                    var rtb = new RenderTargetBitmap((int)Math.Ceiling(Root.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(Root.ActualHeight * dpi.DpiScaleY),
                        96 * dpi.DpiScaleX, 96 * dpi.DpiScaleY, PixelFormats.Pbgra32);
                    rtb.Render(Root);
                    Snap.Source = rtb;
                    Snap.Opacity = 1;
                    Snap.Visibility = Visibility.Visible;
                    shot = true;
                }
                catch { shot = false; }
            }
            Theme.Apply(theme);
            RefreshPage();
            if (!shot) return;
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(320));
            fade.Completed += (s, e) =>
            {
                Snap.BeginAnimation(OpacityProperty, null);
                Snap.Visibility = Visibility.Collapsed;
                Snap.Source = null;
            };
            Snap.BeginAnimation(OpacityProperty, fade);
        }

        // ---------- global search ----------

        void Search_TextChanged(object sender, TextChangedEventArgs e)
        {
            SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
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
            var currentKeys = new HashSet<string>(list.Select(n => n.Key));

            bool hasNewNotifications = notificationsInitialized &&
                currentKeys.Any(k => !notificationKeys.Contains(k));

            notificationKeys = currentKeys;
            notificationsInitialized = true;

            if (hasNewNotifications)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (IsVisible && Logic.Notifications(DateTime.Today).Count > 0)
                        NotifPopup.IsOpen = true;
                }));
            }
            BtnNotif.Content = Loc.T("Notifications") + " (" + list.Count + ")";
            BtnNotif.FontWeight = list.Count > 0 ? FontWeights.Bold : FontWeights.Normal;
            NotifEmpty.Text = Loc.T("NoNotifications");
            NotifEmpty.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            BtnDismissAll.Visibility = list.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

            NotifList.Children.Clear();
            foreach (var n in list)
            {
                var note = n;
                Order order = null;
                CalendarNote cal = null;
                if (n.Kind == NotifKind.Note)
                {
                    cal = Store.Data.Notes.Find(x => x.Id == n.NoteId);
                    if (cal == null) continue;
                }
                else
                {
                    order = Logic.FindOrder(n.OrderId);
                    if (order == null) continue;
                }

                string head;
                Brush bg = Ui.B("Surface2Brush");
                UIElement urgency = Ui.DeadlineMark(22);
                string kindKey = n.Kind == NotifKind.Start ? "Start" : null;
                if (n.Kind == NotifKind.Note)
                    head = n.Days <= 0 ? Loc.T("Notif_NoteToday") : Loc.F("Notif_NoteSoon", n.Days);
                else if (kindKey != null)
                    head = n.Days < 0 ? Loc.F("Notif_" + kindKey + "Overdue", -n.Days)
                         : n.Days == 0 ? Loc.T("Notif_" + kindKey + "Today")
                         : Loc.F("Notif_" + kindKey + "Soon", n.Days);
                else
                    head = n.Days < 0 ? Loc.F("Notif_Overdue", -n.Days)
                         : n.Days == 0 ? Loc.T("Notif_Today")
                         : Loc.F("Notif_Soon", n.Days);

                var text = new StackPanel();
                text.Children.Add(new TextBlock { Text = head + " · " + Loc.Date(n.Deadline), FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
                if (cal != null)
                {
                    text.Children.Add(new TextBlock { Text = cal.Text, TextWrapping = TextWrapping.Wrap, MaxHeight = 60, TextTrimming = TextTrimming.CharacterEllipsis });
                }
                else
                {
                    string client = Logic.ClientName(order.ClientId);
                    text.Children.Add(new TextBlock
                    {
                        Text = order.Title + (client.Length > 0 ? " — " + client : ""),
                        TextWrapping = TextWrapping.Wrap
                    });
                }

                var open = new Button { Content = Loc.T("Open"), Style = (Style)FindResource("Btn"), Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0) };
                open.Click += (s, ev) =>
                {
                    NotifPopup.IsOpen = false;
                    if (note.Kind == NotifKind.Note)
                    {
                        if (NoteWindow.Edit(this, note.NoteId)) RefreshPage();
                    }
                    else if (OrderWindow.Edit(this, note.OrderId)) RefreshPage();
                };
                var dismiss = new Button { ToolTip = Loc.T("Dismiss"), Style = (Style)FindResource("Btn"), Padding = new Thickness(7, 5, 7, 5), Margin = new Thickness(0) };
                Icons.SetData(dismiss, Theme.G("IconClose"));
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
                ((FrameworkElement)urgency).Margin = new Thickness(0, 0, 10, 0);
                DockPanel.SetDock(urgency, Dock.Left);
                dock.Children.Add(urgency);
                dock.Children.Add(text);

                NotifList.Children.Add(new Border { Child = dock, Background = bg, CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 9, 10, 9), Margin = new Thickness(0, 0, 0, 6) });
            }
        }

        void DismissAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var n in Logic.Notifications(DateTime.Today)) Store.Data.Dismissed.Add(n.Key);
            Store.Save();
        }
    }
}
