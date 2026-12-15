using Lab1.Models;
using Lab1.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Lab1
{
    public partial class MainWindow : Window
    {
        private List<DataGridItem> _clipboard;
        private DataGrid _clipboardSource; // откуда скопировали — вставляем всегда в ДРУГУЮ таблицу
        private bool _isCut;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
            PreviewKeyDown += Window_PreviewKeyDown;
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (Keyboard.FocusedElement is TextBoxBase || Keyboard.FocusedElement is PasswordBox) return;

            DataGrid source = FindParentDataGrid(Keyboard.FocusedElement as DependencyObject);
            if (source != MainData && source != AccentualData) return;

            switch (e.Key)
            {
                case Key.A:
                    source.SelectAll();
                    e.Handled = true;
                    break;
                case Key.C:
                    CopyFrom(source);
                    e.Handled = true;
                    break;
                case Key.X:
                    CopyFrom(source);
                    _isCut = true;
                    foreach (var item in source.SelectedItems.Cast<DataGridItem>().ToList())
                        (source.ItemsSource as ObservableCollection<DataGridItem>)?.Remove(item);
                    e.Handled = true;
                    break;
                case Key.V:
                    PasteClipboard();
                    e.Handled = true;
                    break;
            }
        }

        private static DataGrid FindParentDataGrid(DependencyObject element)
        {
            while (element != null)
            {
                if (element is DataGrid grid) return grid;
                element = LogicalTreeHelper.GetParent(element) ?? VisualTreeHelper.GetParent(element);
            }
            return null;
        }

        private void CopyFrom(DataGrid grid)
        {
            var selected = grid.SelectedItems.Cast<DataGridItem>().ToList();
            if (selected.Count == 0) return;
            _clipboard = selected.Select(i => new DataGridItem { Id = i.Id, Value = i.Value }).ToList();
            _clipboardSource = grid;
            _isCut = false;
        }

        private void PasteClipboard()
        {
            if (_clipboard == null || _clipboardSource == null) return;
            // Цель — всегда таблица, противоположная источнику копирования
            DataGrid target = _clipboardSource == MainData ? AccentualData : MainData;
            var collection = target.ItemsSource as ObservableCollection<DataGridItem>;
            if (collection == null) return;

            int index = target.SelectedIndex >= 0 ? target.SelectedIndex + 1 : collection.Count;
            foreach (var item in _clipboard)
                collection.Insert(index++,
                    new DataGridItem { Id = item.Id, Value = item.Value + (_isCut ? "" : LocSuffix()) });

            if (_isCut) { _clipboard = null; _clipboardSource = null; }
        }

        private static string LocSuffix() =>
            CodingSeb.Localization.Loc.Tr("misc.copySuffix");

        private void Copy_Click(object sender, RoutedEventArgs e) => CopyFrom(MainData);
        private void Paste_Click(object sender, RoutedEventArgs e) => PasteClipboard();
    }
}
