using System;
using System.Windows;
using System.Windows.Controls;

namespace SOM
{
    /// <summary>Dialog that creates one price-list item (a service). Saved straight into the price list.</summary>
    public static class PriceWindow
    {
        static TextBlock Label(string key)
        {
            return new TextBlock { Text = Loc.T(key), Style = (Style)Application.Current.FindResource("Lbl") };
        }

        /// <summary>Returns the new item, or null when cancelled.</summary>
        public static PriceItem Create(Window owner)
        {
            var w = new Window
            {
                Title = Loc.T("NewService"),
                Width = 460,
                SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            owner = owner ?? Application.Current.MainWindow;
            if (owner != null && owner.IsVisible) w.Owner = owner;
            else w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Ui.ApplyLang(w);
            w.Style = (Style)Application.Current.FindResource("AppWindow");

            var root = new StackPanel { Margin = new Thickness(18) };
            root.Children.Add(Label("Service"));
            var name = new TextBox();
            root.Children.Add(name);
            root.Children.Add(Label("Format"));
            var format = new TextBox();
            root.Children.Add(format);

            var pr = new Grid();
            pr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            pr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            var price = new TextBox();
            var cur = new ComboBox { ItemsSource = Money.Codes, SelectedItem = Money.Def };
            Grid.SetColumn(cur, 2);
            pr.Children.Add(price);
            pr.Children.Add(cur);
            root.Children.Add(Label("Price"));
            root.Children.Add(pr);

            root.Children.Add(Label("Note"));
            var note = new TextBox();
            root.Children.Add(note);

            PriceItem result = null;
            var row = new DockPanel { Margin = new Thickness(0, 18, 0, 0), LastChildFill = false };
            var save = new Button { Content = Loc.T("Save"), MinWidth = 90, IsDefault = true, Style = (Style)Application.Current.FindResource("BtnPrimary"), Margin = new Thickness(8, 0, 0, 0) };
            var cancel = new Button { Content = Loc.T("Cancel"), MinWidth = 90, IsCancel = true, Style = (Style)Application.Current.FindResource("Btn"), Margin = new Thickness(0) };
            DockPanel.SetDock(cancel, Dock.Right);
            DockPanel.SetDock(save, Dock.Right);
            row.Children.Add(cancel);
            row.Children.Add(save);
            root.Children.Add(row);

            save.Click += (s, e) =>
            {
                string n = name.Text.Trim();
                if (n.Length == 0) { Dialogs.Info(w, Loc.T("EnterServiceName")); name.Focus(); return; }
                decimal v = 0;
                if (price.Text.Trim().Length > 0 && (!Money.TryParse(price.Text, out v) || v < 0))
                { Dialogs.Info(w, Loc.T("EnterAmount")); price.Focus(); return; }
                result = new PriceItem
                {
                    Name = n, Format = format.Text.Trim(), Price = v,
                    Currency = (string)cur.SelectedItem ?? Money.Def, Note = note.Text.Trim()
                };
                Store.Data.Prices.Add(result);
                Store.Save();
                w.DialogResult = true;
            };

            w.Content = root;
            w.Loaded += (s, e) => name.Focus();
            w.ShowDialog();
            return result;
        }
    }
}
