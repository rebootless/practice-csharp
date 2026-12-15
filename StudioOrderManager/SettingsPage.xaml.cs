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
            TxtAbout.Text = "SOM - Studio Order Manager  v1.0";
            ready = true;
        }

        void Lang_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!ready || CbLang.SelectedValue == null) return;
            string lang = (string)CbLang.SelectedValue;
            if (lang != Loc.Language) Loc.Change(lang);   // the main window rebuilds this page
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
