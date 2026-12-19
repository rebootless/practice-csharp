using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace SOM
{
    /// <summary>Editable price list. Every edit is saved immediately.</summary>
    public partial class PricesPage : UserControl
    {
        public PricesPage()
        {
            InitializeComponent();
            BtnAdd.Content = Loc.T("AddRow");
            BtnDel.Content = Loc.T("DeleteRow");
            TxtHint.Text = Loc.T("PricesHint");

            Dg.Columns.Add(new DataGridTextColumn { EditingElementStyle = (Style)Application.Current.FindResource("CellEditor"), Header = Loc.T("Service"), Binding = new Binding("Name"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
            Dg.Columns.Add(new DataGridTextColumn { EditingElementStyle = (Style)Application.Current.FindResource("CellEditor"), Header = Loc.T("Format"), Binding = new Binding("Format"), Width = new DataGridLength(1.5, DataGridLengthUnitType.Star) });
            var price = new DataGridTextColumn
            { EditingElementStyle = (Style)Application.Current.FindResource("CellEditor"),
                Header = Loc.T("Price"),
                Binding = new Binding("Price") { StringFormat = "0.##" },
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            };
            Dg.Columns.Add(price);
            Dg.Columns.Add(new DataGridComboBoxColumn
            {
                Header = Loc.T("Currency"),
                ItemsSource = Money.Codes,
                SelectedItemBinding = new Binding("Currency") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged },
                Width = new DataGridLength(0.8, DataGridLengthUnitType.Star)
            });
            Dg.Columns.Add(new DataGridTextColumn { EditingElementStyle = (Style)Application.Current.FindResource("CellEditor"), Header = Loc.T("Note"), Binding = new Binding("Note"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
            Bind();
        }

        void Bind()
        {
            Dg.ItemsSource = null;
            Dg.ItemsSource = Store.Data.Prices;
        }

        void Dg_Edited(object sender, DataGridCellEditEndingEventArgs e)
        {
            // runs before the value is committed: save right after
            Dispatcher.BeginInvoke(new Action(Store.Save), DispatcherPriority.Background);
        }

        void Add_Click(object sender, RoutedEventArgs e)
        {
            var p = PriceWindow.Create(Ui.Owner);
            if (p == null) return;
            Bind();
            Dg.SelectedItem = p;
            Dg.ScrollIntoView(p);
        }

        void Del_Click(object sender, RoutedEventArgs e)
        {
            DeleteSelected();
        }

        void Dg_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Delete) return;
            // Delete inside a cell being edited must keep working as text editing
            if (Keyboard.FocusedElement is TextBox) return;
            DeleteSelected();
            e.Handled = true;
        }

        void DeleteSelected()
        {
            var p = Dg.SelectedItem as PriceItem;
            if (p == null) return;
            if (!Dialogs.Confirm(Ui.Owner, Loc.F("ConfirmDeleteRow", string.IsNullOrEmpty(p.Name) ? "—" : p.Name))) return;
            Dg.CommitEdit(DataGridEditingUnit.Row, true);
            Store.Data.Prices.Remove(p);
            Store.Save();
            Bind();
        }

    }
}
