using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SOM
{
    /// <summary>Small dialog for a free calendar note (personal things, reminders), independent of orders.</summary>
    public static class NoteWindow
    {
        public static bool New(Window owner, DateTime date)
        {
            if (Store.Data.Notes.Count(x => x.Date.Date == date.Date) >= CalendarNote.MaxPerDay)
                return false;   // the day already has its note: ignore the click
            return Show(owner, new CalendarNote { Date = date.Date }, true);
        }

        public static bool Edit(Window owner, string id)
        {
            var n = Store.Data.Notes.FirstOrDefault(x => x.Id == id);
            return n != null && Show(owner, n.Clone(), false);
        }

        static TextBlock Label(string key)
        {
            return new TextBlock { Text = Loc.T(key), Style = (Style)Application.Current.FindResource("Lbl") };
        }

        /// <summary>Returns true when something was saved or deleted.</summary>
        static bool Show(Window owner, CalendarNote note, bool isNew)
        {
            var w = new Window
            {
                Title = Loc.T(isNew ? "NewNote" : "EditNote"),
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
            root.Children.Add(Label("NoteText"));
            var tb = new TextBox
            {
                Text = note.Text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 90, MaxHeight = 220,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalContentAlignment = VerticalAlignment.Top
            };
            root.Children.Add(tb);
            root.Children.Add(Label("NoteDate"));
            var dp = new DateBox { SelectedDate = note.Date };
            root.Children.Add(dp);
            root.Children.Add(Label("NoteColor"));
            var cp = new ColorPicker { Hex = note.Color };
            root.Children.Add(cp);
            var remind = new CheckBox { Content = Loc.T("RemindMe"), IsChecked = note.Remind, Margin = new Thickness(0, 14, 0, 0) };
            root.Children.Add(remind);

            bool changed = false;
            var row = new DockPanel { Margin = new Thickness(0, 18, 0, 0), LastChildFill = false };
            var save = new Button { Content = Loc.T("Save"), MinWidth = 90, IsDefault = true, Style = (Style)Application.Current.FindResource("BtnPrimary"), Margin = new Thickness(8, 0, 0, 0) };
            var cancel = new Button { Content = Loc.T("Cancel"), MinWidth = 90, IsCancel = true, Style = (Style)Application.Current.FindResource("Btn"), Margin = new Thickness(0) };
            DockPanel.SetDock(cancel, Dock.Right);
            DockPanel.SetDock(save, Dock.Right);
            row.Children.Add(cancel);
            row.Children.Add(save);
            if (!isNew)
            {
                var del = new Button { Content = Loc.T("Delete"), Style = (Style)Application.Current.FindResource("Btn"), Margin = new Thickness(0) };
                Icons.SetData(del, Theme.G("IconDelete"));
                DockPanel.SetDock(del, Dock.Left);
                row.Children.Add(del);
                del.Click += (s, e) =>
                {
                    if (!Dialogs.Confirm(w, Loc.T("ConfirmDeleteNote"))) return;
                    Store.Data.Notes.RemoveAll(x => x.Id == note.Id);
                    Store.Data.Dismissed.RemoveAll(k => k.StartsWith(note.Id + "|", StringComparison.Ordinal));
                    Store.Save();
                    changed = true;
                    w.DialogResult = true;
                };
            }
            root.Children.Add(row);

            save.Click += (s, e) =>
            {
                string text = tb.Text.Trim();
                if (text.Length == 0) { Dialogs.Info(w, Loc.T("EnterNoteText")); tb.Focus(); return; }
                var when = (dp.SelectedDate ?? note.Date).Date;
                if (Store.Data.Notes.Count(x => x.Date.Date == when && x.Id != note.Id) >= CalendarNote.MaxPerDay)
                { w.DialogResult = false; return; }   // target day is taken: discard silently
                note.Text = text;
                note.Color = cp.Hex;
                note.Date = when;
                note.Remind = remind.IsChecked == true;
                var list = Store.Data.Notes;
                int i = list.FindIndex(x => x.Id == note.Id);
                if (i >= 0) list[i] = note; else list.Add(note);
                // a moved note may be reminded again: its old dismissals no longer apply
                Store.Data.Dismissed.RemoveAll(k => k.StartsWith(note.Id + "|", StringComparison.Ordinal));
                Store.Save();
                changed = true;
                w.DialogResult = true;
            };

            w.Content = root;
            w.Loaded += (s, e) => { tb.Focus(); tb.CaretIndex = tb.Text.Length; };
            w.ShowDialog();
            return changed;
        }
    }
}
