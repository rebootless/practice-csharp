using System;
using System.Threading;
using System.Windows;

namespace SOM
{
    public partial class App : Application
    {
        Mutex mutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            bool first;
            mutex = new Mutex(true, "SOM.StudioOrderManager.SingleInstance", out first);
            if (!first)
            {
                MessageBox.Show("SOM is already running.", "SOM - Studio Order Manager");
                Shutdown();
                return;
            }

            DispatcherUnhandledException += (s, ev) =>
            {
                MessageBox.Show(ev.Exception.Message, "SOM - Studio Order Manager", MessageBoxButton.OK, MessageBoxImage.Error);
                ev.Handled = true;
            };

            Store.Init();
            Loc.Set(Store.Data.Settings.Language, false);
            Theme.Apply(Store.Data.Settings.Theme);

            var win = new MainWindow();
            MainWindow = win;
            win.Show();

            if (Store.LoadError != null)
                Dialogs.Info(win, Loc.T("LoadError") + "\n\n" + Store.LoadError);
        }
    }
}
