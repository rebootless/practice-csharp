using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace SOM
{
    /// <summary>Themed date field: text box + calendar popup. SelectedDate is null when empty.</summary>
    public class DateBox : Grid
    {
        readonly TextBox box = new TextBox();
        readonly Button btn = new Button();
        readonly Popup popup = new Popup();
        readonly Border popupBorder = new Border();
        DateTime? selected;
        DateTime shown = DateTime.Today;

        public event EventHandler SelectedDateChanged;

        public DateBox()
        {
            ColumnDefinitions.Add(new ColumnDefinition());
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            box.VerticalContentAlignment = VerticalAlignment.Center;
            box.LostFocus += (s, e) => CommitText();
            box.KeyDown += (s, e) => { if (e.Key == Key.Enter) { CommitText(); e.Handled = true; } };
            Children.Add(box);

            btn.Margin = new Thickness(6, 0, 0, 0);
            btn.Padding = new Thickness(8, 6, 8, 6);
            btn.Style = (Style)Application.Current.FindResource("Btn");
            btn.Margin = new Thickness(6, 0, 0, 0);
            Icons.SetData(btn, Theme.G("IconCalendar"));
            btn.Click += (s, e) => { shown = selected ?? DateTime.Today; BuildPopup(); popup.IsOpen = true; };
            SetColumn(btn, 1);
            Children.Add(btn);

            popup.PlacementTarget = btn;
            popup.Placement = PlacementMode.Bottom;
            popup.StaysOpen = false;
            popup.AllowsTransparency = true;
            popup.PopupAnimation = PopupAnimation.Fade;
            popup.Child = popupBorder;
            Children.Add(popup);
        }

        public DateTime? SelectedDate
        {
            get { return selected; }
            set
            {
                selected = value.HasValue ? (DateTime?)value.Value.Date : null;
                box.Text = selected.HasValue ? Loc.Date(selected.Value) : "";
            }
        }

        void SetDate(DateTime? d)
        {
            bool changed = selected != d;
            SelectedDate = d;
            if (changed && SelectedDateChanged != null) SelectedDateChanged(this, EventArgs.Empty);
        }

        void CommitText()
        {
            string t = box.Text.Trim();
            if (t.Length == 0) { SetDate(null); return; }
            DateTime d;
            if (Loc.TryParseDate(t, out d)) SetDate(d);
            else SelectedDate = selected;   // invalid text: restore previous value
        }

        // ---------- popup ----------

        void BuildPopup()
        {
            var root = new StackPanel { Width = 252 };

            // month header
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var prev = Nav("IconChevronLeft", () => { shown = shown.AddMonths(-1); BuildPopup(); });
            var next = Nav("IconChevronRight", () => { shown = shown.AddMonths(1); BuildPopup(); });
            DockPanel.SetDock(prev, Dock.Left);
            DockPanel.SetDock(next, Dock.Right);
            string title = shown.ToString("MMMM yyyy", Loc.Culture);
            var label = new TextBlock
            {
                Text = char.ToUpper(title[0], Loc.Culture) + title.Substring(1),
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            head.Children.Add(prev);
            head.Children.Add(next);
            head.Children.Add(label);
            root.Children.Add(head);

            // weekday names (Monday first)
            var names = Loc.Culture.DateTimeFormat.AbbreviatedDayNames;
            var wd = new UniformGrid { Columns = 7 };
            for (int i = 0; i < 7; i++)
                wd.Children.Add(new TextBlock { Text = names[(i + 1) % 7], Foreground = Theme.B("MutedBrush"), FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 4) });
            root.Children.Add(wd);

            // days
            var grid = new UniformGrid { Columns = 7 };
            var first = new DateTime(shown.Year, shown.Month, 1);
            int offset = ((int)first.DayOfWeek + 6) % 7;
            int count = DateTime.DaysInMonth(shown.Year, shown.Month);
            for (int i = 0; i < offset; i++) grid.Children.Add(new Border { Height = 30 });
            for (int day = 1; day <= count; day++)
            {
                var date = new DateTime(shown.Year, shown.Month, day);
                bool isSel = selected.HasValue && selected.Value == date;
                bool isToday = date == DateTime.Today;
                var tb = new TextBlock
                {
                    Text = day.ToString(),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = isSel ? Theme.B("AccentTextBrush") : Theme.B("TextBrush"),
                    FontWeight = isToday ? FontWeights.Bold : FontWeights.Normal
                };
                var cell = new Border
                {
                    Child = tb,
                    Height = 30,
                    Margin = new Thickness(1),
                    CornerRadius = new CornerRadius(15),
                    Cursor = Cursors.Hand,
                    Background = isSel ? Theme.B("AccentBrush") : Brushes.Transparent,
                    BorderThickness = new Thickness(1),
                    BorderBrush = (isToday && !isSel) ? Theme.B("AccentBrush") : Brushes.Transparent
                };
                if (!isSel)
                {
                    cell.MouseEnter += (s, e) => ((Border)s).Background = Theme.B("Surface2Brush");
                    cell.MouseLeave += (s, e) => ((Border)s).Background = Brushes.Transparent;
                }
                var captured = date;
                cell.MouseLeftButtonUp += (s, e) => { SetDate(captured); popup.IsOpen = false; };
                grid.Children.Add(cell);
            }
            root.Children.Add(grid);

            // footer
            var foot = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
            var today = new Button { Content = Loc.T("Today"), Style = (Style)FindResource("Btn"), Margin = new Thickness(0), Padding = new Thickness(10, 4, 10, 4) };
            today.Click += (s, e) => { SetDate(DateTime.Today); popup.IsOpen = false; };
            var clear = new Button { Content = Loc.T("Clear"), Style = (Style)FindResource("Btn"), Margin = new Thickness(0), Padding = new Thickness(10, 4, 10, 4), HorizontalAlignment = HorizontalAlignment.Right };
            clear.Click += (s, e) => { SetDate(null); popup.IsOpen = false; };
            DockPanel.SetDock(clear, Dock.Right);
            foot.Children.Add(clear);
            foot.Children.Add(today);
            root.Children.Add(foot);

            popupBorder.Child = root;
            popupBorder.Background = Theme.B("SurfaceBrush");
            popupBorder.BorderBrush = Theme.B("LineBrush");
            popupBorder.BorderThickness = new Thickness(1);
            popupBorder.CornerRadius = new CornerRadius(14);
            popupBorder.Padding = new Thickness(12);
            popupBorder.Margin = new Thickness(0, 4, 8, 8);
            popupBorder.TextElementForeground();
        }

        Button Nav(string iconKey, Action click)
        {
            var b = new Button { Style = (Style)FindResource("Btn"), Margin = new Thickness(0), Padding = new Thickness(6, 4, 6, 4) };
            Icons.SetData(b, Theme.G(iconKey));
            b.Click += (s, e) => click();
            return b;
        }
    }

    static class DateBoxExt
    {
        /// <summary>Popup content does not inherit the window's text colour: set it explicitly.</summary>
        public static void TextElementForeground(this Border b)
        {
            TextElement.SetForeground(b, Theme.B("TextBrush"));
            TextElement.SetFontFamily(b, (FontFamily)Application.Current.FindResource("AppFont"));
            TextElement.SetFontSize(b, 13);
        }
    }
}
