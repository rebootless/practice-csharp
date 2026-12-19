using System;
using System.Collections.Generic;
using System.Linq;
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

            TbDays.Text = s.ReminderDays.ToString();
            TxtDaysUnit.Text = Loc.T("DaysBeforeUnit");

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

        void Days_Input(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        /// <summary>The user types the number of days; it only controls when deadline reminders start (0-365).</summary>
        void Days_Changed(object sender, TextChangedEventArgs e)
        {
            int v;
            if (!ready || !int.TryParse(TbDays.Text, out v)) return;
            v = Math.Max(0, Math.Min(365, v));
            if (Store.Data.Settings.ReminderDays == v) return;
            Store.Data.Settings.ReminderDays = v;
            Store.Save();
        }

        void Days_LostFocus(object sender, RoutedEventArgs e)
        {
            TbDays.Text = Store.Data.Settings.ReminderDays.ToString();
        }

        void Folder_Click(object sender, RoutedEventArgs e)
        {
            Ui.OpenFile(Store.DataDir);
        }
    }
}
