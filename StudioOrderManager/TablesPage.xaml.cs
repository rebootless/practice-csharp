using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace SOM
{
    /// <summary>Free-form tables: create, rename, delete; rows and columns can be added, renamed, deleted. All edits are saved at once.</summary>
    public partial class TablesPage : UserControl
    {
        CustomTable current;
        readonly bool ready;

        public TablesPage(string selectId)
        {
            InitializeComponent();
            BtnNew.Content = Loc.T("NewTable");
            BtnRename.Content = Loc.T("Rename");
            BtnDelTable.Content = Loc.T("Delete");
            BtnAddRow.Content = Loc.T("AddRow");
            BtnDelRow.Content = Loc.T("DeleteRow");
            BtnAddCol.Content = Loc.T("AddColumn");
            BtnRenCol.Content = Loc.T("RenameColumn");
            BtnDelCol.Content = Loc.T("DeleteColumn");
            BtnCsv.Content = Loc.T("ExportCsv");
            TxtHint.Text = Loc.T("TablesHint");
            TxtNone.Text = Loc.T("NoTableSelected");
            ready = true;
            RefreshList(selectId);
        }

        void RefreshList(string selectId)
        {
            string keep = selectId ?? (current == null ? null : current.Id);
            var list = Store.Data.Tables.ToList();
            Lb.ItemsSource = list;
            Lb.SelectedItem = list.FirstOrDefault(t => t.Id == keep) ?? (selectId == null ? list.FirstOrDefault() : null);
            if (Lb.SelectedItem == null) Load(null);
        }

        void Lb_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!ready) return;
            var t = Lb.SelectedItem as CustomTable;
            if (t != null) Load(t);
            else if (Lb.Items.Count == 0) Load(null);
        }

        void Load(CustomTable t)
        {
            current = t;
            Right.Visibility = t == null ? Visibility.Collapsed : Visibility.Visible;
            TxtNone.Visibility = t == null ? Visibility.Visible : Visibility.Collapsed;
            BtnRename.IsEnabled = BtnDelTable.IsEnabled = t != null;
            BuildGrid();
        }

        void BuildGrid()
        {
            Dg.ItemsSource = null;
            Dg.Columns.Clear();
            if (current == null) return;
            for (int i = 0; i < current.Columns.Count; i++)
            {
                Dg.Columns.Add(new DataGridTextColumn
                { EditingElementStyle = (Style)Application.Current.FindResource("CellEditor"),
                    Header = current.Columns[i],
                    Binding = new Binding("[" + i + "]") { Mode = BindingMode.TwoWay },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                    MinWidth = 90
                });
            }
            Dg.ItemsSource = current.Rows;
        }

        void Dg_Edited(object sender, DataGridCellEditEndingEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(Store.Save), DispatcherPriority.Background);
        }

        // ---------- tables ----------

        void NewTable_Click(object sender, RoutedEventArgs e)
        {
            string name = Dialogs.Input(Ui.Owner, Loc.T("NewTable"), Loc.T("TableName"), "");
            if (name == null) return;
            var t = new CustomTable { Name = name };
            t.Columns.AddRange(new[] { Loc.T("ColName"), Loc.T("ColStatus"), Loc.T("ColNotes") });
            Store.Data.Tables.Add(t);
            Store.Save();
            RefreshList(t.Id);
        }

        void RenameTable_Click(object sender, RoutedEventArgs e)
        {
            if (current == null) return;
            string name = Dialogs.Input(Ui.Owner, Loc.T("Rename"), Loc.T("TableName"), current.Name);
            if (name == null) return;
            current.Name = name;
            Store.Save();
            RefreshList(current.Id);
        }

        void DeleteTable_Click(object sender, RoutedEventArgs e)
        {
            if (current == null) return;
            if (!Dialogs.Confirm(Ui.Owner, Loc.F("ConfirmDeleteTable", current.Name, current.Rows.Count))) return;
            Store.Data.Tables.Remove(current);
            current = null;
            Store.Save();
            RefreshList(null);
        }

        // ---------- rows / columns ----------

        void AddRow_Click(object sender, RoutedEventArgs e)
        {
            if (current == null) return;
            Dg.CommitEdit(DataGridEditingUnit.Row, true);
            current.Rows.Add(Enumerable.Repeat("", current.Columns.Count).ToList());
            Store.Save();
            Dg.ItemsSource = null;
            Dg.ItemsSource = current.Rows;
            Dg.ScrollIntoView(current.Rows[current.Rows.Count - 1]);
        }

        void DelRow_Click(object sender, RoutedEventArgs e)
        {
            if (current == null || !Dg.CurrentCell.IsValid) { Dialogs.Info(Ui.Owner, Loc.T("SelectCell")); return; }
            var row = Dg.CurrentCell.Item as List<string>;
            if (row == null) return;
            if (!Dialogs.Confirm(Ui.Owner, Loc.T("ConfirmDeleteTableRow"))) return;
            Dg.CommitEdit(DataGridEditingUnit.Row, true);
            current.Rows.Remove(row);
            Store.Save();
            Dg.ItemsSource = null;
            Dg.ItemsSource = current.Rows;
        }

        void AddCol_Click(object sender, RoutedEventArgs e)
        {
            if (current == null) return;
            string name = Dialogs.Input(Ui.Owner, Loc.T("AddColumn"), Loc.T("ColumnName"), "");
            if (name == null) return;
            Dg.CommitEdit(DataGridEditingUnit.Row, true);
            current.Columns.Add(name);
            foreach (var r in current.Rows) r.Add("");
            Store.Save();
            BuildGrid();
        }

        int CurrentColumnIndex()
        {
            if (current == null || !Dg.CurrentCell.IsValid || Dg.CurrentCell.Column == null) return -1;
            return Dg.Columns.IndexOf(Dg.CurrentCell.Column);
        }

        void RenCol_Click(object sender, RoutedEventArgs e)
        {
            int i = CurrentColumnIndex();
            if (i < 0) { Dialogs.Info(Ui.Owner, Loc.T("SelectCell")); return; }
            string name = Dialogs.Input(Ui.Owner, Loc.T("RenameColumn"), Loc.T("ColumnName"), current.Columns[i]);
            if (name == null) return;
            Dg.CommitEdit(DataGridEditingUnit.Row, true);
            current.Columns[i] = name;
            Store.Save();
            BuildGrid();
        }

        void DelCol_Click(object sender, RoutedEventArgs e)
        {
            int i = CurrentColumnIndex();
            if (i < 0) { Dialogs.Info(Ui.Owner, Loc.T("SelectCell")); return; }
            if (current.Columns.Count <= 1) { Dialogs.Info(Ui.Owner, Loc.T("LastColumn")); return; }
            if (!Dialogs.Confirm(Ui.Owner, Loc.F("ConfirmDeleteColumn", current.Columns[i]))) return;
            Dg.CommitEdit(DataGridEditingUnit.Row, true);
            current.Columns.RemoveAt(i);
            foreach (var r in current.Rows) if (i < r.Count) r.RemoveAt(i);
            Store.Save();
            BuildGrid();
        }

        void Csv_Click(object sender, RoutedEventArgs e)
        {
            if (current == null) return;
            Dg.CommitEdit(DataGridEditingUnit.Row, true);
            var rows = current.Rows.Select(r => (IEnumerable<string>)r.ToList()).ToList();
            string name = current.Name;
            foreach (char c in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            Ui.SaveCsv(Ui.Owner, name + ".csv", current.Columns, rows);
        }
    }
}
