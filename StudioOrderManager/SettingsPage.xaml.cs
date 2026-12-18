using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace SOM
{
    public partial class SettingsPage : UserControl
    {
        readonly bool ready;

        public SettingsPage()
        {
            InitializeComponent();
            var s = Store.Data.Settings;

            CbLang.ItemsSource = new List<Opt> { new Opt("English", "en"), new Opt("Русский", "ru") };
            CbLang.SelectedValue = Loc.Language;

            CbTheme.ItemsSource = new List<Opt> { new Opt(Loc.T("Theme_light"), "light"), new Opt(Loc.T("Theme_dark"), "dark") };
            CbTheme.SelectedValue = s.Theme;

            var today = System.DateTime.Today;
            CbDateFmt.ItemsSource = new List<Opt>
            {
                new Opt(Loc.T("Fmt_dmy") + "  (" + today.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture) + ")", "dmy"),
                new Opt(Loc.T("Fmt_mdy") + "  (" + today.ToString("MM.dd.yyyy", System.Globalization.CultureInfo.InvariantCulture) + ")", "mdy")
            };
            CbDateFmt.SelectedValue = s.DateFormat;

            var cur = new List<Opt>();
            foreach (string code in Money.Codes) cur.Add(new Opt(code + " — " + Loc.T("Cur_" + code), code));
            CbCur.ItemsSource = cur;
            CbCur.SelectedValue = s.Currency;

            var days = new List<Opt>();
            for (int d = 0; d <= 14; d++) days.Add(new Opt(Loc.F("DaysBefore", d), d));
            CbDays.ItemsSource = days;
            CbDays.SelectedValue = s.ReminderDays;

            TbPath.Text = Store.DataDir;
            BtnFolder.Content = Loc.T("OpenDataFolder");
            TxtAbout.Text = "SOM - Studio Order Manager  v" + Ui.Version;
            ready = true;
        }

        void Lang_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!ready || CbLang.SelectedValue == null) return;
            string lang = (string)CbLang.SelectedValue;
            if (lang != Loc.Language) Loc.Change(lang);   // the main window rebuilds this page
        }

        void Theme_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!ready || CbTheme.SelectedValue == null) return;
            string t = (string)CbTheme.SelectedValue;
            if (t == Store.Data.Settings.Theme) return;
            Store.Data.Settings.Theme = t;
            Store.Save();
            MainWindow.Instance.ChangeTheme(t);   // cross-fade, then the page is rebuilt with the new colours
        }

        void DateFmt_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!ready || CbDateFmt.SelectedValue == null) return;
            string f = (string)CbDateFmt.SelectedValue;
            if (f == Store.Data.Settings.DateFormat) return;
            Store.Data.Settings.DateFormat = f;
            Store.Save();
            MainWindow.Instance.RefreshPage();   // every date on every page is formatted again
        }

        void Cur_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!ready || CbCur.SelectedValue == null) return;
            Store.Data.Settings.Currency = (string)CbCur.SelectedValue;
            Store.Save();
        }

        void Days_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!ready || CbDays.SelectedValue == null) return;
            Store.Data.Settings.ReminderDays = (int)CbDays.SelectedValue;
            Store.Save();
        }

        void Folder_Click(object sender, RoutedEventArgs e)
        {
            Ui.OpenFile(Store.DataDir);
        }
    }
}
